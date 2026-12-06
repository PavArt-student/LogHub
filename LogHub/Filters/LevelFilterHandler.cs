using LogHub.Parsing;

namespace LogHub.Filters;

public sealed class LevelFilterHandler : LogFilterHandlerBase
{
    private readonly LogLevel _minimum;

    public LevelFilterHandler(LogLevel minimum)
    {
        _minimum = minimum;
    }

    public override bool Handle(LogEntry entry) =>
        entry.Level >= _minimum && base.Handle(entry);
}
