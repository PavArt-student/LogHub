using LogHub.Parsing;

namespace LogHub.Filters;

public sealed class AgeFilterHandler : LogFilterHandlerBase
{
    private readonly TimeSpan _maximumAge;
    private readonly Func<DateTime> _now;

    public AgeFilterHandler(TimeSpan maximumAge, Func<DateTime> now)
    {
        _maximumAge = maximumAge;
        _now = now;
    }

    public override bool Handle(LogEntry entry) =>
        entry.Timestamp >= _now() - _maximumAge && base.Handle(entry);
}
