using System.Globalization;
using LogHub.Parsing;

namespace LogHub.Observing;

public sealed class CriticalAlertObserver : ILogPipelineObserver
{
    private readonly TextWriter _output;

    public CriticalAlertObserver(TextWriter? output = null)
    {
        _output = output ?? Console.Out;
    }

    public List<string> Alerts { get; } = [];

    public void OnEntryProcessed(LogEntry entry)
    {
        if (entry.Level != LogLevel.Critical)
        {
            return;
        }

        var alert =
            $"ALERT: {entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} " +
            $"{entry.Message}";
        Alerts.Add(alert);
        _output.WriteLine(alert);
    }
}
