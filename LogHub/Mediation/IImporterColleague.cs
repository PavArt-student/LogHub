using LogHub.Parsing;

namespace LogHub.Mediation;

public interface IImporterColleague
{
    IReadOnlyList<LogEntry> SupplyEntries();

    void Pause();

    void Resume();

    bool IsPaused { get; }
}
