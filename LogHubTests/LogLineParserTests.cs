using LogHub.Parsing;

namespace LogHubTests;

public class LogLineParserTests
{
    [Test]
    public void TryParse_ValidLine_ReturnsTrue_AndParsesAllFields()
    {
        var parser = new LogLineParser();
        const string line = "[2026-09-15 10:23:11] INFO Сервис запущен";

        var parsed = parser.TryParse(line, out var entry);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.True);
            Assert.That(entry.Timestamp, Is.EqualTo(new DateTime(2026, 9, 15, 10, 23, 11)));
            Assert.That(entry.Level, Is.EqualTo(LogLevel.Info));
            Assert.That(entry.Message, Is.EqualTo("Сервис запущен"));
        });
    }

    [Test]
    public void TryParse_LineWithoutTimestamp_ReturnsFalse()
    {
        var parser = new LogLineParser();

        var parsed = parser.TryParse("INFO Сервис запущен", out _);

        Assert.That(parsed, Is.False);
    }

    [Test]
    public void TryParse_UnknownLevel_ReturnsFalse()
    {
        var parser = new LogLineParser();

        var parsed = parser.TryParse("[2026-09-15 10:23:11] TRACE Подробности", out _);

        Assert.That(parsed, Is.False);
    }

    [Test]
    public void TryParse_EmptyOrGarbageLine_ReturnsFalse()
    {
        var parser = new LogLineParser();

        Assert.Multiple(() =>
        {
            Assert.That(parser.TryParse(string.Empty, out _), Is.False);
            Assert.That(parser.TryParse("### corrupted ###", out _), Is.False);
            Assert.That(parser.TryParse("[2026-09-15 10:23:11] INFO", out _), Is.False);
        });
    }

    [Test]
    public void TryParse_CyrillicMessage_IsPreserved()
    {
        var parser = new LogLineParser();
        const string line = "[2026-09-15 10:23:11] WARN Диск заполнен на 91 процент";

        var parsed = parser.TryParse(line, out var entry);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.True);
            Assert.That(entry.Message, Is.EqualTo("Диск заполнен на 91 процент"));
        });
    }
    [Test]
    public void TryParse_CriticalLevel_ReturnsSimpleEntry()
    {
        var parser = new LogLineParser();

        var parsed = parser.TryParse("[2026-09-15 10:00:36] CRITICAL Сервис остановлен", out var entry);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.True);
            Assert.That(entry, Is.InstanceOf<SimpleLogEntry>());
            Assert.That(entry.Level, Is.EqualTo(LogLevel.Critical));
            Assert.That(entry.Message, Is.EqualTo("Сервис остановлен"));
        });
    }

    [Test]
    public void TryParse_ExceptionLine_ReturnsExceptionEntryWithStackTrace()
    {
        var parser = new LogLineParser();

        var parsed = parser.TryParse(
            "[2026-09-15 10:00:37] ERROR EX Не удалось открыть файл | System.IO.IOException: Файл занят at App.Run()",
            out var entry);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.True);
            Assert.That(entry, Is.InstanceOf<ExceptionLogEntry>());
            var exception = (ExceptionLogEntry)entry;
            Assert.That(exception.Message, Is.EqualTo("Не удалось открыть файл"));
            Assert.That(exception.StackTrace, Is.EqualTo("System.IO.IOException: Файл занят at App.Run()"));
        });
    }

    [Test]
    public void TryParse_MetricLine_ReturnsMetricEntryWithInvariantValue()
    {
        var parser = new LogLineParser();

        var parsed = parser.TryParse("[2026-09-15 10:00:38] INFO MET requests=42.5", out var entry);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.True);
            Assert.That(entry, Is.InstanceOf<MetricLogEntry>());
            var metric = (MetricLogEntry)entry;
            Assert.That(metric.Name, Is.EqualTo("requests"));
            Assert.That(metric.Value, Is.EqualTo(42.5));
        });
    }

    [Test]
    public void TryParse_BrokenExceptionOrMetricLines_ReturnFalse()
    {
        var parser = new LogLineParser();

        Assert.Multiple(() =>
        {
            Assert.That(parser.TryParse("[2026-09-15 10:00:40] ERROR EX Строка без стека", out _), Is.False);
            Assert.That(parser.TryParse("[2026-09-15 10:00:40] ERROR EX  | stack", out _), Is.False);
            Assert.That(parser.TryParse("[2026-09-15 10:00:41] INFO MET requests", out _), Is.False);
            Assert.That(parser.TryParse("[2026-09-15 10:00:41] INFO MET requests=abc", out _), Is.False);
        });
    }

}
