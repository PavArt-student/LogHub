using LogHub.Composition;
using LogHub.Config;
using LogHub.Filters;
using LogHub.Import;
using LogHub.Mediation;
using LogHub.Observing;
using LogHub.Parsing;
using LogHub.Sinks;
using LogHub.Visitors;
using Microsoft.Extensions.DependencyInjection;

namespace LogHubTests.Composition;

public class CompositionRootTests
{
    [Test]
    public void Build_ConsoleProfile_RegistersConsoleSink()
    {
        using var provider = Build();

        Assert.That(provider.GetRequiredService<ILogSink>(), Is.InstanceOf<ConsoleLogSink>());
    }

    [Test]
    public void Build_FileProfile_RegistersFileSink()
    {
        using var provider = Build(profile: "file");

        Assert.That(provider.GetRequiredService<ILogSink>(), Is.InstanceOf<FileLogSink>());
    }

    [Test]
    public void Build_UnknownProfile_ThrowsInvalidOperationException()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => Build(profile: "telegram"));

        Assert.That(exception!.Message, Does.Contain("Неизвестный профиль"));
    }

    [Test]
    public void Build_RegistersConfigServiceByInterface()
    {
        var configService = new ConfigService();
        using var provider = Build(configService: configService);

        Assert.That(provider.GetRequiredService<IConfigService>(), Is.SameAs(configService));
    }

    [Test]
    public void Build_SourceMissing_RegistersMultiEncodingFileImporter()
    {
        using var provider = Build();

        Assert.That(
            provider.GetRequiredService<ILogImporter>(),
            Is.InstanceOf<MultiEncodingFileImporter>());
    }

    [Test]
    public void Build_JsonSource_RegistersJsonLogImporter()
    {
        using var provider = Build(source: "json");

        Assert.That(
            provider.GetRequiredService<ILogImporter>(),
            Is.InstanceOf<JsonLogImporter>());
    }

    [Test]
    public void Build_UnknownSource_ThrowsInvalidOperationException()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => Build(source: "xml"));

        Assert.That(exception!.Message, Does.Contain("Неизвестный источник"));
    }

    [Test]
    public void Build_WithoutMediator_RegistersDirectEntrySource()
    {
        using var provider = Build();

        Assert.That(provider.GetRequiredService<IEntrySource>(), Is.InstanceOf<DirectEntrySource>());
    }

    [Test]
    public void Build_WithMediator_RegistersPipelineMediator()
    {
        using var provider = Build(mediator: true);

        Assert.That(provider.GetRequiredService<IEntrySource>(), Is.InstanceOf<PipelineMediator>());
    }

    [Test]
    public void Build_RegistersPipelineComponentsAndObservers()
    {
        using var provider = Build();

        var events = provider.GetRequiredService<LogPipelineEvents>();

        Assert.Multiple(() =>
        {
            Assert.That(provider.GetRequiredService<TextFormatVisitor>(), Is.Not.Null);
            Assert.That(provider.GetRequiredService<StatisticsVisitor>(), Is.Not.Null);
            Assert.That(provider.GetRequiredService<ILogFilterHandler>(), Is.Not.Null);
            Assert.That(events.PushObserverCount, Is.EqualTo(3));
            Assert.That(events.PullObserverCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void Build_FiltersFromConfiguration_AreApplied()
    {
        using var provider = Build(filters: "dedup");
        var chain = provider.GetRequiredService<ILogFilterHandler>();
        var entry = new SimpleLogEntry(
            new DateTime(2026, 9, 15, 10, 0, 0),
            LogLevel.Info,
            "запись");

        Assert.Multiple(() =>
        {
            Assert.That(chain.Handle(entry), Is.True);
            Assert.That(chain.Handle(entry), Is.False);
        });
    }

    [Test]
    public void Build_UnknownFilter_ThrowsInvalidOperationException()
    {
        using var provider = Build(filters: "level,unknown");

        Assert.Throws<InvalidOperationException>(
            () => provider.GetRequiredService<ILogFilterHandler>());
    }

    private static ServiceProvider Build(
        string profile = "console",
        string source = "text",
        IConfigService? configService = null,
        string filters = "level",
        bool mediator = false)
    {
        configService ??= new ConfigService();
        var config = new LogHubConfig(
            "data/sample-utf8.log",
            LogLevel.Info,
            profile,
            "data/out.log",
            source,
            filters,
            MediatorEnabled: mediator);
        return CompositionRoot.Build(config, configService);
    }
}
