using LogHub.Parsing;

namespace LogHub.Observing;

public sealed class LogPipelineEvents
{
    private readonly List<ILogPipelineObserver> _pushObservers = [];
    private readonly List<ILogPullObserver> _pullObservers = [];
    private readonly TextWriter _errorWriter;

    public LogPipelineEvents(TextWriter? errorWriter = null)
    {
        _errorWriter = errorWriter ?? Console.Error;
    }

    public int ProcessedCount { get; private set; }

    public LogEntry? LastProcessedEntry { get; private set; }

    public int PushObserverCount => _pushObservers.Count;

    public int PullObserverCount => _pullObservers.Count;

    public void Subscribe(ILogPipelineObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (!_pushObservers.Contains(observer))
        {
            _pushObservers.Add(observer);
        }
    }

    public void Unsubscribe(ILogPipelineObserver observer) => _pushObservers.Remove(observer);

    public void Subscribe(ILogPullObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (!_pullObservers.Contains(observer))
        {
            _pullObservers.Add(observer);
        }
    }

    public void Unsubscribe(ILogPullObserver observer) => _pullObservers.Remove(observer);

    public void NotifyEntryProcessed(LogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        ProcessedCount++;
        LastProcessedEntry = entry;

        foreach (var observer in _pushObservers.ToArray())
        {
            try
            {
                observer.OnEntryProcessed(entry);
            }
            catch (Exception exception)
            {
                _errorWriter.WriteLine(
                    $"Наблюдатель {observer.GetType().Name} завершился с ошибкой: {exception.Message}");
            }
        }

        foreach (var observer in _pullObservers.ToArray())
        {
            try
            {
                observer.OnEntriesChanged();
            }
            catch (Exception exception)
            {
                _errorWriter.WriteLine(
                    $"Наблюдатель {observer.GetType().Name} завершился с ошибкой: {exception.Message}");
            }
        }
    }
}
