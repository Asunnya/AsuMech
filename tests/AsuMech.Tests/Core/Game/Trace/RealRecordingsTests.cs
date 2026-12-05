using System.Collections.Concurrent;
using System.IO.Compression;
using System.Text;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// Every recorded lockout under $ANOMECH_REPLAYS (or the repo's datalogs/replays) against every
// scenario of its territory, pull by pull: no scenario cast the pull lived to see may be missing,
// and none may drift past the slack. A pull had one roll, so its run is the seed that matches it
// best. Runs on the machine that has the recordings, not in CI.
public class RealRecordingsTests
{
    // Neighbouring seeds of a seeded Random roll alike for their first draws; hashed ones reach every variant.
    private static readonly int[] Seeds = Enumerable.Range(1, 16).Select(i => new Rng(i).Fork("recording").Seed).ToArray();

    // What ReplayDiff and the pull split read; poses and moves are most of a recording's size.
    private static readonly HashSet<string> KeptKinds = ["recording", "duty", "combat", "cast", "eobj_spawn", "map_effect"];
    private static readonly string[] KeptColumns = ["t", "kind", "id", "name", "actor", "actor_name", "target", "target_name", "x", "z", "rot", "detail"];

    private static readonly ConcurrentDictionary<(Type, int), List<Dictionary<string, string>>> SimRuns = new();

    private static List<Dictionary<string, string>> Sim(Type scenarioType, int seed)
        => SimRuns.GetOrAdd((scenarioType, seed), key => Keep(CastTimelines.SimRows(key.Item1, 0, key.Item2, out _)));

    private static List<Dictionary<string, string>> Keep(IEnumerable<Dictionary<string, string>> rows)
        => rows.Where(r => KeptKinds.Contains(r.GetValueOrDefault("kind", "")))
            .Select(r => KeptColumns.Where(r.ContainsKey).ToDictionary(c => c, c => r[c])).ToList();

    private static StreamReader Open(string file)
    {
        Stream stream = File.OpenRead(file);
        if (file.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)) stream = new GZipStream(stream, CompressionMode.Decompress);
        return new StreamReader(stream, Encoding.UTF8);
    }

    // Parsing a whole lockout first takes gigabytes, so records of other kinds are dropped as text.
    private static List<Dictionary<string, string>> Load(string file)
    {
        using var reader = Open(file);
        var kept = new StringBuilder();
        var keep = true;
        var inQuote = false;
        while (reader.ReadLine() is { } line)
        {
            if (!inQuote)
            {
                var kindStart = line.IndexOf(',') + 1;
                var kindEnd = kindStart > 0 ? line.IndexOf(',', kindStart) : -1;
                keep = kept.Length == 0 || kindEnd > kindStart && KeptKinds.Contains(line[kindStart..kindEnd]);
            }
            if (keep) kept.Append(line).Append('\n');
            if (line.Count(c => c == '"') % 2 == 1) inQuote = !inQuote;
        }
        return Keep(SimTimeline.Read(kept.ToString()));
    }

    // The recording row comes first, so the territory costs two lines.
    private static uint? Territory(string file)
    {
        using var reader = Open(file);
        return reader.ReadLine() is { } header && reader.ReadLine() is { } first ? Recording.Territory(SimTimeline.Read($"{header}\n{first}\n")) : null;
    }

    public static IEnumerable<TestCaseData> Cases()
    {
        if (RecordingParityRun.ReplaysDir() is not { } dir) yield break;
        var catalog = ScenarioCatalog.Create();
        foreach (var file in Directory.EnumerateFiles(dir).Where(f => f.EndsWith(".csv") || f.EndsWith(".csv.gz")).OrderBy(f => f))
        {
            if (Territory(file) is not { } territory) continue;
            foreach (var type in catalog.Scenarios.Where(s => s.Phase.Zone.TerritoryId == territory && s.AiStrats.Count > 0).Select(s => s.GetType()).Distinct())
                yield return new TestCaseData(file, type).SetName($"{Path.GetFileName(file)} vs {type.Name}");
        }
    }

    [Test]
    public void NoRecordingsHereIsASkip()
    {
        if (RecordingParityRun.ReplaysDir() is null) Assert.Ignore("no datalogs/replays and no ANOMECH_REPLAYS");
        Assert.Pass();
    }

    [TestCaseSource(nameof(Cases))]
    public void RecordedPullsMatchTheScenario(string file, Type scenarioType)
    {
        var first = Sim(scenarioType, 1).Select(CastRow.From).OfType<CastRow>().MinBy(c => c.T);
        Assume.That(first, Is.Not.Null, "the scenario casts nothing");
        var span = Sim(scenarioType, 1).Select(CastRow.From).OfType<CastRow>().Max(c => c.T) - first!.T;
        var pulls = Recording.Pulls(Load(file), splitOnWipes: true);
        var played = 0;
        var problems = new List<string>();
        for (var pull = 0; pull < pulls.Count; pull++)
        {
            var real = pulls[pull];
            if (!real.Select(CastRow.From).OfType<CastRow>().Any(c => c.IsEnemy && c.ActionId == first!.ActionId)) continue;
            // A wiped pull's rows run on after the bosses stop; their last action is as far as it lived.
            var realEnd = real.Select(CastRow.From).OfType<CastRow>().Where(c => c.IsEnemy).Max(c => c.T);
            // A stretch the fight plays twice (Paradise Regained I and II) opens the same way: try each opening.
            var openings = Openings(real, first!.ActionId, span);
            var best = openings.SelectMany(t0 => Seeds.Select(seed => Judge(seed, ReplayDiff.Compare(Sim(scenarioType, seed), real, t0, PairWindow), realEnd)))
                .OrderBy(j => j.Missing.Count).ThenBy(j => j.Drifted.Count).ThenByDescending(j => j.Diff.Matched.Count).ThenBy(j => Array.IndexOf(Seeds, j.Seed)).First();
            var reached = best.Diff.Matched.Count + best.Missing.Count;
            if (best.Diff.AlignedOn is null || best.Diff.Matched.Count < reached * RecordingParityRun.MinMatchedShare) continue;

            played++;
            TestContext.Out.WriteLine($"pull {pull + 1}, seed {best.Seed}, median offset {best.Shift:+0.00;-0.00}");
            TestContext.Out.WriteLine(best.Diff.Report());
            problems.AddRange(best.Missing.Select(c => $"pull {pull + 1}: {c.T:0.00} {c.Name} ({c.ActionId}) the recording never had"));
            problems.AddRange(best.Drifted.Select(d => $"pull {pull + 1}: {d}"));
        }
        if (played == 0) Assert.Ignore("no pull of this recording plays the scenario's stretch");
        Assert.That(problems, Is.Empty, () => string.Join("\n", problems));
    }

    private sealed record Verdict(int Seed, ReplayDiff Diff, List<CastRow> Missing, List<string> Drifted, float Shift);

    // The same cast lands up to ~0.25 s either side of its median from pull to pull; a sim error drifts further.
    private const float Slack = 0.4f;

    // Narrower than the default: rolled variants a few seconds apart (Fall of Faith's tethers) pair with the wrong one.
    private const float PairWindow = 2f;

    // One copy per player an action targets: a pull with someone dead or out of reach makes fewer.
    private const float SameVolley = 0.1f;

    // A cast the sim makes after the recorded pull ended (a wipe) is one the pull never lived to see.
    // A rolled variant (a lie, the other side) is another action of the same name, cast at the same time.
    // Drift is measured from the pull's median offset: one late anchor cast would shift every other.
    private static Verdict Judge(int seed, ReplayDiff diff, float realEnd)
    {
        var dts = diff.Matched.Select(m => m.Dt).Order().ToList();
        var shift = dts.Count == 0 ? 0f : dts[dts.Count / 2];
        var drifted = diff.Matched.Where(m => Math.Abs(m.Dt - shift) > Slack).Select(m => $"{m.Sim.Name} {m.Dt - shift:+0.00;-0.00}").ToList();
        var unpaired = diff.RealOnly.ToList();
        var missing = new List<CastRow>();
        foreach (var sim in diff.SimOnly.Where(c => c.IsEnemy && c.T + diff.Offset <= realEnd))
        {
            if (diff.Matched.Any(m => m.Sim.ActionId == sim.ActionId && Math.Abs(m.Sim.T - sim.T) <= SameVolley)) continue;
            if (CutShort(diff, sim)) continue;
            var variant = unpaired.Where(r => SameName(r.ActionId, sim.ActionId) && Math.Abs(r.T - sim.T - diff.Offset) <= PairWindow)
                .MinBy(r => Math.Abs(r.T - sim.T - diff.Offset));
            if (variant is null) { missing.Add(sim); continue; }
            unpaired.Remove(variant);
            var dt = variant.T - sim.T - diff.Offset - shift;
            if (Math.Abs(dt) > Slack) drifted.Add($"{sim.Name} {dt:+0.00;-0.00}");
        }
        return new(seed, diff, missing, drifted, shift);
    }

    // Casts of the opening action at least a whole stretch apart; repeats inside one stretch aren't openings.
    private static List<float> Openings(List<Dictionary<string, string>> real, uint actionId, float span)
    {
        var openings = new List<float>();
        foreach (var t in real.Select(CastRow.From).OfType<CastRow>().Where(c => c.IsEnemy && c.ActionId == actionId).Select(c => c.T).Order())
            if (openings.Count == 0 || t - openings[^1] > span) openings.Add(t);
        return openings;
    }

    private static readonly DataminingGameData Data = new(new FakeRsvFunctions());

    // Recordings come from clients in any language; the sheet's name is the same for both.
    private static bool SameName(uint a, uint b)
        => Data.Action(a)?.Name is { Length: > 0 } name && name == Data.Action(b)?.Name;

    // A repeating action the sim keeps casting after the pull's last one: a kill ended it early, and the sim has no HP.
    private static bool CutShort(ReplayDiff diff, CastRow sim)
    {
        var real = diff.Matched.Where(m => m.Sim.ActionId == sim.ActionId).ToList();
        return real.Select(m => m.Sim.T).Distinct().Count() >= 2 && real.All(m => m.Sim.T < sim.T);
    }
}
