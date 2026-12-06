using LogHub.Parsing;

namespace LogHub.Filters;

public sealed class DeduplicationFilterHandler : LogFilterHandlerBase
{
    private readonly HashSet<LogEntry> _seen = [];

    public override bool Handle(LogEntry entry) =>
        _seen.Add(entry) && base.Handle(entry);
}
