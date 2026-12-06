namespace LogHub.Graphs;

public sealed class ServiceGraph
{
    private readonly List<Node> _roots = [];

    public IReadOnlyList<Node> Roots => _roots;

    public void AddRoot(Node root)
    {
        ArgumentNullException.ThrowIfNull(root);
        _roots.Add(root);
    }

    public IEnumerable<Node> DepthFirst(Node root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return DepthFirstIterator(root, new HashSet<Node>());
    }

    public IEnumerable<Node> BreadthFirst(Node root)
    {
        ArgumentNullException.ThrowIfNull(root);

        var visited = new HashSet<Node> { root };
        var queue = new Queue<Node>();
        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            yield return node;

            foreach (var dependency in node.Dependencies)
            {
                if (visited.Add(dependency))
                {
                    queue.Enqueue(dependency);
                }
            }
        }
    }

    public IEnumerable<Node> DepthFirstManual(Node root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return new DepthFirstManualEnumerable(root);
    }

    public IEnumerable<Node> BreadthFirstManual(Node root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return new BreadthFirstManualEnumerable(root);
    }

    public bool TryFindCycle(out IReadOnlyList<Node> path)
    {
        var color = new Dictionary<Node, int>();
        var parent = new Dictionary<Node, Node>();

        foreach (var root in _roots)
        {
            if (color.TryGetValue(root, out var rootColor) && rootColor == 2)
            {
                continue;
            }

            if (Visit(root, color, parent, out path))
            {
                return true;
            }
        }

        path = Array.Empty<Node>();
        return false;
    }

    public static ServiceGraph BuildLogHubGraph()
    {
        var program = new Node("Program");
        var compositionRoot = new Node("CompositionRoot");
        var configLoader = new Node("ConfigLoader");
        var configService = new Node("ConfigService");
        var configServiceContract = new Node("IConfigService");
        var config = new Node("LogHubConfig");
        var processor = new Node("LogProcessor");

        var entrySource = new Node("IEntrySource");
        var directEntrySource = new Node("DirectEntrySource");
        var pipelineMediator = new Node("PipelineMediator");
        var importerColleague = new Node("IImporterColleague");
        var importer = new Node("ILogImporter");
        var multiEncodingImporter = new Node("MultiEncodingFileImporter");
        var jsonImporter = new Node("JsonLogImporter");
        var lineParser = new Node("LogLineParser");
        var encodingDetector = new Node("EncodingDetector");

        var filterChain = new Node("ILogFilterHandler");
        var filterChainBuilder = new Node("FilterChainBuilder");
        var levelFilter = new Node("LevelFilterHandler");
        var ageFilter = new Node("AgeFilterHandler");
        var dedupFilter = new Node("DeduplicationFilterHandler");

        var logEntry = new Node("LogEntry");
        var simpleEntry = new Node("SimpleLogEntry");
        var exceptionEntry = new Node("ExceptionLogEntry");
        var metricEntry = new Node("MetricLogEntry");
        var visitor = new Node("ILogVisitor");
        var formatter = new Node("TextFormatVisitor");
        var statistics = new Node("StatisticsVisitor");

        var events = new Node("LogPipelineEvents");
        var pushObserver = new Node("ILogPipelineObserver");
        var pullObserver = new Node("ILogPullObserver");
        var processedCounter = new Node("ProcessedCounterObserver");
        var criticalAlert = new Node("CriticalAlertObserver");
        var consoleObserver = new Node("ConsoleLogObserver");
        var pullCounter = new Node("PullCounterObserver");

        var sink = new Node("ILogSink");
        var consoleSink = new Node("ConsoleLogSink");
        var fileSink = new Node("FileLogSink");

        program.AddDependency(compositionRoot);
        program.AddDependency(processor);

        compositionRoot.AddDependency(configLoader);
        compositionRoot.AddDependency(configService);
        compositionRoot.AddDependency(config);
        compositionRoot.AddDependency(processor);
        compositionRoot.AddDependency(entrySource);
        compositionRoot.AddDependency(directEntrySource);
        compositionRoot.AddDependency(pipelineMediator);
        compositionRoot.AddDependency(importerColleague);
        compositionRoot.AddDependency(importer);
        compositionRoot.AddDependency(multiEncodingImporter);
        compositionRoot.AddDependency(jsonImporter);
        compositionRoot.AddDependency(lineParser);
        compositionRoot.AddDependency(filterChain);
        compositionRoot.AddDependency(filterChainBuilder);
        compositionRoot.AddDependency(formatter);
        compositionRoot.AddDependency(statistics);
        compositionRoot.AddDependency(events);
        compositionRoot.AddDependency(processedCounter);
        compositionRoot.AddDependency(criticalAlert);
        compositionRoot.AddDependency(consoleObserver);
        compositionRoot.AddDependency(pullCounter);
        compositionRoot.AddDependency(sink);
        compositionRoot.AddDependency(consoleSink);
        compositionRoot.AddDependency(fileSink);

        configService.AddDependency(configServiceContract);
        config.AddDependency(configServiceContract);

        processor.AddDependency(entrySource);
        processor.AddDependency(filterChain);
        processor.AddDependency(formatter);
        processor.AddDependency(statistics);
        processor.AddDependency(sink);
        processor.AddDependency(events);

        entrySource.AddDependency(directEntrySource);
        entrySource.AddDependency(pipelineMediator);
        directEntrySource.AddDependency(importer);
        pipelineMediator.AddDependency(importerColleague);
        pipelineMediator.AddDependency(config);
        importerColleague.AddDependency(importer);

        importer.AddDependency(multiEncodingImporter);
        importer.AddDependency(jsonImporter);
        multiEncodingImporter.AddDependency(lineParser);
        multiEncodingImporter.AddDependency(encodingDetector);

        filterChain.AddDependency(filterChainBuilder);
        filterChain.AddDependency(levelFilter);
        filterChain.AddDependency(ageFilter);
        filterChain.AddDependency(dedupFilter);
        filterChainBuilder.AddDependency(config);

        simpleEntry.AddDependency(logEntry);
        simpleEntry.AddDependency(visitor);
        exceptionEntry.AddDependency(logEntry);
        exceptionEntry.AddDependency(visitor);
        metricEntry.AddDependency(logEntry);
        metricEntry.AddDependency(visitor);
        logEntry.AddDependency(visitor);

        formatter.AddDependency(visitor);
        statistics.AddDependency(visitor);

        events.AddDependency(pushObserver);
        events.AddDependency(pullObserver);
        pushObserver.AddDependency(processedCounter);
        pushObserver.AddDependency(criticalAlert);
        pushObserver.AddDependency(consoleObserver);
        pullObserver.AddDependency(pullCounter);

        consoleSink.AddDependency(config);
        fileSink.AddDependency(config);

        var graph = new ServiceGraph();
        graph.AddRoot(program);
        return graph;
    }

    private static IEnumerable<Node> DepthFirstIterator(Node node, HashSet<Node> visited)
    {
        if (!visited.Add(node))
        {
            yield break;
        }

        yield return node;

        foreach (var dependency in node.Dependencies)
        {
            foreach (var descendant in DepthFirstIterator(dependency, visited))
            {
                yield return descendant;
            }
        }
    }

    private static bool Visit(
        Node node,
        Dictionary<Node, int> color,
        Dictionary<Node, Node> parent,
        out IReadOnlyList<Node> path)
    {
        color[node] = 1;

        foreach (var dependency in node.Dependencies)
        {
            if (!color.TryGetValue(dependency, out var dependencyColor) || dependencyColor == 0)
            {
                parent[dependency] = node;
                if (Visit(dependency, color, parent, out path))
                {
                    return true;
                }
            }
            else if (dependencyColor == 1)
            {
                path = BuildCyclePath(node, dependency, parent);
                return true;
            }
        }

        color[node] = 2;
        path = Array.Empty<Node>();
        return false;
    }

    private static IReadOnlyList<Node> BuildCyclePath(
        Node current,
        Node cycleStart,
        Dictionary<Node, Node> parent)
    {
        var reverse = new List<Node>();
        var node = current;

        while (node != cycleStart)
        {
            reverse.Add(node);
            if (!parent.TryGetValue(node, out var next) || next is null)
            {
                return Array.Empty<Node>();
            }

            node = next;
        }

        reverse.Add(cycleStart);
        reverse.Reverse();
        reverse.Add(cycleStart);
        return reverse;
    }
}
