// Acceptance Test
// Traces to: L2-056, L2-044, L2-045, L2-046
// Description: the Campaigns screens start a campaign for a profile and a duration, list campaigns
// with their progress, open one with its coverage by category and municipality and its budgets, and
// stop and resume it by the commands' rules.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Application.Campaigns;
using Fonti.Application.Settings;
using Fonti.Domain.Campaigns;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Api.Tests.Acceptance;

public sealed class CampaignsTests : IAsyncLifetime
{
    private const string Profile = "gta-pregnancy-early-years";

    private WebHost host = null!;
    private Browser browser = null!;
    private string xsrf = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        xsrf = await host.SignInAsync(browser);
        await using var scope = host.Services.CreateAsyncScope();
        var settings = scope.ServiceProvider.GetRequiredService<ISettingsStore>();
        await settings.SaveAsync((await settings.LoadAsync(CancellationToken.None)) with { Contact = "you@example.com" }, CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task Starting_a_campaign_plans_it_runs_it_here_and_lists_it_with_the_profiles()
    {
        var (status, started) = await PostAsync("/api/campaigns", new { profile = Profile, hours = 72 });
        var list = await GetAsync("/api/campaigns");

        Assert.Equal(HttpStatusCode.Created, status);
        var line = started.GetProperty("line");
        Assert.Equal("cmp_0001", line.GetProperty("id").GetString());
        Assert.Equal("running", line.GetProperty("status").GetString());
        Assert.Equal(72, line.GetProperty("durationHours").GetInt32());
        Assert.True(line.GetProperty("steps").GetInt32() > 0);
        Assert.Equal(["cmp_0001"], host.Campaigns.Started);
        Assert.Equal("cmp_0001", list.GetProperty("campaigns")[0].GetProperty("id").GetString());
        var profile = list.GetProperty("profiles")[0];
        Assert.Equal(Profile, profile.GetProperty("id").GetString());
        Assert.Equal(line.GetProperty("steps").GetInt32(), profile.GetProperty("steps").GetInt32());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(800)]
    public async Task A_campaign_runs_from_1_hour_to_30_days(int hours)
    {
        var (status, problem) = await PostAsync("/api/campaigns", new { profile = Profile, hours });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("Choose from 1 hour to 30 days (720 hours).", problem.GetProperty("title").GetString());
        Assert.Empty(host.Campaigns.Started);
    }

    [Fact]
    public async Task A_second_campaign_for_a_profile_is_refused_and_names_the_running_one()
    {
        await PostAsync("/api/campaigns", new { profile = Profile, hours = 72 });

        var (status, problem) = await PostAsync("/api/campaigns", new { profile = Profile, hours = 24 });

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal("A campaign for this profile is already running.", problem.GetProperty("title").GetString());
        Assert.Equal("cmp_0001", problem.GetProperty("campaignId").GetString());
    }

    [Fact]
    public async Task A_campaign_shows_its_coverage_by_category_and_municipality_with_the_step_it_is_on()
    {
        await PostAsync("/api/campaigns", new { profile = Profile, hours = 72 });
        await CheckpointAsync(new StepOutcome(CandidatesFound: 3, EventsWritten: 40), new StepOutcome(CandidatesFound: 1, EventsWritten: 2));

        var campaign = await GetAsync("/api/campaigns/cmp_0001");

        var municipalities = campaign.GetProperty("municipalities").EnumerateArray().Select(m => m.GetString()).ToList();
        Assert.Equal(["Mississauga", "Toronto", "Brampton", "Caledon"], municipalities.Take(4));
        var plan = await PlanAsync();
        var first = campaign.GetProperty("coverage").EnumerateArray().Single(r => r.GetProperty("id").GetString() == plan[0].Category);
        var searched = first.GetProperty("cells")[municipalities.IndexOf(plan[0].Municipality)];
        Assert.Equal(plan[0].Municipality == plan[1].Municipality && plan[0].Category == plan[1].Category ? 4 : 3, searched.GetProperty("sources").GetInt32());
        Assert.Equal(JsonValueKind.Null, first.GetProperty("cells")[municipalities.Count - 1].ValueKind);
        var step = campaign.GetProperty("step");
        Assert.Equal(plan[2].Query, step.GetProperty("query").GetString());
        Assert.Equal(2, campaign.GetProperty("line").GetProperty("stepsDone").GetInt32());
        Assert.Equal(20_000, campaign.GetProperty("maxRequestsPerDay").GetInt32());
    }

    [Fact]
    public async Task Waiting_for_tomorrows_budget_shows_on_the_campaign()
    {
        await PostAsync("/api/campaigns", new { profile = Profile, hours = 72 });
        await ChangeAsync(c =>
        {
            c.Used(DateOnly.FromDateTime(host.Clock.GetLocalNow().DateTime), 20_000, 0);
            c.WaitUntil(host.Clock.GetUtcNow().AddHours(5));
        });

        var campaign = await GetAsync("/api/campaigns/cmp_0001");

        Assert.Equal("waiting", campaign.GetProperty("line").GetProperty("status").GetString());
        Assert.Equal(20_000, campaign.GetProperty("requestsToday").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, campaign.GetProperty("waitingUntil").ValueKind);
    }

    [Fact]
    public async Task Stop_asks_a_running_campaign_to_stop_and_stops_one_nothing_runs_then_resume_carries_on()
    {
        await PostAsync("/api/campaigns", new { profile = Profile, hours = 72 });

        var (asked, stopping) = await PostAsync("/api/campaigns/cmp_0001/stop", null);
        Assert.Equal(HttpStatusCode.Accepted, asked);
        Assert.Equal("stopping", stopping.GetProperty("line").GetProperty("status").GetString());

        // Nothing checks in, as after a crash: the next stop stops it at once.
        host.Clock.Advance(TimeSpan.FromMinutes(3));
        var (stopped, details) = await PostAsync("/api/campaigns/cmp_0001/stop", null);
        Assert.Equal(HttpStatusCode.OK, stopped);
        Assert.Equal("stopped", details.GetProperty("line").GetProperty("status").GetString());

        var (again, problem) = await PostAsync("/api/campaigns/cmp_0001/stop", null);
        Assert.Equal(HttpStatusCode.Conflict, again);
        Assert.Equal("cmp_0001 is already stopped.", problem.GetProperty("title").GetString());

        var (resumed, running) = await PostAsync("/api/campaigns/cmp_0001/resume", null);
        Assert.Equal(HttpStatusCode.OK, resumed);
        Assert.Equal("running", running.GetProperty("line").GetProperty("status").GetString());
        Assert.Equal(["cmp_0001", "cmp_0001"], host.Campaigns.Started);
    }

    [Fact]
    public async Task A_campaign_that_stopped_by_itself_says_why_until_it_is_resumed()
    {
        await PostAsync("/api/campaigns", new { profile = Profile, hours = 72 });
        await ChangeAsync(c => c.Stop(host.Clock.GetUtcNow(), "Fonti has no key for the language model."));

        var stopped = await GetAsync("/api/campaigns/cmp_0001");
        var (_, resumed) = await PostAsync("/api/campaigns/cmp_0001/resume", null);

        Assert.Equal("Fonti has no key for the language model.", stopped.GetProperty("line").GetProperty("problem").GetString());
        Assert.Equal(JsonValueKind.Null, resumed.GetProperty("line").GetProperty("problem").ValueKind);
    }

    [Fact]
    public async Task A_missing_campaign_answers_not_found()
    {
        using var response = await browser.Http.GetAsync("/api/campaigns/cmp_9999");
        var (stop, _) = await PostAsync("/api/campaigns/cmp_9999/stop", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, stop);
    }

    private async Task<IReadOnlyList<CampaignStep>> PlanAsync()
    {
        await using var scope = host.Services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<ICampaignStore>().FindAsync("cmp_0001", CancellationToken.None))!.Plan;
    }

    private Task CheckpointAsync(params StepOutcome[] outcomes) =>
        ChangeAsync(c =>
        {
            foreach (var outcome in outcomes)
            {
                c.Checkpoint(outcome, host.Clock.GetUtcNow());
            }
        });

    private async Task ChangeAsync(Action<Campaign> change)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICampaignStore>().ChangeAsync("cmp_0001", change, CancellationToken.None);
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> PostAsync(string path, object? body)
    {
        using var request = WebHost.Post(path, body ?? new { });
        request.Headers.Add("X-Fonti-Xsrf", xsrf);
        using var response = await browser.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);
}
