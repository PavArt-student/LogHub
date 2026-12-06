using LogHub.Visitors;

namespace LogHub.Parsing;

public sealed record ExceptionLogEntry(
    DateTime Timestamp,
    LogLevel Level,
    string Message,
    string StackTrace)
    : LogEntry(Timestamp, Level, Message)
{
    public override void Accept(ILogVisitor visitor) => visitor.Visit(this);
}
