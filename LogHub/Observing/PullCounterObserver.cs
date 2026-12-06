namespace LogHub.Observing;

public sealed class PullCounterObserver : ILogPullObserver
{
    private readonly LogPipelineEvents _events;

    public PullCounterObserver(LogPipelineEvents events)
    {
        _events = events;
    }

    public int Count { get; private set; }

    public void OnEntriesChanged() => Count = _events.ProcessedCount;
}
