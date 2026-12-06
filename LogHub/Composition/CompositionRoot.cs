using LogHub.Config;
using LogHub.Filters;
using LogHub.Import;
using LogHub.Mediation;
using LogHub.Observing;
using LogHub.Parsing;
using LogHub.Processing;
using LogHub.Sinks;
using LogHub.Visitors;
using Microsoft.Extensions.DependencyInjection;

namespace LogHub.Composition;

public static class CompositionRoot
{
    public static ServiceProvider Build(string configPath)
    {
        var configService = new ConfigService();
        ConfigLoader.LoadInto(configPath, configService);
        return Build(LogHubConfig.From(configService), configService);
    }

    public static ServiceProvider Build(LogHubConfig config, IConfigService configService)
    {
        var source = config.Source.ToLowerInvariant();

        if (source is not ("text" or "json"))
        {
            throw new InvalidOperationException(
                $"Неизвестный источник '{config.Source}'. Ожидается 'text' или 'json'.");
        }

        var services = new ServiceCollection();
        services.AddSingleton<IConfigService>(configService);
        services.AddSingleton(config);
        services.AddSingleton<LogLineParser>();
        services.AddSingleton<ILogImporter>(provider =>
            CreateImporter(source, config.InputPath, provider.GetRequiredService<LogLineParser>()));
        services.AddSingleton<TextFormatVisitor>();
        services.AddSingleton<StatisticsVisitor>();
        services.AddSingleton(_ => new LogPipelineEvents());
        services.AddSingleton(_ => new ProcessedCounterObserver());
        services.AddSingleton(_ => new CriticalAlertObserver());
        services.AddSingleton(_ => new ConsoleLogObserver());
        services.AddSingleton(provider => new PullCounterObserver(provider.GetRequiredService<LogPipelineEvents>()));
        services.AddSingleton<ILogFilterHandler>(_ =>
            new FilterChainBuilder(config.MinLevel, config.MaxAgeHours).Build(config.Filters));
        services.AddSingleton<IEntrySource>(provider => CreateEntrySource(provider, config));

        switch (config.Profile.ToLowerInvariant())
        {
            case "console":
                services.AddSingleton<ILogSink, ConsoleLogSink>();
                break;
            case "file":
                services.AddSingleton<ILogSink, FileLogSink>();
                break;
            default:
                throw new InvalidOperationException(
                    $"Неизвестный профиль '{config.Profile}'. Ожидается 'console' или 'file'.");
        }

        services.AddSingleton<LogProcessor>();

        var provider = services.BuildServiceProvider();
        AttachObservers(provider);
        return provider;
    }

    private static IEntrySource CreateEntrySource(IServiceProvider provider, LogHubConfig config)
    {
        var importer = provider.GetRequiredService<ILogImporter>();

        if (!config.MediatorEnabled)
        {
            return new DirectEntrySource(importer);
        }

        var colleague = new ImporterColleague(importer);
        return new PipelineMediator(
            colleague,
            config.OverloadThreshold,
            message => Console.WriteLine($"[mediator] {message}"));
    }

    private static void AttachObservers(IServiceProvider provider)
    {
        var events = provider.GetRequiredService<LogPipelineEvents>();
        events.Subscribe(provider.GetRequiredService<ProcessedCounterObserver>());
        events.Subscribe(provider.GetRequiredService<CriticalAlertObserver>());
        events.Subscribe(provider.GetRequiredService<ConsoleLogObserver>());
        events.Subscribe(provider.GetRequiredService<PullCounterObserver>());
    }

    private static ILogImporter CreateImporter(string source, string inputPath, LogLineParser parser) =>
        source switch
        {
            "text" => new MultiEncodingFileImporter(inputPath, parser),
            "json" => new JsonLogImporter(inputPath),
            _ => throw new InvalidOperationException(
                $"Неизвестный источник '{source}'. Ожидается 'text' или 'json'.")
        };
}
