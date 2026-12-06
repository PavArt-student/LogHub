using LogHub.Filters;
using LogHub.Mediation;
using LogHub.Observing;
using LogHub.Parsing;
using LogHub.Sinks;
using LogHub.Visitors;

namespace LogHub.Processing;

public sealed class LogProcessor
{
    private readonly IEntrySource _source;
    private readonly ILogFilterHandler _filterChain;
    private readonly TextFormatVisitor _formatter;
    private readonly StatisticsVisitor _statistics;
    private readonly IReadOnlyList<ILogSink> _sinks;
    private readonly LogPipelineEvents _events;

    public LogProcessor(
        IEntrySource source,
        ILogFilterHandler filterChain,
        TextFormatVisitor formatter,
        StatisticsVisitor statistics,
        IEnumerable<ILogSink> sinks,
        LogPipelineEvents events)
    {
        _source = source;
        _filterChain = filterChain;
        _formatter = formatter;
        _statistics = statistics;
        _sinks = sinks.ToList();
        _events = events;
    }

    public ProcessingResult Run()
    {
        var entries = _source.GetEntries();
        var read = entries.Count;
        var handled = 0;
        var written = 0;
        var skipped = 0;

        foreach (var entry in entries)
        {
            handled++;

            if (!_filterChain.Handle(entry))
            {
                skipped++;
                _source.ReportBacklog(read - handled);
                continue;
            }

            var formatted = _formatter.Format(entry);
            foreach (var sink in _sinks)
            {
                sink.Write(formatted);
            }

            entry.Accept(_statistics);
            _events.NotifyEntryProcessed(entry);
            written++;

            _source.ReportBacklog(read - handled);
        }

        return new ProcessingResult(read, written, skipped);
    }
}
