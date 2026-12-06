using LogHub.Observing;
using LogHub.Parsing;

namespace LogHubTests.Observing;

public class ObserverTests
{
    [Test]
    public void SubscribedPushObserver_ReceivesEveryEntry()
    {
        var events = new LogPipelineEvents(new StringWriter());
        var observer = new RecordingObserver();
        events.Subscribe(observer);

        events.NotifyEntryProcessed(Entry(1, LogLevel.Info));
        events.NotifyEntryProcessed(Entry(2, LogLevel.Error));

        Assert.Multiple(() =>
        {
            Assert.That(observer.Entries, Has.Count.EqualTo(2));
            Assert.That(events.ProcessedCount, Is.EqualTo(2));
            Assert.That(events.LastProcessedEntry, Is.SameAs(observer.Entries[^1]));
        });
    }

    [Test]
    public void UnsubscribedPushObserver_DoesNotReceiveEvents()
    {
        var events = new LogPipelineEvents(new StringWriter());
        var observer = new RecordingObserver();
        events.Subscribe(observer);
        events.Unsubscribe(observer);

        events.NotifyEntryProcessed(Entry(1, LogLevel.Info));

        Assert.That(observer.Entries, Is.Empty);
    }

    [Test]
    public void UnsubscribedPullObserver_DoesNotReceiveEvents()
    {
        var events = new LogPipelineEvents(new StringWriter());
        var observer = new PullRecorder();
        events.Subscribe(observer);
        events.Unsubscribe(observer);

        events.NotifyEntryProcessed(Entry(1, LogLevel.Info));

        Assert.That(observer.Notifications, Is.EqualTo(0));
    }

    [Test]
    public void ExceptionInOneObserver_DoesNotStopTheOthers()
    {
        var errorWriter = new StringWriter();
        var events = new LogPipelineEvents(errorWriter);
        var failing = new FailingObserver();
        var healthy = new RecordingObserver();
        events.Subscribe(failing);
        events.Subscribe(healthy);

        events.NotifyEntryProcessed(Entry(1, LogLevel.Info));

        Assert.Multiple(() =>
        {
            Assert.That(healthy.Entries, Has.Count.EqualTo(1));
            Assert.That(errorWriter.ToString(), Does.Contain(nameof(FailingObserver)));
        });
    }

    [Test]
    public void PushAndPullModels_ProduceSameResultOnSameData()
    {
        var events = new LogPipelineEvents(new StringWriter());
        var pushObserver = new ProcessedCounterObserver();
        var pullObserver = new PullCounterObserver(events);
        events.Subscribe(pushObserver);
        events.Subscribe(pullObserver);

        for (var index = 1; index <= 5; index++)
        {
            events.NotifyEntryProcessed(Entry(index, LogLevel.Info));
        }

        Assert.Multiple(() =>
        {
            Assert.That(pushObserver.Count, Is.EqualTo(5));
            Assert.That(pullObserver.Count, Is.EqualTo(5));
            Assert.That(pullObserver.Count, Is.EqualTo(pushObserver.Count));
        });
    }

    [Test]
    public void CriticalAlertObserver_ReactsOnlyToCriticalEntries()
    {
        var output = new StringWriter();
        var events = new LogPipelineEvents(output);
        var alert = new CriticalAlertObserver(output);
        events.Subscribe(alert);
        events.Subscribe(new ProcessedCounterObserver());

        events.NotifyEntryProcessed(Entry(1, LogLevel.Info));
        events.NotifyEntryProcessed(Entry(2, LogLevel.Critical));
        events.NotifyEntryProcessed(Entry(3, LogLevel.Error));

        Assert.Multiple(() =>
        {
            Assert.That(alert.Alerts, Has.Count.EqualTo(1));
            Assert.That(alert.Alerts[0], Does.Contain("критическая"));
            Assert.That(events.ProcessedCount, Is.EqualTo(3));
        });
    }

    [Test]
    public void ConsoleLogObserver_WritesShortProcessedLine()
    {
        var output = new StringWriter();
        var events = new LogPipelineEvents(output);
        events.Subscribe(new ConsoleLogObserver(output));

        events.NotifyEntryProcessed(Entry(1, LogLevel.Warning));

        Assert.That(output.ToString(), Does.Contain("→ обработана: 2026-09-15 10:00:01 [WARN]"));
    }

    private static LogEntry Entry(int second, LogLevel level) =>
        new SimpleLogEntry(
            new DateTime(2026, 9, 15, 10, 0, second),
            level,
            level == LogLevel.Critical ? "критическая запись" : "запись");

    private sealed class RecordingObserver : ILogPipelineObserver
    {
        public List<LogEntry> Entries { get; } = [];

        public void OnEntryProcessed(LogEntry entry) => Entries.Add(entry);
    }

    private sealed class FailingObserver : ILogPipelineObserver
    {
        public void OnEntryProcessed(LogEntry entry) =>
            throw new InvalidOperationException("сбой наблюдателя");
    }

    private sealed class PullRecorder : ILogPullObserver
    {
        public int Notifications { get; private set; }

        public void OnEntriesChanged() => Notifications++;
    }
}
