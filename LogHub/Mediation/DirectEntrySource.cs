using LogHub.Import;
using LogHub.Parsing;

namespace LogHub.Mediation;

public sealed class DirectEntrySource : IEntrySource
{
    private readonly ILogImporter _importer;

    public DirectEntrySource(ILogImporter importer)
    {
        _importer = importer;
    }

    public IReadOnlyList<LogEntry> GetEntries() => _importer.Import();

    public void ReportBacklog(int remaining)
    {
    }
}
