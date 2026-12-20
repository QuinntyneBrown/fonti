// Acceptance Test
// Traces to: L2-051, L2-027, L2-052, L2-044, L2-018, L2-085, L2-086
// Description: fonti serve listens on a loopback address only, prints a one-time sign-in link and
// opens it, reports a busy port, hosts the worker that runs due sources and carries on with
// interrupted campaigns, and on Ctrl+C pauses them at a checkpoint. With --name it also answers to
// a name the hosts file points at this computer, and with --link-file it keeps a sign-in link in a file.
// With --https it answers to the name with HTTPS, with a certificate it makes and keeps for the name.

using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.RegularExpressions;
using Fonti.Application.Runs;
using Fonti.Application.Sources;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fonti.Cli.Tests.Acceptance;

public sealed partial class ServeTests : IDisposable
{
    private const string Profile = "gta-pregnancy-early-years";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly TemporaryHome home = new();

    public ServeTests() => CliRunner.Run(home, "config", "set", "contact", "https://fonti.example");

    public void Dispose() => home.Dispose();

    [Fact]
    public async Task It_listens_on_127_0_0_1_port_4590_prints_a_one_time_link_and_opens_it()
    {
        var (output, _) = await ServeAsync(() => Task.CompletedTask);

        Assert.Equal(["http://127.0.0.1:4590"], home.Server.Addresses);
        Assert.Contains("Fonti is running at http://127.0.0.1:4590", output.Output);
        var link = Assert.Single(home.Browser.Opened);
        Assert.Matches("^http://127\\.0\\.0\\.1:4590/sign-in\\?token=[A-Za-z0-9_-]{43}$", link.AbsoluteUri);
        Assert.Contains($"Open this link to sign in: {link.AbsoluteUri}", output.Output);
        Assert.Equal(0, output.ExitCode);
    }

    [Fact]
    public async Task Another_port_and_no_open()
    {
        var (output, _) = await ServeAsync(() => Task.CompletedTask, "--port", "4600", "--no-open");

        Assert.Equal(["http://127.0.0.1:4600"], home.Server.Addresses);
        Assert.Empty(home.Browser.Opened);
        Assert.Contains("Open this link to sign in: http://127.0.0.1:4600/sign-in?token=", output.Output);
    }

    [Fact]
    public async Task With_json_it_prints_the_address_and_link_as_one_JSON_document()
    {
        var (output, _) = await ServeAsync(() => Task.CompletedTask, "--json", "--no-open");

        Assert.Equal(0, output.ExitCode);
        var served = JsonDocument.Parse(output.Output).RootElement;
        Assert.Equal("http://127.0.0.1:4590", served.GetProperty("address").GetString());
        Assert.Matches("^http://127\\.0\\.0\\.1:4590/sign-in\\?token=[A-Za-z0-9_-]{43}$", served.GetProperty("signIn").GetString());
        Assert.Contains("Stopped.", output.Error);
    }

    [Theory]
    [InlineData("localhost", "http://127.0.0.1:4590")]
    [InlineData("::1", "http://[::1]:4590")]
    public async Task Another_loopback_address(string host, string address)
    {
        await ServeAsync(() => Task.CompletedTask, "--host", host);

        Assert.Equal([address], home.Server.Addresses);
    }

    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("192.168.1.20")]
    [InlineData("::")]
    [InlineData("fonti.example")]
    public void Any_other_address_is_refused_with_exit_code_2(string host)
    {
        var result = CliRunner.Run(home, "serve", "--host", host);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Fonti listens only on this computer. Use 127.0.0.1, localhost or ::1.", result.Error);
        Assert.Empty(home.Server.Addresses);
    }

    [Fact]
    public void A_port_in_use_ends_it_with_exit_code_1()
    {
        home.Server.PortInUse = true;

        var result = CliRunner.Run(home, "serve", "--port", "4591");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Port 4591 is in use.", result.Error);
    }

    [Fact]
    public async Task The_printed_link_signs_a_browser_in_once()
    {
        await ServeAsync(async () =>
        {
            var token = LinkIn(await home.Browser.FirstLink.WaitAsync(Patience));
            using var browser = home.Server.Client();

            using var first = await browser.SendAsync(SignIn(token));
            using var again = await browser.SendAsync(SignIn(token));

            Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.Gone), (first.StatusCode, again.StatusCode));
        });
    }

    [Fact]
    public async Task With_a_name_it_listens_on_both_loopback_addresses_and_prints_the_name()
    {
        var (output, _) = await ServeAsync(() => Task.CompletedTask, "--name", "www.fonti.com", "--port", "80", "--no-open");

        Assert.Equal(["http://localhost:80"], home.Server.Addresses);
        Assert.Contains("Fonti is running at http://www.fonti.com\n", output.Output.ReplaceLineEndings("\n"));
        Assert.Matches("Open this link to sign in: http://www\\.fonti\\.com/sign-in\\?token=[A-Za-z0-9_-]{43}", output.Output);
    }

    [Theory]
    [InlineData("80", "www.fonti.com", "www.fonti.com|WWW.Fonti.com:80|127.0.0.1", "fonti.com|evil.example|www.fonti.com:81|127.0.0.1:81")]
    [InlineData("4590", "www.fonti.com", "www.fonti.com:4590|localhost:4590", "www.fonti.com|www.fonti.com:80")]
    [InlineData("4590", "www.fonti.com:80", "www.fonti.com|127.0.0.1:4590", "www.fonti.com:4590|127.0.0.1")]
    public async Task With_a_name_it_answers_to_that_name_and_port_and_no_other(string port, string name, string answered, string refused)
    {
        await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();
            foreach (var (hosts, expected) in new[] { (answered, HttpStatusCode.Unauthorized), (refused, HttpStatusCode.Forbidden) })
            {
                foreach (var host in hosts.Split('|'))
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, "/api/session");
                    request.Headers.Host = host;

                    using var response = await browser.SendAsync(request);

                    Assert.True(expected == response.StatusCode, $"{host}: {response.StatusCode}");
                }
            }
        }, "--name", name, "--port", port, "--no-open");
    }

    [Fact]
    public async Task With_a_name_a_page_at_that_name_signs_in_and_is_told_the_name()
    {
        var file = Path.Combine(home.Path, "sign-in-link");

        await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();
            var token = LinkIn(new Uri(File.ReadAllText(file).Trim()));
            using var signIn = SignIn(token, "http://www.fonti.com");
            signIn.Headers.Host = "www.fonti.com";

            using var signedIn = await browser.SendAsync(signIn);

            Assert.Equal(HttpStatusCode.NoContent, signedIn.StatusCode);
            using var session = new HttpRequestMessage(HttpMethod.Get, "/api/session");
            session.Headers.Host = "www.fonti.com";
            session.Headers.Add("Cookie", signedIn.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0]));
            using var answer = await browser.SendAsync(session);
            Assert.Equal("www.fonti.com", (await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("address").GetString());
        }, "--name", "www.fonti.com", "--port", "80", "--no-open", "--link-file", file);
    }

    [Fact]
    public async Task With_https_it_listens_for_both_and_prints_the_https_address()
    {
        var (output, _) = await ServeAsync(() => Task.CompletedTask, "--name", "www.fonti.com", "--port", "80", "--https", "443", "--no-open");

        Assert.Equal(["http://localhost:80", "https://localhost:443"], home.Server.Addresses);
        Assert.Contains("Fonti is running at https://www.fonti.com\n", output.Output.ReplaceLineEndings("\n"));
        Assert.Matches("Open this link to sign in: https://www\\.fonti\\.com/sign-in\\?token=[A-Za-z0-9_-]{43}", output.Output);
    }

    [Fact]
    public async Task With_https_it_keeps_one_certificate_for_the_name_and_no_other()
    {
        var file = Path.Combine(home.Path, "certificates", "www.fonti.com.crt");

        await ServeAsync(() => Task.CompletedTask, "--name", "www.fonti.com", "--port", "80", "--https", "443", "--no-open");
        using var first = X509CertificateLoader.LoadCertificateFromFile(file);
        await ServeAsync(() => Task.CompletedTask, "--name", "www.fonti.com", "--port", "80", "--https", "443", "--no-open");
        using var second = X509CertificateLoader.LoadCertificateFromFile(file);

        Assert.True(first.MatchesHostname("www.fonti.com"));
        Assert.False(first.MatchesHostname("fonti.com"));
        Assert.False(first.MatchesHostname("evil.example"));
        Assert.False(first.Extensions.OfType<X509BasicConstraintsExtension>().Single().CertificateAuthority);
        Assert.False(first.HasPrivateKey);
        Assert.Equal(first.Thumbprint, second.Thumbprint);
        var now = home.Clock.GetUtcNow();
        Assert.InRange(first.NotAfter.ToUniversalTime(), now.AddDays(365).UtcDateTime, now.AddDays(825).UtcDateTime);
    }

    [Fact]
    public async Task With_https_a_certificate_about_to_end_is_replaced()
    {
        var file = Path.Combine(home.Path, "certificates", "www.fonti.com.crt");
        await ServeAsync(() => Task.CompletedTask, "--name", "www.fonti.com", "--port", "80", "--https", "443", "--no-open");
        using var first = X509CertificateLoader.LoadCertificateFromFile(file);

        home.Clock.Advance(TimeSpan.FromDays(800));
        await ServeAsync(() => Task.CompletedTask, "--name", "www.fonti.com", "--port", "80", "--https", "443", "--no-open");

        using var second = X509CertificateLoader.LoadCertificateFromFile(file);
        Assert.NotEqual(first.Thumbprint, second.Thumbprint);
    }

    [Theory]
    [InlineData("80", "www.fonti.com", "443", "https://www.fonti.com|https://WWW.Fonti.com:443|http://127.0.0.1", "https://www.fonti.com:80|https://127.0.0.1|https://evil.example|http://evil.example|https://www.fonti.com:444")]
    [InlineData("4590", "www.fonti.com:80", "4591:443", "https://www.fonti.com|http://127.0.0.1:4590", "https://www.fonti.com:4591|https://127.0.0.1:4591|http://127.0.0.1:4591")]
    public async Task With_https_it_answers_to_the_name_over_https_and_to_loopback_over_http(string port, string name, string https, string answered, string refused)
    {
        await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();
            foreach (var (addresses, expected) in new[] { (answered, HttpStatusCode.Unauthorized), (refused, HttpStatusCode.Forbidden) })
            {
                foreach (var address in addresses.Split('|'))
                {
                    using var response = await browser.GetAsync(new Uri($"{address}/api/session"));

                    Assert.True(expected == response.StatusCode, $"{address}: {response.StatusCode}");
                }
            }
        }, "--name", name, "--port", port, "--https", https, "--no-open");
    }

    [Fact]
    public async Task With_https_the_name_over_http_is_sent_to_the_https_address()
    {
        await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();

            using var response = await browser.GetAsync(new Uri("http://www.fonti.com/sources?state=Proposed"));

            Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
            Assert.Equal("https://www.fonti.com/sources?state=Proposed", response.Headers.Location?.OriginalString);
        }, "--name", "www.fonti.com", "--port", "80", "--https", "443", "--no-open");
    }

    [Fact]
    public async Task With_https_a_page_at_the_name_signs_in_with_cookies_only_https_carries()
    {
        var file = Path.Combine(home.Path, "sign-in-link");

        await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();
            var link = new Uri(File.ReadAllText(file).Trim());
            using var signIn = SignIn(LinkIn(link), "https://www.fonti.com");
            signIn.RequestUri = new Uri("https://www.fonti.com/api/session");

            using var signedIn = await browser.SendAsync(signIn);

            Assert.Equal("https://www.fonti.com/sign-in", link.GetLeftPart(UriPartial.Path));
            Assert.Equal(HttpStatusCode.NoContent, signedIn.StatusCode);
            Assert.All(signedIn.Headers.GetValues("Set-Cookie"), cookie => Assert.Contains("; secure", cookie, StringComparison.OrdinalIgnoreCase));
            using var fromHttp = SignIn("any", "http://www.fonti.com");
            fromHttp.RequestUri = new Uri("https://www.fonti.com/api/session");
            using var refused = await browser.SendAsync(fromHttp);
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        }, "--name", "www.fonti.com", "--port", "80", "--https", "443", "--no-open", "--link-file", file);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("99999")]
    [InlineData("443:0")]
    [InlineData("443:443:443")]
    [InlineData("https")]
    public void An_https_port_that_is_not_a_port_is_refused_with_exit_code_2(string https)
    {
        var result = CliRunner.Run(home, "serve", "--name", "www.fonti.com", "--https", https);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("The HTTPS port must be from 1 to 65535, and may be followed by the port in the address, as in 4591:443.", result.Error);
    }

    [Fact]
    public void Https_without_a_name_is_refused_with_exit_code_2()
    {
        var result = CliRunner.Run(home, "serve", "--https", "443");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("--https needs --name: the certificate is for that name.", result.Error);
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    [InlineData("fonti")]
    [InlineData("www.fonti.com:0")]
    [InlineData("www.fonti.com:99999")]
    [InlineData("http://www.fonti.com")]
    [InlineData("www.fonti.com/path")]
    [InlineData("www fonti.com")]
    public void A_name_that_is_not_a_host_name_is_refused_with_exit_code_2(string name)
    {
        var result = CliRunner.Run(home, "serve", "--name", name);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("The name must be a host name with a dot, such as www.fonti.com, and may end with a port.", result.Error);
        Assert.Empty(home.Server.Addresses);
    }

    [Fact]
    public async Task With_a_link_file_it_keeps_a_link_that_works_in_the_file_and_removes_it_when_it_stops()
    {
        var file = Path.Combine(home.Path, "links", "sign-in-link");

        await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();
            var first = new Uri(File.ReadAllText(file).Trim());
            Assert.Matches("^http://127\\.0\\.0\\.1:4590/sign-in\\?token=[A-Za-z0-9_-]{43}$", first.AbsoluteUri);

            using var signedIn = await browser.SendAsync(SignIn(LinkIn(first)));
            var second = new Uri(File.ReadAllText(file).Trim());
            using var again = await browser.SendAsync(SignIn(LinkIn(first)));
            using var withTheNewLink = await browser.SendAsync(SignIn(LinkIn(second)));

            Assert.NotEqual(first, second);
            Assert.Equal(
                (HttpStatusCode.NoContent, HttpStatusCode.Gone, HttpStatusCode.NoContent),
                (signedIn.StatusCode, again.StatusCode, withTheNewLink.StatusCode));
        }, "--link-file", file, "--no-open");

        Assert.False(File.Exists(file));
    }

    [Fact]
    public async Task With_a_link_file_a_signed_in_browser_stays_signed_in_when_Fonti_restarts_until_it_signs_out()
    {
        var file = Path.Combine(home.Path, "sign-in-link");
        string[] cookies = [];
        var xsrf = "";
        await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();
            using var signedIn = await browser.SendAsync(SignIn(LinkIn(new Uri(File.ReadAllText(file).Trim()))));
            cookies = [.. signedIn.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0])];
            xsrf = cookies.Single(cookie => cookie.StartsWith("fonti-xsrf=", StringComparison.Ordinal))["fonti-xsrf=".Length..];
        }, "--link-file", file, "--no-open");

        var kept = File.ReadAllText(Path.Combine(home.Path, "sessions"));
        Assert.All(cookies, cookie => Assert.DoesNotContain(cookie.Split('=', 2)[1], kept, StringComparison.Ordinal));
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(Path.Combine(home.Path, "sessions")));
        }

        HttpRequestMessage WithSession(HttpMethod method)
        {
            var request = new HttpRequestMessage(method, "/api/session");
            request.Headers.Add("Cookie", cookies);
            request.Headers.Add("Origin", "http://127.0.0.1:4590");
            request.Headers.Add("X-Fonti-Xsrf", xsrf);
            return request;
        }

        await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();
            using var read = await browser.SendAsync(WithSession(HttpMethod.Get));
            using var signedOut = await browser.SendAsync(WithSession(HttpMethod.Delete));
            Assert.Equal((HttpStatusCode.OK, HttpStatusCode.NoContent), (read.StatusCode, signedOut.StatusCode));
        }, "--link-file", file, "--no-open");

        await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();
            using var read = await browser.SendAsync(WithSession(HttpMethod.Get));
            Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
        }, "--link-file", file, "--no-open");
    }

    [Fact]
    public async Task Without_a_link_file_a_restart_signs_the_browser_out()
    {
        string[] cookies = [];
        var (first, _) = await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();
            var link = await home.Browser.FirstLink.WaitAsync(Patience);
            using var signedIn = await browser.SendAsync(SignIn(LinkIn(link)));
            cookies = [.. signedIn.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0])];
        });

        await ServeAsync(async () =>
        {
            using var browser = home.Server.Client();
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/session");
            request.Headers.Add("Cookie", cookies);
            using var read = await browser.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
        }, "--no-open");

        Assert.Equal(0, first.ExitCode);
        Assert.False(File.Exists(Path.Combine(home.Path, "sessions")));
    }

    [Fact]
    public async Task It_runs_sources_whose_interval_has_passed()
    {
        var jobs = new FakeJobs(home);
        home.More = services => services.Replace(ServiceDescriptor.Singleton<IJobRunner>(jobs));
        CliRunner.Run(home, "sources");
        AddScheduledSource(TimeSpan.FromHours(6));
        home.Clock.Advance(TimeSpan.FromHours(7));

        await ServeAsync(() => jobs.Ran.Task.WaitAsync(Patience));

        Assert.Equal("src_0001", await jobs.Ran.Task);
    }

    [Fact]
    public async Task It_carries_on_with_an_interrupted_campaign_and_pauses_it_on_Ctrl_C()
    {
        var first = home.Steps = new FakeCampaignSteps { CrashAt = 2 };
        Assert.Throws<InvalidOperationException>(() => CliRunner.Run(home, "campaign", "start", Profile));
        home.Clock.Advance(TimeSpan.FromMinutes(3));
        first.CrashAt = null;
        first.HoldAt = 5;

        var (output, _) = await ServeAsync(() => first.Holding.Task.WaitAsync(Patience));

        Assert.Equal(0, output.ExitCode);
        Assert.Equal(first.Ran[2], first.Ran[3]);
        Assert.Equal(("Running", 4), Status());
        home.Clock.Advance(TimeSpan.FromMinutes(3));
        Assert.Equal(("Interrupted", 4), Status());

        var second = home.Steps = new FakeCampaignSteps { HoldAt = 0 };
        await ServeAsync(() => second.Holding.Task.WaitAsync(Patience));

        Assert.Equal(first.Ran[5], second.Ran[0]);
    }

    [Fact]
    public async Task A_campaign_another_terminal_runs_is_left_alone()
    {
        var steps = home.Steps = new FakeCampaignSteps { HoldAt = 0 };
        var terminal = Task.Run(() => CliRunner.Run(home, "campaign", "start", Profile));
        await steps.Holding.Task.WaitAsync(Patience);

        await ServeAsync(() => Task.CompletedTask);

        Assert.Single(steps.Ran);
        CliRunner.Run(home, "campaign", "stop", "cmp_0001");
        home.Clock.Advance(Application.Campaigns.RunCampaignHandler.CheckEvery);
        await terminal.WaitAsync(Patience);
    }

    /// <summary>Runs fonti serve until <paramref name="whileRunning"/> is done, then stops it as Ctrl+C does.</summary>
    private async Task<(CliResult Result, string[] Lines)> ServeAsync(Func<Task> whileRunning, params string[] options)
    {
        using var stop = new CancellationTokenSource();
        var started = home.Server.NextStart();
        var serving = Task.Run(() => CliRunner.Run(home, stop.Token, ["serve", .. options]));
        await Task.WhenAny(started, serving).WaitAsync(Patience);
        Assert.False(serving.IsCompleted, serving.IsCompleted ? serving.Result.Error : null);
        await whileRunning();
        await stop.CancelAsync();
        var result = await serving.WaitAsync(Patience);
        return (result, result.Output.Split('\n'));
    }

    private static HttpRequestMessage SignIn(string token, string origin = "http://127.0.0.1:4590")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/session") { Content = JsonContent.Create(new { token }) };
        request.Headers.Add("Origin", origin);
        return request;
    }

    private static string LinkIn(Uri link) => link.Query["?token=".Length..];

    private (string State, int StepsDone) Status()
    {
        var status = JsonDocument.Parse(CliRunner.Run(home, "campaign", "status", "cmp_0001", "--json").Output).RootElement;
        return (status.GetProperty("state").GetString()!, status.GetProperty("stepsDone").GetInt32());
    }

    private void AddScheduledSource(TimeSpan every)
    {
        using var context = home.Catalog.CreateDbContext();
        var source = new Source("Events", new Uri("https://library.example/events.rss"), SourceType.Rss);
        source.Approve(TermsVerdict.Allows, home.Clock.GetUtcNow());
        source.Schedule(every);
        context.Add(source);
        context.SaveChanges();
    }

    /// <summary>Records the first job the worker runs.</summary>
    private sealed class FakeJobs(TemporaryHome home) : IJobRunner
    {
        public TaskCompletionSource<string> Ran { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<JobOutcome> RunAsync(RunJob job, CancellationToken cancellationToken)
        {
            Ran.TrySetResult(job.SourceId);
            _ = home;
            return Task.FromResult(new JobOutcome(job.SourceId, RunResult.Succeeded, 1, null));
        }
    }
}
