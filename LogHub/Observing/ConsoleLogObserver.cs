using System.Globalization;
using LogHub.Parsing;

namespace LogHub.Observing;

public sealed class ConsoleLogObserver : ILogPipelineObserver
{
    private readonly TextWriter _output;

    public ConsoleLogObserver(TextWriter? output = null)
    {
        _output = output ?? Console.Out;
    }

    public void OnEntryProcessed(LogEntry entry) =>
        _output.WriteLine(
            $"→ обработана: {entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} " +
            $"[{LogLevelNames.ToText(entry.Level)}]");
}
