using LogHub.Visitors;

namespace LogHub.Parsing;

public sealed record MetricLogEntry(
    DateTime Timestamp,
    LogLevel Level,
    string Name,
    double Value)
    : LogEntry(Timestamp, Level, Name)
{
    public override void Accept(ILogVisitor visitor) => visitor.Visit(this);
}
