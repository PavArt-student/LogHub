using LogHub.Config;
using LogHub.Parsing;

namespace LogHubTests.Config;

public class LogHubConfigTests
{
    [Test]
    public void From_AllValuesProvided_ReadsThem()
    {
        var config = CreateConfig(
            ("input", "data/custom.log"),
            ("minLevel", "WARN"),
            ("profile", "file"),
            ("output", "data/custom-out.log"),
            ("source", "json"));

        var result = LogHubConfig.From(config);

        Assert.Multiple(() =>
        {
            Assert.That(result.InputPath, Is.EqualTo("data/custom.log"));
            Assert.That(result.MinLevel, Is.EqualTo(LogLevel.Warning));
            Assert.That(result.Profile, Is.EqualTo("file"));
            Assert.That(result.OutputPath, Is.EqualTo("data/custom-out.log"));
            Assert.That(result.Source, Is.EqualTo("json"));
        });
    }

    [Test]
    public void From_ProfileMissing_DefaultsToConsole()
    {
        var config = CreateConfig(("input", "data/sample-utf8.log"));

        Assert.That(LogHubConfig.From(config).Profile, Is.EqualTo("console"));
    }

    [Test]
    public void From_MinLevelMissing_DefaultsToInfo()
    {
        var config = CreateConfig(("input", "data/sample-utf8.log"));

        Assert.That(LogHubConfig.From(config).MinLevel, Is.EqualTo(LogLevel.Info));
    }

    [Test]
    public void From_SourceMissing_DefaultsToText()
    {
        var config = CreateConfig(("input", "data/sample-utf8.log"));

        Assert.That(LogHubConfig.From(config).Source, Is.EqualTo("text"));
    }

    [Test]
    public void From_InputAndOutputMissing_UseSampleDefaults()
    {
        var config = CreateConfig();

        var result = LogHubConfig.From(config);

        Assert.Multiple(() =>
        {
            Assert.That(result.InputPath, Is.EqualTo("data/sample-utf8.log"));
            Assert.That(result.OutputPath, Is.EqualTo("data/out.log"));
        });
    }

    [Test]
    public void From_PipelineKeys_ReadThem()
    {
        var config = CreateConfig(
            ("filters", "level,age,dedup"),
            ("maxAgeHours", "2160"),
            ("mediator", "on"),
            ("overloadThreshold", "5"));

        var result = LogHubConfig.From(config);

        Assert.Multiple(() =>
        {
            Assert.That(result.Filters, Is.EqualTo("level,age,dedup"));
            Assert.That(result.MaxAgeHours, Is.EqualTo(2160));
            Assert.That(result.MediatorEnabled, Is.True);
            Assert.That(result.OverloadThreshold, Is.EqualTo(5));
        });
    }

    [Test]
    public void From_PipelineKeysMissing_UseDefaults()
    {
        var config = CreateConfig(("input", "data/sample-utf8.log"));

        var result = LogHubConfig.From(config);

        Assert.Multiple(() =>
        {
            Assert.That(result.Filters, Is.EqualTo("level"));
            Assert.That(result.MaxAgeHours, Is.EqualTo(720));
            Assert.That(result.MediatorEnabled, Is.False);
            Assert.That(result.OverloadThreshold, Is.EqualTo(1000));
        });
    }

    [Test]
    public void From_InvalidNumbers_FallBackToDefaults()
    {
        var config = CreateConfig(
            ("maxAgeHours", "много"),
            ("overloadThreshold", "много"));

        var result = LogHubConfig.From(config);

        Assert.Multiple(() =>
        {
            Assert.That(result.MaxAgeHours, Is.EqualTo(720));
            Assert.That(result.OverloadThreshold, Is.EqualTo(1000));
        });
    }

    private static ConfigService CreateConfig(params (string Key, string Value)[] values)
    {
        var config = new ConfigService();
        foreach (var (key, value) in values)
        {
            config.SetValue(key, value);
        }

        return config;
    }
}
