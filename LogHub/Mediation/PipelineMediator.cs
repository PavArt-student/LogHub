using LogHub.Parsing;

namespace LogHub.Mediation;

public sealed class PipelineMediator : IEntrySource
{
    private readonly IImporterColleague _colleague;
    private readonly int _overloadThreshold;
    private readonly Action<string>? _diagnose;

    public PipelineMediator(
        IImporterColleague colleague,
        int overloadThreshold,
        Action<string>? diagnose = null)
    {
        _colleague = colleague;
        _overloadThreshold = overloadThreshold;
        _diagnose = diagnose;
    }

    public IReadOnlyList<LogEntry> GetEntries() => _colleague.SupplyEntries();

    public void ReportBacklog(int remaining)
    {
        if (remaining > _overloadThreshold && !_colleague.IsPaused)
        {
            _colleague.Pause();
            _diagnose?.Invoke(
                $"Импорт приостановлен: в очереди {remaining} записей, порог {_overloadThreshold}.");
            return;
        }

        if (remaining == 0 && _colleague.IsPaused)
        {
            _colleague.Resume();
            _diagnose?.Invoke("Импорт возобновлён: очередь обработана.");
        }
    }
}
