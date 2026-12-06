using System.Globalization;
using LogHub.Parsing;

namespace LogHub.Visitors;

public sealed class TextFormatVisitor : ILogVisitor
{
    private string _result = string.Empty;

    public string Format(LogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        _result = string.Empty;
        entry.Accept(this);
        return _result;
    }

    public void Visit(SimpleLogEntry entry) => _result = FormatHeader(entry);

    public void Visit(ExceptionLogEntry entry) =>
        _result = $"{FormatHeader(entry)}\n    {entry.StackTrace}";

    public void Visit(MetricLogEntry entry) =>
        _result =
            $"{FormatTimestamp(entry.Timestamp)} [{LogLevelNames.ToText(entry.Level)}] " +
            $"METRIC {entry.Name} = {entry.Value.ToString(CultureInfo.InvariantCulture)}";

    private static string FormatHeader(LogEntry entry) =>
        $"{FormatTimestamp(entry.Timestamp)} [{LogLevelNames.ToText(entry.Level)}] {entry.Message}";

    private static string FormatTimestamp(DateTime timestamp) =>
        timestamp.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
