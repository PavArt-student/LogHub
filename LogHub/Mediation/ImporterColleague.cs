using LogHub.Import;
using LogHub.Parsing;

namespace LogHub.Mediation;

public sealed class ImporterColleague : IImporterColleague
{
    private readonly ILogImporter _importer;

    public ImporterColleague(ILogImporter importer)
    {
        _importer = importer;
    }

    public bool IsPaused { get; private set; }

    public IReadOnlyList<LogEntry> SupplyEntries() =>
        IsPaused ? [] : _importer.Import();

    public void Pause() => IsPaused = true;

    public void Resume() => IsPaused = false;
}
