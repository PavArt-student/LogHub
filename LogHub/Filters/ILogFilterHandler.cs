using LogHub.Parsing;

namespace LogHub.Filters;

public interface ILogFilterHandler
{
    ILogFilterHandler SetNext(ILogFilterHandler next);

    bool Handle(LogEntry entry);
}
