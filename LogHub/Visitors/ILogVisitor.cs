using LogHub.Parsing;

namespace LogHub.Visitors;

public interface ILogVisitor
{
    void Visit(SimpleLogEntry entry);

    void Visit(ExceptionLogEntry entry);

    void Visit(MetricLogEntry entry);
}
