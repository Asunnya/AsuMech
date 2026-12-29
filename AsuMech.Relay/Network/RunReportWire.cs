using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AsuMech.Network;

// A report (a problem in a run, a scenario or strat request, or a plain log): a JSON object whose
// "kind", "text", "reportingForSoftware" and "log" the relay checks; the rest is kept as sent.
public static class RunReportWire
{
    public const string Bug = "bug";
    public const string ScenarioRequest = "scenario-request";
    public const string StratRequest = "strat-request";
    // Any program's log: "reportingForSoftware" and "log" are required, "text" is not.
    public const string Log = "log";

    public const string SoftwareField = "reportingForSoftware";
    public const string LogField = "log";
    public const string AsuMech = "AsuMech";
    public const int MaxSoftwareChars = 40;
    public const int MaxBodyBytes = 256 * 1024;
    public const int MaxTextChars = 4000;

    public static bool IsValid(JsonObject report)
    {
        var text = Text(report, "text");
        var log = Text(report, LogField);
        var software = Text(report, SoftwareField);
        if (text is { Length: > MaxTextChars } || report[LogField] is not null && log is null) return false;
        if (report[SoftwareField] is not null && !IsSoftwareName(software)) return false;
        return Text(report, "kind") switch
        {
            Bug or ScenarioRequest or StratRequest => text is not null,
            Log => software is not null && !string.IsNullOrWhiteSpace(log) && (report["text"] is null || text is not null),
            _ => false,
        };
    }

    // Plugins from before the field only ever reported for themselves.
    public static string SoftwareOf(JsonObject report) => Text(report, SoftwareField) ?? AsuMech;

    private static bool IsSoftwareName(string? name)
        => name is { Length: > 0 and <= MaxSoftwareChars } && name.All(c => char.IsAsciiLetterOrDigit(c) || c is ' ' or '.' or '_' or '-');

    private static string? Text(JsonObject report, string field)
        => report[field] is { } value && value.GetValueKind() == JsonValueKind.String ? (string)value! : null;
}
