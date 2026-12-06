using LogHub.Parsing;

namespace LogHub.Filters;

public abstract class LogFilterHandlerBase : ILogFilterHandler
{
    private ILogFilterHandler? _next;

    public ILogFilterHandler SetNext(ILogFilterHandler next)
    {
        ArgumentNullException.ThrowIfNull(next);
        _next = next;
        return next;
    }

    public virtual bool Handle(LogEntry entry) => _next?.Handle(entry) ?? true;
}
