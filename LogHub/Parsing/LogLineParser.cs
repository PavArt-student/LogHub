using System.Globalization;
using System.Text.RegularExpressions;

namespace LogHub.Parsing;

public sealed class LogLineParser
{
    private const string ExceptionPrefix = "EX ";
    private const string MetricPrefix = "MET ";

    private readonly Regex _pattern = new(
        @"^\[(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})\] (DEBUG|INFO|WARN|ERROR|CRITICAL) (.+)$",
        RegexOptions.Compiled);

    public bool TryParse(string? line, out LogEntry entry)
    {
        entry = default!;

        if (string.IsNullOrEmpty(line))
        {
            return false;
        }

        var match = _pattern.Match(line);
        if (!match.Success)
        {
            return false;
        }

        if (!DateTime.TryParseExact(
                match.Groups[1].Value,
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var timestamp))
        {
            return false;
        }

        if (!LogLevelNames.TryParse(match.Groups[2].Value, out var level))
        {
            return false;
        }

        var message = match.Groups[3].Value;

        if (message.StartsWith(ExceptionPrefix, StringComparison.Ordinal))
        {
            return TryParseException(timestamp, level, message, out entry);
        }

        if (message.StartsWith(MetricPrefix, StringComparison.Ordinal))
        {
            return TryParseMetric(timestamp, level, message, out entry);
        }

        entry = new SimpleLogEntry(timestamp, level, message);
        return true;
    }

    private static bool TryParseException(
        DateTime timestamp,
        LogLevel level,
        string message,
        out LogEntry entry)
    {
        entry = default!;

        var body = message[ExceptionPrefix.Length..];
        var separatorIndex = body.IndexOf(" | ", StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            return false;
        }

        var reason = body[..separatorIndex].Trim();
        var stackTrace = body[(separatorIndex + 3)..].Trim();
        if (reason.Length == 0 || stackTrace.Length == 0)
        {
            return false;
        }

        entry = new ExceptionLogEntry(timestamp, level, reason, stackTrace);
        return true;
    }

    private static bool TryParseMetric(
        DateTime timestamp,
        LogLevel level,
        string message,
        out LogEntry entry)
    {
        entry = default!;

        var body = message[MetricPrefix.Length..];
        var separatorIndex = body.IndexOf('=');
        if (separatorIndex <= 0)
        {
            return false;
        }

        var name = body[..separatorIndex].Trim();
        var valueText = body[(separatorIndex + 1)..].Trim();
        if (name.Length == 0 || valueText.Length == 0)
        {
            return false;
        }

        if (!double.TryParse(
                valueText,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var value))
        {
            return false;
        }

        entry = new MetricLogEntry(timestamp, level, name, value);
        return true;
    }
}
