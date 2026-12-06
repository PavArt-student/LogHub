using System.Globalization;
using LogHub.Parsing;

namespace LogHub.Config;

public sealed record LogHubConfig(
    string InputPath,
    LogLevel MinLevel,
    string Profile,
    string OutputPath,
    string Source,
    string Filters = "level",
    double MaxAgeHours = 720,
    bool MediatorEnabled = false,
    int OverloadThreshold = 1000)
{
    public static LogHubConfig From(IConfigService config) =>
        new(
            config.GetValue("input") ?? "data/sample-utf8.log",
            LogLevelNames.Parse(config.GetValue("minLevel") ?? "INFO"),
            config.GetValue("profile") ?? "console",
            config.GetValue("output") ?? "data/out.log",
            config.GetValue("source") ?? "text",
            config.GetValue("filters") ?? "level",
            ParseDouble(config.GetValue("maxAgeHours"), 720),
            string.Equals(config.GetValue("mediator"), "on", StringComparison.OrdinalIgnoreCase),
            ParseInt(config.GetValue("overloadThreshold"), 1000));

    private static double ParseDouble(string? value, double fallback) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : fallback;

    private static int ParseInt(string? value, int fallback) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : fallback;
}
