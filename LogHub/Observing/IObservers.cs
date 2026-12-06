using LogHub.Parsing;

namespace LogHub.Observing;

public interface ILogPipelineObserver
{
    void OnEntryProcessed(LogEntry entry);
}

public interface ILogPullObserver
{
    void OnEntriesChanged();
}
