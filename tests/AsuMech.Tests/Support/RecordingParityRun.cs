using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// RecordingParity over every recorded pull of a scenario's stretch of the fight (datalogs/replays or
// $ANOMECH_REPLAYS) against a few headless runs of its first strat.
internal static class RecordingParityRun
{
    // What PullMechanics reads; the rest of a recording (poses, moves, VFX) is most of its size.
    private static readonly HashSet<string> Kept = ["recording", "duty", "combat", "cast", "ability", "status_gain", "hp", "member", "death", "raise", "ac_self"];
    // A pull counts as this scenario's when its casts line up with this share of the run's.
    public const float MinMatchedShare = 0.6f;

    private static readonly ConcurrentDictionary<uint, List<(string File, int Pull, List<Dictionary<string, string>> Rows)>> ByTerritory = new();
    private static List<(string File, uint Territory)>? files;

    public static string? ReplaysDir()
    {
        var env = Environment.GetEnvironmentVariable("ANOMECH_REPLAYS");
        if (!string.IsNullOrEmpty(env)) return Directory.Exists(env) ? env : null;
        var repo = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "datalogs", "replays"));
        return Directory.Exists(repo) ? repo : null;
    }

    // Territory from the file name (<territory>_<date>_...), without reading it.
    private static List<(string File, uint Territory)> Files()
        => files ??= ReplaysDir() is not { } dir ? [] : Directory.EnumerateFiles(dir)
            .Where(f => f.EndsWith(".csv") || f.EndsWith(".csv.gz"))
            .Select(f => (f, uint.TryParse(Path.GetFileName(f).Split('_')[0], out var t) ? t : 0u))
            .Where(x => x.Item2 != 0).OrderBy(x => x.f).ToList();

    public static IReadOnlyList<(string File, int Pull, List<Dictionary<string, string>> Rows)> Pulls(uint territory)
        => ByTerritory.GetOrAdd(territory, t =>
        {
            var pulls = new List<(string, int, List<Dictionary<string, string>>)>();
            foreach (var (file, _) in Files().Where(f => f.Territory == t))
            {
                var rows = Recording.Load(file).Where(r => Kept.Contains(r.GetValueOrDefault("kind", ""))).ToList();
                var split = Recording.Pulls(rows, splitOnWipes: true);
                // The party's jobs are written once, at zone-in.
                var members = rows.Where(r => r.GetValueOrDefault("kind") == "member").ToList();
                for (var i = 0; i < split.Count; i++) pulls.Add((Path.GetFileName(file), i + 1, i == 0 ? split[i] : [.. members, .. split[i]]));
            }
            return pulls;
        });

    public static IEnumerable<Type> ScenariosWithRecordings()
    {
        var territories = Files().Select(f => f.Territory).ToHashSet();
        return ScenarioCatalog.Create().Scenarios
            .Where(s => s.AiStrats.Count > 0 && territories.Contains(s.Phase.Zone.TerritoryId))
            .Select(s => s.GetType()).Distinct().OrderBy(t => t.Name);
    }

    public sealed record Result(List<ParityFinding> Findings, List<string> Pulls, string? SimFailure, string Summary = "");

    public static Result Run(Type scenarioType, int seeds = 3)
    {
        seeds = Math.Max(1, seeds);
        var simRows = Enumerable.Range(1, seeds).Select(seed => (Seed: seed, Rows: CastTimelines.SimRows(scenarioType, 0, seed, out var failure), Failure: failure)).ToList();
        var first = simRows[0].Rows;
        var simCasts = first.Select(CastRow.From).OfType<CastRow>().ToList();
        if (simCasts.Count == 0) return new([], [], simRows[0].Failure);
        var simEnd = simCasts.Max(c => c.T + c.CastTime) + ReplayDiff.DefaultWindow;
        var territory = ScenarioCatalog.Create().Scenarios.First(s => s.GetType() == scenarioType).Phase.Zone.TerritoryId;

        var real = new List<PullMechanics>();
        var used = new List<string>();
        foreach (var (file, pull, rows) in Pulls(territory))
        {
            var diff = ReplayDiff.Compare(first, rows);
            if (diff.AlignedOn is null || diff.Matched.Count < simCasts.Count * MinMatchedShare) continue;
            var from = diff.AlignedOn.T - diff.Offset - ReplayDiff.DefaultWindow;
            real.Add(PullMechanics.Read(rows, diff.Offset, from, simEnd));
            used.Add($"{file} pull {pull}");
        }
        var sim = simRows.Select(r => PullMechanics.Read(r.Rows)).ToList();
        var findings = real.Count == 0 ? [] : RecordingParity.Compare(sim, real, ActionTraits.Of(scenarioType));
        return new(findings, used, simRows.Select(r => r.Failure).FirstOrDefault(f => f != null), RecordingParity.Summary(sim, real));
    }
}
