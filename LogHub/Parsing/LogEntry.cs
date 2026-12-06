using LogHub.Visitors;

namespace LogHub.Parsing;

public abstract record LogEntry(DateTime Timestamp, LogLevel Level, string Message)
{
    public abstract void Accept(ILogVisitor visitor);
}

public sealed record SimpleLogEntry(DateTime Timestamp, LogLevel Level, string Message)
    : LogEntry(Timestamp, Level, Message)
{
    public override void Accept(ILogVisitor visitor) => visitor.Visit(this);
}
