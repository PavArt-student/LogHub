using LogHub.Parsing;

namespace LogHub.Observing;

public sealed class ProcessedCounterObserver : ILogPipelineObserver
{
    public int Count { get; private set; }

    public void OnEntryProcessed(LogEntry entry) => Count++;
}
