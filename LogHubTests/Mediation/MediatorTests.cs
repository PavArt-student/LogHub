using LogHub.Filters;
using LogHub.Import;
using LogHub.Mediation;
using LogHub.Observing;
using LogHub.Parsing;
using LogHub.Processing;
using LogHub.Visitors;

namespace LogHubTests.Mediation;

public class MediatorTests
{
    [Test]
    public void ReportBacklog_AboveThreshold_PausesImporterOnlyOnce()
    {
        var colleague = new FakeColleague();
        var mediator = new PipelineMediator(colleague, overloadThreshold: 5);

        mediator.ReportBacklog(10);
        mediator.ReportBacklog(8);

        Assert.Multiple(() =>
        {
            Assert.That(colleague.IsPaused, Is.True);
            Assert.That(colleague.PauseCalls, Is.EqualTo(1));
            Assert.That(colleague.ResumeCalls, Is.EqualTo(0));
        });
    }

    [Test]
    public void ReportBacklog_ZeroAfterPause_ResumesImporter()
    {
        var colleague = new FakeColleague();
        var diagnostics = new List<string>();
        var mediator = new PipelineMediator(colleague, 5, diagnostics.Add);

        mediator.ReportBacklog(10);
        mediator.ReportBacklog(0);

        Assert.Multiple(() =>
        {
            Assert.That(colleague.IsPaused, Is.False);
            Assert.That(colleague.PauseCalls, Is.EqualTo(1));
            Assert.That(colleague.ResumeCalls, Is.EqualTo(1));
            Assert.That(diagnostics, Has.Count.EqualTo(2));
            Assert.That(diagnostics[0], Does.Contain("приостановлен"));
            Assert.That(diagnostics[1], Does.Contain("возобновлён"));
        });
    }

    [Test]
    public void PausedImporterColleague_ReturnsEmptyBatch()
    {
        var colleague = new ImporterColleague(
            new InMemoryLogImporter("[2026-09-15 10:00:01] INFO Строка"));

        colleague.Pause();
        var pausedEntries = colleague.SupplyEntries();
        colleague.Resume();
        var resumedEntries = colleague.SupplyEntries();

        Assert.Multiple(() =>
        {
            Assert.That(colleague.IsPaused, Is.False);
            Assert.That(pausedEntries, Is.Empty);
            Assert.That(resumedEntries, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void DirectEntrySource_ReturnsEntriesFromImporter()
    {
        var source = new DirectEntrySource(
            new InMemoryLogImporter("[2026-09-15 10:00:01] INFO Строка"));

        source.ReportBacklog(123);

        Assert.That(source.GetEntries(), Has.Count.EqualTo(1));
    }

    [Test]
    public void LogProcessor_ThroughMediator_ProcessesEveryEntryAndResumesImporter()
    {
        var sink = new RecordingSink();
        var colleague = new ImporterColleague(new InMemoryLogImporter(
            "[2026-09-15 10:00:01] INFO Первая",
            "[2026-09-15 10:00:02] INFO Вторая",
            "[2026-09-15 10:00:03] INFO Третья"));
        var mediator = new PipelineMediator(colleague, overloadThreshold: 1);
        var processor = new LogProcessor(
            mediator,
            new FilterChainBuilder(LogLevel.Debug, 720).Build(string.Empty),
            new TextFormatVisitor(),
            new StatisticsVisitor(),
            [sink],
            new LogPipelineEvents(new StringWriter()));

        var result = processor.Run();

        Assert.Multiple(() =>
        {
            Assert.That(result.Read, Is.EqualTo(3));
            Assert.That(result.Written, Is.EqualTo(3));
            Assert.That(sink.Lines, Has.Count.EqualTo(3));
            Assert.That(colleague.IsPaused, Is.False);
        });
    }

    private sealed class FakeColleague : IImporterColleague
    {
        public bool IsPaused { get; private set; }

        public int PauseCalls { get; private set; }

        public int ResumeCalls { get; private set; }

        public IReadOnlyList<LogEntry> SupplyEntries() => [];

        public void Pause()
        {
            IsPaused = true;
            PauseCalls++;
        }

        public void Resume()
        {
            IsPaused = false;
            ResumeCalls++;
        }
    }
}
