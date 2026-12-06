using LogHub.Parsing;

namespace LogHub.Mediation;

public interface IEntrySource
{
    IReadOnlyList<LogEntry> GetEntries();

    void ReportBacklog(int remaining);
}
