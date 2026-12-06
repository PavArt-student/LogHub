using LogHub.Parsing;

namespace LogHub.Filters;

public sealed class FilterChainBuilder
{
    private readonly Dictionary<string, Func<ILogFilterHandler>> _factories;

    public FilterChainBuilder(
        LogLevel minimumLevel,
        double maximumAgeHours,
        Func<DateTime>? now = null)
    {
        var clock = now ?? (() => DateTime.Now);
        _factories = new Dictionary<string, Func<ILogFilterHandler>>(StringComparer.OrdinalIgnoreCase)
        {
            ["level"] = () => new LevelFilterHandler(minimumLevel),
            ["age"] = () => new AgeFilterHandler(TimeSpan.FromHours(maximumAgeHours), clock),
            ["dedup"] = () => new DeduplicationFilterHandler()
        };
    }

    public void Register(string name, Func<ILogFilterHandler> factory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(factory);
        _factories[name.Trim()] = factory;
    }

    public ILogFilterHandler Build(string? filters)
    {
        var names = string.IsNullOrWhiteSpace(filters)
            ? []
            : filters.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return Build(names);
    }

    public ILogFilterHandler Build(IEnumerable<string> names)
    {
        ILogFilterHandler? head = null;
        ILogFilterHandler? current = null;

        foreach (var name in names)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            if (!_factories.TryGetValue(name.Trim(), out var factory))
            {
                throw new InvalidOperationException($"Неизвестный фильтр: {name}");
            }

            var handler = factory();
            if (head is null)
            {
                head = handler;
                current = handler;
            }
            else
            {
                current!.SetNext(handler);
                current = handler;
            }
        }

        return head ?? new PassThroughFilterHandler();
    }
}
