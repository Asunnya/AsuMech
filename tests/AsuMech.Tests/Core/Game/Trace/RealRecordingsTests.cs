using System.Collections.Concurrent;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// Every recorded lockout under $ANOMECH_REPLAYS (or the repo's datalogs/replays) against every
// scenario of its territory, pull by pull: no scenario cast the pull lived to see may be missing,
// casts the sim makes together must land together, and every wait between them must be one some
// recorded pull also waited. A pull had one roll, so its run is the seed that matches it best.
// Runs on the machine that has the recordings, not in CI.
public class RealRecordingsTests
{
    // Neighbouring seeds of a seeded Random roll alike for their first draws; hashed ones reach every variant.
    private static readonly int[] Seeds = Enumerable.Range(1, 16).Select(i => new Rng(i).Fork("recording").Seed).ToArray();

    private static readonly HashSet<string> KeptKinds = ["recording", "duty", "combat", "cast"];
    private static readonly string[] KeptColumns = ["t", "kind", "id", "name", "actor", "actor_name"];

    private static readonly ConcurrentDictionary<(Type, int), List<CastRow>> SimRuns = new();

    private static List<CastRow> Sim(Type scenarioType, int seed)
        => SimRuns.GetOrAdd((scenarioType, seed), key => Casts(CastTimelines.SimRows(key.Item1, 0, key.Item2, out _)));

    private static List<CastRow> Casts(IEnumerable<Dictionary<string, string>> rows)
        => rows.Select(CastRow.From).OfType<CastRow>().Where(c => c.IsEnemy).OrderBy(c => c.T).ToList();

    private static List<Dictionary<string, string>> Load(string file)
        => RecordingRows.Load(file, KeptKinds).Select(r => KeptColumns.Where(r.ContainsKey).ToDictionary(c => c, c => r[c])).ToList();

    // The recording row comes first, so the territory costs two lines.
    private static uint? Territory(string file)
    {
        using var reader = RecordingRows.Open(file);
        return reader.ReadLine() is { } header && reader.ReadLine() is { } first ? Recording.Territory(SimTimeline.Read($"{header}\n{first}\n")) : null;
    }

    private static List<(string File, uint Territory)> Files()
        => RecordingParityRun.ReplaysDir() is not { } dir ? [] : Directory.EnumerateFiles(dir)
            .Where(f => f.EndsWith(".csv") || f.EndsWith(".csv.gz")).OrderBy(f => f)
            .Select(f => (f, Territory(f))).Where(x => x.Item2 is not null).Select(x => (x.f, x.Item2!.Value)).ToList();

    private static List<Type> ScenariosOf(uint territory)
        => ScenarioCatalog.Create().Scenarios.Where(s => s.Phase.Zone.TerritoryId == territory && s.AiStrats.Count > 0).Select(s => s.GetType()).Distinct().ToList();

    public static IEnumerable<TestCaseData> Cases()
    {
        foreach (var (file, territory) in Files())
            foreach (var type in ScenariosOf(territory))
                yield return new TestCaseData(file, type).SetName($"{Path.GetFileName(file)} vs {type.Name}");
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
        var territory = Territories.GetOrAdd(Files().First(f => f.File == file).Territory, t => new Lazy<TerritoryRun>(() => RunTerritory(t))).Value;
        var pulls = territory.Pulls.Where(p => p.File == file && p.Scenario == scenarioType).ToList();
        if (pulls.Count == 0) Assert.Ignore("no pull of this recording plays the scenario's stretch");
        var problems = new List<string>();
        foreach (var pull in pulls)
        {
            TestContext.Out.WriteLine($"pull {pull.Pull}, seed {pull.Seed}");
            TestContext.Out.WriteLine(pull.Report);
            problems.AddRange(pull.Problems(territory.Waits[scenarioType]).Select(p => $"pull {pull.Pull}: {p}"));
        }
        Assert.That(problems, Is.Empty, () => string.Join("\n", problems));
    }

    // The same cast lands up to ~0.25 s either side of where its neighbours put it; a sim error lands further.
    private const float Slack = 0.4f;

    // Rolled variants a few seconds apart (Fall of Faith's tethers) pair with the wrong one past this.
    private const float PairWindow = 2f;

    // How far a stretch the party's damage or positioning sets (a knight's HP floor) may move the next cast.
    private const float StepWindow = 45f;

    // One copy per player an action targets: a pull with someone dead or out of reach makes fewer.
    private const float SameVolley = 0.1f;

    // Two stretches that open alike (P6's first and second Akh Afah) only part after a few beats.
    private const int MinMatchedBeats = 3;

    // Casts a wipe cut short land out of step: the party's deaths stall the bosses.
    private const float WipeMargin = 2f;

    // This many casts in a row the scenario never makes: the bosses moved on to the next stretch.
    private const int ForeignRun = 4;

    private static readonly ConcurrentDictionary<uint, Lazy<TerritoryRun>> Territories = new();

    private sealed record TerritoryRun(List<PullRun> Pulls, Dictionary<Type, Dictionary<string, (float Min, float Max)>> Waits);

    // Each recording is read once for every scenario of its territory: the waits a scenario's pulls
    // show across all of them are what one pull's own waits are judged against.
    private static TerritoryRun RunTerritory(uint territory)
    {
        var scenarios = ScenariosOf(territory);
        var pulls = new List<PullRun>();
        foreach (var (file, _) in Files().Where(f => f.Territory == territory))
        {
            var split = Recording.Pulls(Load(file), splitOnWipes: true);
            for (var i = 0; i < split.Count; i++)
                foreach (var scenario in scenarios)
                    if (Play(scenario, split[i]) is { } run) pulls.Add(run with { File = file, Pull = i + 1 });
        }
        var waits = scenarios.ToDictionary(s => s, s => pulls.Where(p => p.Scenario == s).SelectMany(p => p.EveryWait)
            .GroupBy(w => w.Key).ToDictionary(g => g.Key, g => (g.Min(w => w.Real), g.Max(w => w.Real))));
        return new TerritoryRun(pulls, waits);
    }

    private static PullRun? Play(Type scenario, List<Dictionary<string, string>> rows)
    {
        var sim1 = Sim(scenario, Seeds[0]);
        if (sim1.Count == 0) return null;
        var real = Casts(rows);
        if (!real.Any(c => c.ActionId == sim1[0].ActionId)) return null;
        var span = sim1[^1].T - sim1[0].T;
        var wipe = rows.Where(r => r.GetValueOrDefault("kind") == "duty" && r.GetValueOrDefault("id") == "wipe").Select(SimTimeline.Time).Cast<float?>().FirstOrDefault();
        var best = Openings(real, sim1[0].ActionId, span)
            .SelectMany(t0 => Seeds.Select(seed => Align(scenario, seed, Sim(scenario, seed), real, t0, wipe)))
            .OrderBy(p => p.Missing.Count).ThenBy(p => p.Drifted.Count).ThenBy(p => p.Waits.Sum(w => Math.Abs(w.Real - w.Sim)))
            .ThenByDescending(p => p.Matched.Count).First();
        var beats = best.Matched.Select(m => m.Sim.T).Distinct().Count();
        var reached = best.Matched.Count + best.Missing.Count;
        if (beats < MinMatchedBeats || best.Matched.Count < reached * RecordingParityRun.MinMatchedShare) return null;
        return best;
    }

    // Casts of the opening action at least a whole stretch apart; repeats inside one stretch aren't openings.
    private static List<float> Openings(List<CastRow> real, uint actionId, float span)
    {
        var openings = new List<float>();
        foreach (var t in real.Where(c => c.ActionId == actionId).Select(c => c.T))
            if (openings.Count == 0 || t - openings[^1] > span) openings.Add(t);
        return openings;
    }

    private sealed record Match(CastRow Sim, CastRow Real);
    private sealed record Wait(string Key, string Text, float Sim, float Real);

    private sealed record PullRun(Type Scenario, int Seed, List<Match> Matched, List<CastRow> Missing, List<string> Drifted, List<Wait> Waits, List<Wait> EveryWait, string Report)
    {
        public string File { get; init; } = "";
        public int Pull { get; init; }

        // A wait no recorded pull of this scenario ever made is the sim's; one some pull made is the fight's.
        public IEnumerable<string> Problems(Dictionary<string, (float Min, float Max)> recorded)
            => Missing.Select(c => $"{c.T:0.00} {c.Name} ({c.ActionId}) the recording never had")
                .Concat(Drifted)
                .Concat(Waits.Where(w => Math.Abs(w.Real - w.Sim) > Slack && recorded.TryGetValue(w.Key, out var r) && (w.Sim < r.Min - Slack || w.Sim > r.Max + Slack))
                    .Select(w => $"{w.Text}: sim {w.Sim:0.00} s, recorded {recorded[w.Key].Min:0.00}-{recorded[w.Key].Max:0.00} s"));
    }

    private static bool SameAction(CastRow a, CastRow b) => a.ActionId == b.ActionId || SameName(a.ActionId, b.ActionId);

    // Beat by beat: casts the sim makes at one time pair with the real casts nearest where the last
    // beat put them; a beat none of whose casts shows there is looked for further off, a stretch
    // the party's play moved. What a beat landed on carries to the next.
    private static PullRun Align(Type scenario, int seed, List<CastRow> sim, List<CastRow> real, float t0, float? wipe)
    {
        var taken = new bool[real.Count];
        var matched = new List<Match>();
        var unpaired = new List<(CastRow Sim, float Expected)>();
        var waits = new List<Wait>();
        var drifted = new List<string>();
        var report = new System.Text.StringBuilder();
        var anchor = real.FindIndex(c => c.T >= t0 && SameAction(sim[0], c));
        if (anchor < 0) return new PullRun(scenario, seed, [], sim, [], [], [], "");
        var offset = real[anchor].T - sim[0].T;
        (float SimT, float Offset, string Name)? last = null;
        var beats = new List<(float SimT, float Offset)>();

        foreach (var beat in sim.GroupBy(c => MathF.Round(c.T, 1)).Select(g => g.ToList()))
        {
            var pairs = PairBeat(beat, real, taken, offset, PairWindow);
            if (pairs.Count == 0)
            {
                // Forward of what the last beat landed on: casts keep their order.
                var ahead = (bool[])taken.Clone();
                var lastReal = matched.Count > 0 ? matched.Max(m => m.Real.T) : float.MinValue;
                for (var i = 0; i < real.Count; i++) ahead[i] |= real[i].T <= lastReal;
                foreach (var s in beat)
                {
                    if (Nearest(s, real, ahead, offset, StepWindow) is not (>= 0 and var far)) continue;
                    pairs = PairBeat(beat, real, taken, real[far].T - s.T, PairWindow);
                    break;
                }
            }
            foreach (var (s, r) in pairs) taken[r] = true;
            var beatMatches = pairs.Select(p => new Match(p.Sim, real[p.Real])).ToList();
            foreach (var s in beat.Where(s => !pairs.Any(p => p.Sim == s))) unpaired.Add((s, s.T + offset));
            if (beatMatches.Count == 0) continue;
            var dts = beatMatches.Select(m => m.Real.T - m.Sim.T).Order().ToList();
            var beatOffset = dts[dts.Count / 2];
            var judged = wipe is not { } w || beat[0].T + beatOffset <= w - WipeMargin;
            foreach (var m in beatMatches)
            {
                var dt = m.Real.T - m.Sim.T - beatOffset;
                report.AppendLine($"{m.Sim.T,8:0.00} {beatOffset - (last?.Offset ?? beatOffset),+7:+0.00;-0.00} {dt,+7:+0.00;-0.00}{(Math.Abs(dt) > Slack ? "!" : " ")} {m.Sim.Name} ({m.Sim.ActionId}) {m.Sim.ActorName}");
                if (judged && Math.Abs(dt) > Slack) drifted.Add($"{m.Sim.Name} {dt:+0.00;-0.00} off the casts it comes with");
            }
            if (last is { } prev && judged)
                waits.Add(new Wait($"{prev.SimT:0.0}>{beat[0].T:0.0}", $"{prev.Name} -> {beat[0].Name}", beat[0].T - prev.SimT, beat[0].T - prev.SimT + beatOffset - prev.Offset));
            matched.AddRange(beatMatches);
            offset = beatOffset;
            last = (beat[0].T, beatOffset, beat[0].Name);
            if (judged) beats.Add((beat[0].T, beatOffset));
        }

        var realEnd = RealEnd(sim, real, matched, wipe);
        var missing = new List<CastRow>();
        foreach (var (s, expected) in unpaired)
        {
            if (expected + PairWindow > realEnd) continue;
            if (matched.Any(m => m.Sim.ActionId == s.ActionId && Math.Abs(m.Sim.T - s.T) <= SameVolley)) continue;
            if (CutShort(matched, s)) continue;
            // Its caster did something the sim never does instead: a branch the bosses' HP picked (Bull's Steel for a dimension).
            if (real.Any(r => r.ActorName == s.ActorName && Math.Abs(r.T - expected) <= PairWindow && !sim.Any(c => SameAction(c, r)))) continue;
            missing.Add(s);
            report.AppendLine($"{s.T,8:0.00}   sim only          {s.Name} ({s.ActionId}) {s.ActorName}");
        }
        // Every pair of beats a pull saw: a pull that skipped a beat the sim plays still waited from one to the other.
        var everyWait = beats.SelectMany((a, i) => beats.Skip(i + 1).Select(b => new Wait($"{a.SimT:0.0}>{b.SimT:0.0}", "", b.SimT - a.SimT, b.SimT - a.SimT + b.Offset - a.Offset))).ToList();
        return new PullRun(scenario, seed, matched, missing, drifted, waits, everyWait, report.ToString());
    }

    private static List<(CastRow Sim, int Real)> PairBeat(List<CastRow> beat, List<CastRow> real, bool[] taken, float offset, float window)
    {
        var used = (bool[])taken.Clone();
        var pairs = new List<(CastRow, int)>();
        var firstCopy = new Dictionary<uint, float>();
        foreach (var s in beat)
        {
            // Copies of one action (one per player) land together; a dead player's missing copy mustn't take the next volley's.
            var i = firstCopy.TryGetValue(s.ActionId, out var at) ? Nearest(s, real, used, at - s.T, Slack) : Nearest(s, real, used, offset, window);
            if (i >= 0) firstCopy.TryAdd(s.ActionId, real[i].T);
            if (i < 0) continue;
            used[i] = true;
            pairs.Add((s, i));
        }
        return pairs;
    }

    private static int Nearest(CastRow s, List<CastRow> real, bool[] taken, float offset, float window)
    {
        var best = -1;
        var bestDt = float.MaxValue;
        for (var i = 0; i < real.Count; i++)
        {
            if (taken[i] || !SameAction(s, real[i])) continue;
            var dt = Math.Abs(real[i].T - s.T - offset);
            // The exact action wins a tie with a rolled variant of the same name.
            if (real[i].ActionId != s.ActionId) dt += 0.01f;
            if (dt > window || dt >= bestDt) continue;
            best = i;
            bestDt = dt;
        }
        return best;
    }

    // As far as the pull lived in this stretch: its last enemy cast, the last cast it matched once
    // the bosses moved on to a stretch the scenario never plays (a kill), and the wipe.
    private static float RealEnd(List<CastRow> sim, List<CastRow> real, List<Match> matched, float? wipe)
    {
        var end = real.Count == 0 ? 0f : real[^1].T;
        if (matched.Count > 0)
        {
            var simIds = sim.Select(c => c.ActionId).ToHashSet();
            var lastMatched = matched.Max(m => m.Real.T);
            var after = real.Where(c => c.T > lastMatched).ToList();
            bool Foreign(CastRow c) => !simIds.Contains(c.ActionId) && !sim.Any(s => SameName(s.ActionId, c.ActionId));
            var moved = Enumerable.Range(0, after.Count).FirstOrDefault(i => after.Skip(i).Take(ForeignRun).Count() == ForeignRun && after.Skip(i).Take(ForeignRun).All(Foreign), -1);
            if (moved >= 0) end = Math.Min(end, lastMatched + PairWindow);
        }
        if (wipe is { } w) end = Math.Min(end, w - WipeMargin);
        return end;
    }

    private static readonly DataminingGameData Data = new(new FakeRsvFunctions());

    // Recordings come from clients in any language; the sheet's name is the same for both.
    private static bool SameName(uint a, uint b)
        => Data.Action(a)?.Name is { Length: > 0 } name && name == Data.Action(b)?.Name;

    // A repeating action the sim keeps casting after the pull's last one: a kill ended it early, and the sim has no HP.
    private static bool CutShort(List<Match> matched, CastRow sim)
    {
        var real = matched.Where(m => m.Sim.ActionId == sim.ActionId).ToList();
        return real.Select(m => m.Sim.T).Distinct().Count() >= 2 && real.All(m => m.Sim.T < sim.T);
    }
}
