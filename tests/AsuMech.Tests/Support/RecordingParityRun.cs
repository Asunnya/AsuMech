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

    // Each recording read once, one pull at a time, its rows dropped as soon as every scenario has
    // taken what it needs: a lockout's rows run to gigabytes.
    private static IEnumerable<(string File, int Pull, List<Dictionary<string, string>> Rows)> Pulls(uint territory)
    {
        foreach (var (file, _) in Files().Where(f => f.Territory == territory))
        {
            var rows = RecordingRows.Load(file, Kept);
            var split = Recording.Pulls(rows, splitOnWipes: true);
            // The party's jobs are written once, at zone-in.
            var members = rows.Where(r => r.GetValueOrDefault("kind") == "member").ToList();
            for (var i = 0; i < split.Count; i++) yield return (Path.GetFileName(file), i + 1, i == 0 ? split[i] : [.. members, .. split[i]]);
        }
    }

    public static IEnumerable<Type> ScenariosWithRecordings()
    {
        var territories = Files().Select(f => f.Territory).ToHashSet();
        return ScenarioCatalog.Create().Scenarios
            .Where(s => s.AiStrats.Count > 0 && territories.Contains(s.Phase.Zone.TerritoryId))
            .Select(s => s.GetType()).Distinct().OrderBy(t => t.Name);
    }

    public sealed record Result(List<ParityFinding> Findings, List<string> Pulls, string? SimFailure, string Summary = "");

    private static readonly ConcurrentDictionary<(uint, int), Lazy<Dictionary<Type, Result>>> ByTerritory = new();

    public static Result Run(Type scenarioType, int seeds = 3)
    {
        var territory = ScenarioCatalog.Create().Scenarios.First(s => s.GetType() == scenarioType).Phase.Zone.TerritoryId;
        return ByTerritory.GetOrAdd((territory, seeds), key => new Lazy<Dictionary<Type, Result>>(() => RunTerritory(key.Item1, key.Item2))).Value[scenarioType];
    }

    // Every scenario of the territory in one pass over its recordings; what is kept of a pull is
    // its PullMechanics, a few kilobytes.
    private static Dictionary<Type, Result> RunTerritory(uint territory, int seeds)
    {
        seeds = Math.Max(1, seeds);
        var runs = ScenarioCatalog.Create().Scenarios.Where(s => s.AiStrats.Count > 0 && s.Phase.Zone.TerritoryId == territory).Select(s => s.GetType()).Distinct()
            .Select(type => new ScenarioRun(type, Enumerable.Range(1, seeds).Select(seed => (Rows: CastTimelines.SimRows(type, 0, seed, out var failure), Failure: failure)).ToList()))
            .ToList();
        foreach (var (file, pull, rows) in Pulls(territory))
            foreach (var run in runs.Where(r => r.SimCasts.Count > 0))
            {
                var diff = ReplayDiff.Compare(run.First, rows);
                if (diff.AlignedOn is null || diff.Matched.Count < run.SimCasts.Count * MinMatchedShare) continue;
                var from = diff.AlignedOn.T - diff.Offset - ReplayDiff.DefaultWindow;
                run.Real.Add(PullMechanics.Read(rows, diff.Offset, from, run.SimEnd));
                run.Used.Add($"{file} pull {pull}");
            }
        return runs.ToDictionary(r => r.Type, r =>
        {
            if (r.SimCasts.Count == 0) return new Result([], [], r.Sims[0].Failure);
            var sim = r.Sims.Select(s => PullMechanics.Read(s.Rows)).ToList();
            var findings = r.Real.Count == 0 ? [] : RecordingParity.Compare(sim, r.Real, ActionTraits.Of(r.Type));
            return new Result(findings, r.Used, r.Sims.Select(s => s.Failure).FirstOrDefault(f => f != null), RecordingParity.Summary(sim, r.Real));
        });
    }

    private sealed class ScenarioRun(Type type, List<(List<Dictionary<string, string>> Rows, string? Failure)> sims)
    {
        public Type Type { get; } = type;
        public List<(List<Dictionary<string, string>> Rows, string? Failure)> Sims { get; } = sims;
        public List<Dictionary<string, string>> First => Sims[0].Rows;
        public List<CastRow> SimCasts { get; } = sims[0].Rows.Select(CastRow.From).OfType<CastRow>().ToList();
        public float SimEnd => SimCasts.Max(c => c.T + c.CastTime) + ReplayDiff.DefaultWindow;
        public List<PullMechanics> Real { get; } = [];
        public List<string> Used { get; } = [];
    }
}
