using LogHub.Filters;
using LogHub.Parsing;

namespace LogHubTests.Filters;

public class FilterChainTests
{
    [Test]
    public void LevelFilter_RejectsEntriesBelowMinimum_AndPassesTheRest()
    {
        var chain = new FilterChainBuilder(LogLevel.Info, 720).Build("level");

        Assert.Multiple(() =>
        {
            Assert.That(chain.Handle(Entry(LogLevel.Debug)), Is.False);
            Assert.That(chain.Handle(Entry(LogLevel.Info)), Is.True);
            Assert.That(chain.Handle(Entry(LogLevel.Critical)), Is.True);
        });
    }

    [Test]
    public void AgeFilter_UsesInjectedClock()
    {
        var now = new DateTime(2026, 9, 15, 12, 0, 0);
        var chain = new FilterChainBuilder(LogLevel.Debug, 1, () => now).Build("age");

        Assert.Multiple(() =>
        {
            Assert.That(chain.Handle(Entry(LogLevel.Info, new DateTime(2026, 9, 15, 11, 30, 0))), Is.True);
            Assert.That(chain.Handle(Entry(LogLevel.Info, new DateTime(2026, 9, 15, 10, 30, 0))), Is.False);
        });
    }

    [Test]
    public void DeduplicationFilter_PassesFirstOccurrence_AndRejectsDuplicates()
    {
        var chain = new FilterChainBuilder(LogLevel.Debug, 720).Build("dedup");
        var entry = Entry(LogLevel.Info);

        Assert.Multiple(() =>
        {
            Assert.That(chain.Handle(entry), Is.True);
            Assert.That(chain.Handle(entry), Is.False);
            Assert.That(chain.Handle(Entry(LogLevel.Info, message: "другая")), Is.True);
        });
    }

    [Test]
    public void EmptyChain_PassesEveryEntry()
    {
        var builder = new FilterChainBuilder(LogLevel.Debug, 720);

        Assert.Multiple(() =>
        {
            foreach (var filters in new string?[] { null, string.Empty, "   " })
            {
                var chain = builder.Build(filters);
                Assert.That(chain.Handle(Entry(LogLevel.Debug)), Is.True);
                Assert.That(chain.Handle(Entry(LogLevel.Critical)), Is.True);
            }

            Assert.That(builder.Build(Array.Empty<string>()).Handle(Entry(LogLevel.Info)), Is.True);
        });
    }

    [Test]
    public void OrderFromConfiguration_ChangesHowManyEntriesReachTheNextLink()
    {
        var entries = new[]
        {
            Entry(LogLevel.Debug),
            Entry(LogLevel.Info),
            Entry(LogLevel.Info)
        };

        var seenByTailWhenLevelFirst = 0;
        var levelFirstBuilder = new FilterChainBuilder(LogLevel.Info, 720);
        levelFirstBuilder.Register("record", () => new CountingFilterHandler(value => seenByTailWhenLevelFirst = value));
        var levelFirst = levelFirstBuilder.Build(["level", "record"]);

        var seenByTailWhenRecordFirst = 0;
        var recordFirstBuilder = new FilterChainBuilder(LogLevel.Info, 720);
        recordFirstBuilder.Register("record", () => new CountingFilterHandler(value => seenByTailWhenRecordFirst = value));
        var recordFirst = recordFirstBuilder.Build(["record", "level"]);

        foreach (var entry in entries)
        {
            levelFirst.Handle(entry);
            recordFirst.Handle(entry);
        }

        Assert.Multiple(() =>
        {
            Assert.That(seenByTailWhenLevelFirst, Is.EqualTo(2));
            Assert.That(seenByTailWhenRecordFirst, Is.EqualTo(3));
        });
    }

    [Test]
    public void NewFilter_CanBeAddedThroughRegistry_WithoutChangingExistingFilters()
    {
        var builder = new FilterChainBuilder(LogLevel.Info, 720);
        builder.Register("no-debug", () => new BlockDebugFilterHandler());

        var chain = builder.Build(["no-debug"]);

        Assert.Multiple(() =>
        {
            Assert.That(chain.Handle(Entry(LogLevel.Debug)), Is.False);
            Assert.That(chain.Handle(Entry(LogLevel.Info)), Is.True);
        });
    }

    [Test]
    public void UnknownFilterName_ThrowsInvalidOperationException()
    {
        var builder = new FilterChainBuilder(LogLevel.Info, 720);

        var exception = Assert.Throws<InvalidOperationException>(
            () => builder.Build("level,unknown"));

        Assert.That(exception!.Message, Does.Contain("unknown"));
    }

    private static LogEntry Entry(
        LogLevel level,
        DateTime? timestamp = null,
        string message = "запись") =>
        new SimpleLogEntry(timestamp ?? new DateTime(2026, 9, 15, 10, 0, 0), level, message);

    private sealed class CountingFilterHandler : LogFilterHandlerBase
    {
        private readonly Action<int> _report;
        private int _seen;

        public CountingFilterHandler(Action<int> report)
        {
            _report = report;
        }

        public override bool Handle(LogEntry entry)
        {
            _seen++;
            _report(_seen);
            return base.Handle(entry);
        }
    }

    private sealed class BlockDebugFilterHandler : LogFilterHandlerBase
    {
        public override bool Handle(LogEntry entry) =>
            entry.Level != LogLevel.Debug && base.Handle(entry);
    }
}
