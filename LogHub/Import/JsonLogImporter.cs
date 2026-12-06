using System.Globalization;
using System.Text;
using System.Text.Json;
using LogHub.Parsing;

namespace LogHub.Import;

public sealed class JsonLogImporter : LogImporterBase
{
    private readonly string? _path;
    private readonly Stream? _providedStream;
    private readonly long _startPosition;
    private StreamReader? _reader;
    private Stream? _stream;
    private bool _ownsStream;

    public JsonLogImporter(string path)
    {
        _path = path;
    }

    public JsonLogImporter(Stream stream)
    {
        _providedStream = stream;
        _startPosition = stream.CanSeek ? stream.Position : 0;
    }

    protected override void Open()
    {
        if (_path is not null)
        {
            _stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read);
            _ownsStream = true;
        }
        else
        {
            _stream = _providedStream!;
            _ownsStream = false;
            if (_stream.CanSeek)
            {
                _stream.Position = _startPosition;
            }
        }

        _reader = new StreamReader(
            _stream,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1024,
            leaveOpen: true);
    }

    protected override IEnumerable<string> ReadRaw()
    {
        while (_reader!.ReadLine() is { } line)
        {
            yield return line;
        }
    }

    protected override bool TryParse(string raw, out LogEntry entry)
    {
        entry = default!;

        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (!TryReadTimestamp(root, out var timestamp) ||
                !TryReadLevel(root, out var level))
            {
                return false;
            }

            var type = ReadType(root);

            return type switch
            {
                "exception" => TryReadException(root, timestamp, level, out entry),
                "metric" => TryReadMetric(root, timestamp, level, out entry),
                "simple" or null => TryReadSimple(root, timestamp, level, out entry),
                _ => false
            };
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryReadTimestamp(JsonElement root, out DateTime timestamp)
    {
        timestamp = default;

        if (!root.TryGetProperty("timestamp", out var timestampElement) ||
            timestampElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var timestampText = timestampElement.GetString();
        return timestampText is not null &&
               DateTime.TryParseExact(
                   timestampText,
                   "yyyy-MM-dd HH:mm:ss",
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.None,
                   out timestamp);
    }

    private static bool TryReadLevel(JsonElement root, out LogLevel level)
    {
        level = default;

        if (!root.TryGetProperty("level", out var levelElement) ||
            levelElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var levelText = levelElement.GetString();
        return levelText is not null && LogLevelNames.TryParse(levelText, out level);
    }

    private static string? ReadType(JsonElement root)
    {
        if (!root.TryGetProperty("type", out var typeElement) ||
            typeElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return typeElement.GetString()?.ToLowerInvariant();
    }

    private static bool TryReadSimple(
        JsonElement root,
        DateTime timestamp,
        LogLevel level,
        out LogEntry entry)
    {
        entry = default!;

        if (!TryReadString(root, "message", out var message))
        {
            return false;
        }

        entry = new SimpleLogEntry(timestamp, level, message);
        return true;
    }

    private static bool TryReadException(
        JsonElement root,
        DateTime timestamp,
        LogLevel level,
        out LogEntry entry)
    {
        entry = default!;

        if (!TryReadString(root, "message", out var message) ||
            !TryReadString(root, "stackTrace", out var stackTrace))
        {
            return false;
        }

        entry = new ExceptionLogEntry(timestamp, level, message, stackTrace);
        return true;
    }

    private static bool TryReadMetric(
        JsonElement root,
        DateTime timestamp,
        LogLevel level,
        out LogEntry entry)
    {
        entry = default!;

        if (!TryReadString(root, "metricName", out var name) ||
            !root.TryGetProperty("metricValue", out var valueElement) ||
            valueElement.ValueKind != JsonValueKind.Number ||
            !valueElement.TryGetDouble(out var value))
        {
            return false;
        }

        entry = new MetricLogEntry(timestamp, level, name, value);
        return true;
    }

    private static bool TryReadString(JsonElement root, string property, out string value)
    {
        value = string.Empty;

        if (!root.TryGetProperty(property, out var element) ||
            element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var text = element.GetString();
        if (text is null)
        {
            return false;
        }

        value = text;
        return true;
    }

    protected override void Close()
    {
        _reader?.Dispose();
        _reader = null;

        if (_ownsStream)
        {
            _stream?.Dispose();
        }

        _stream = null;
        _ownsStream = false;
    }
}
