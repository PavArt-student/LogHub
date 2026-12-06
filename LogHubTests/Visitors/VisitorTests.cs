using LogHub.Parsing;
using LogHub.Visitors;

namespace LogHubTests.Visitors;

public class VisitorTests
{
    [Test]
    public void TextFormatVisitor_SimpleEntry_MatchesLegacyFormat()
    {
        var visitor = new TextFormatVisitor();
        var entry = new SimpleLogEntry(
            new DateTime(2026, 9, 15, 10, 0, 1),
            LogLevel.Info,
            "Сервис запущен");

        var text = visitor.Format(entry);

        Assert.That(text, Is.EqualTo("2026-09-15 10:00:01 [INFO] Сервис запущен"));
    }

    [Test]
    public void TextFormatVisitor_ExceptionEntry_AddsIndentedStackTrace()
    {
        var visitor = new TextFormatVisitor();
        var entry = new ExceptionLogEntry(
            new DateTime(2026, 9, 15, 10, 0, 5),
            LogLevel.Error,
            "Не удалось открыть файл",
            "System.IO.IOException: Файл занят at App.Run()");

        var text = visitor.Format(entry);

        Assert.That(
            text,
            Is.EqualTo(
                "2026-09-15 10:00:05 [ERROR] Не удалось открыть файл\n" +
                "    System.IO.IOException: Файл занят at App.Run()"));
    }

    [Test]
    public void TextFormatVisitor_MetricEntry_UsesMetricFormat()
    {
        var visitor = new TextFormatVisitor();
        var entry = new MetricLogEntry(
            new DateTime(2026, 9, 15, 10, 0, 9),
            LogLevel.Info,
            "requests",
            42.5);

        var text = visitor.Format(entry);

        Assert.That(text, Is.EqualTo("2026-09-15 10:00:09 [INFO] METRIC requests = 42.5"));
    }

    [Test]
    public void StatisticsVisitor_CountsEntriesByType()
    {
        var statistics = new StatisticsVisitor();

        new SimpleLogEntry(new DateTime(2026, 9, 15, 10, 0, 1), LogLevel.Info, "a").Accept(statistics);
        new SimpleLogEntry(new DateTime(2026, 9, 15, 10, 0, 2), LogLevel.Info, "b").Accept(statistics);
        new ExceptionLogEntry(new DateTime(2026, 9, 15, 10, 0, 3), LogLevel.Error, "c", "stack")
            .Accept(statistics);
        new MetricLogEntry(new DateTime(2026, 9, 15, 10, 0, 4), LogLevel.Info, "m", 1.0)
            .Accept(statistics);

        Assert.Multiple(() =>
        {
            Assert.That(statistics.SimpleCount, Is.EqualTo(2));
            Assert.That(statistics.ExceptionCount, Is.EqualTo(1));
            Assert.That(statistics.MetricCount, Is.EqualTo(1));
            Assert.That(statistics.TotalCount, Is.EqualTo(4));
        });
    }

    [Test]
    public void NewVisitor_IsAddedWithoutChangingEntryClasses()
    {
        var visitor = new CollectingVisitor();

        new SimpleLogEntry(new DateTime(2026, 9, 15, 10, 0, 1), LogLevel.Info, "a").Accept(visitor);
        new ExceptionLogEntry(new DateTime(2026, 9, 15, 10, 0, 2), LogLevel.Error, "b", "stack")
            .Accept(visitor);
        new MetricLogEntry(new DateTime(2026, 9, 15, 10, 0, 3), LogLevel.Info, "m", 3.0)
            .Accept(visitor);

        Assert.That(visitor.Messages, Is.EqualTo(new[] { "simple:a", "exception:b", "metric:m" }));
    }

    [Test]
    public void EachEntry_DispatchesToItsOwnVisitOverload()
    {
        var visitor = new RecordingVisitor();

        new SimpleLogEntry(new DateTime(2026, 9, 15, 10, 0, 1), LogLevel.Info, "a").Accept(visitor);
        new ExceptionLogEntry(new DateTime(2026, 9, 15, 10, 0, 2), LogLevel.Error, "b", "stack")
            .Accept(visitor);
        new MetricLogEntry(new DateTime(2026, 9, 15, 10, 0, 3), LogLevel.Info, "m", 3.0)
            .Accept(visitor);

        Assert.That(visitor.Calls, Is.EqualTo(new[] { "simple", "exception", "metric" }));
    }

    private sealed class RecordingVisitor : ILogVisitor
    {
        public List<string> Calls { get; } = [];

        public void Visit(SimpleLogEntry entry) => Calls.Add("simple");

        public void Visit(ExceptionLogEntry entry) => Calls.Add("exception");

        public void Visit(MetricLogEntry entry) => Calls.Add("metric");
    }

    private sealed class CollectingVisitor : ILogVisitor
    {
        public List<string> Messages { get; } = [];

        public void Visit(SimpleLogEntry entry) => Messages.Add($"simple:{entry.Message}");

        public void Visit(ExceptionLogEntry entry) => Messages.Add($"exception:{entry.Message}");

        public void Visit(MetricLogEntry entry) => Messages.Add($"metric:{entry.Name}");
    }
}
