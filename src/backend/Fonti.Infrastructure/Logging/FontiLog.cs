using Fonti.Application.Secrets;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Http;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Compact;
using Serilog.Formatting.Display;

namespace Fonti.Infrastructure.Logging;

/// <summary>Writes JSON log lines to one file a day, kept for 30 days, with secrets masked (L2-036, L2-031).</summary>
public static class FontiLog
{
    /// <param name="folder">Holds the logs folder.</param>
    /// <param name="masker">Masks every line on its way out.</param>
    /// <param name="verbose">Where each HTTP request is also printed, with --verbose.</param>
    public static Logger Create(DataFolder folder, SecretMasker masker, TextWriter? verbose = null)
    {
        var configuration = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.File(
                new MaskingFormatter(new RenderedCompactJsonFormatter(), masker),
                Path.Combine(folder.Logs, "fonti-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: null,
                retainedFileTimeLimit: TimeSpan.FromDays(30),
                shared: true);
        if (verbose is not null)
        {
            configuration.WriteTo.Sink(new RequestPrinter(verbose, new MaskingFormatter(
                new MessageTemplateTextFormatter("{Message:lj}{NewLine}"), masker)));
        }

        return configuration.CreateLogger();
    }

    /// <summary>Masks the finished line, so that no property, exception or scope can be forgotten.</summary>
    private sealed class MaskingFormatter(ITextFormatter inner, SecretMasker masker) : ITextFormatter
    {
        public void Format(LogEvent logEvent, TextWriter output)
        {
            var line = new StringWriter();
            inner.Format(logEvent, line);
            output.Write(masker.Mask(line.ToString()));
        }
    }

    private sealed class RequestPrinter(TextWriter output, ITextFormatter formatter) : ILogEventSink
    {
        private readonly Lock gate = new();

        public void Emit(LogEvent logEvent)
        {
            if (logEvent.Properties.GetValueOrDefault("SourceContext") is ScalarValue { Value: string source }
                && source == typeof(RequestLogHandler).FullName)
            {
                lock (gate)
                {
                    formatter.Format(logEvent, output);
                }
            }
        }
    }
}
