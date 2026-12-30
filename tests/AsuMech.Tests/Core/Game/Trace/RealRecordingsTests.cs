using System.Collections.Concurrent;
using System.Text.RegularExpressions;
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

    private static readonly HashSet<string> KeptKinds = ["recording", "duty", "combat", "cast", "death"];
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
        var accepted = Accepted().Where(a => a.Scenario == scenarioType.Name).Select(a => a.Text).ToList();
        var problems = new List<string>();
        foreach (var pull in pulls)
        {
            TestContext.Out.WriteLine($"pull {pull.Pull}, seed {pull.Seed}");
            TestContext.Out.WriteLine(pull.Report);
            problems.AddRange(pull.Problems(territory.Waits[scenarioType], territory.Seen[scenarioType])
                .Where(p => !accepted.Any(a => Accepts(a, p))).Select(p => $"pull {pull.Pull}: {p}"));
        }
        Assert.That(problems, Is.Empty, () => string.Join("\n", problems));
    }

    // A baseline text between slashes is a pattern: a spread the game shows, not one literal value.
    private static bool Accepts(string text, string problem)
        => text.Length > 2 && text[0] == '/' && text[^1] == '/' ? Regex.IsMatch(problem, text[1..^1]) : problem.Contains(text);

    private static List<(string Scenario, string Text)> Accepted()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AsuMech.sln"))) dir = dir.Parent;
        var path = Path.Combine(dir?.FullName ?? throw new InvalidOperationException("AsuMech.sln not found above the test binaries"),
            "tests", "AsuMech.Tests", "Core", "Game", "Trace", "real-recordings-baseline.txt");
        return File.ReadAllLines(path).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('\t'))
            .Where(f => f.Length >= 3 && f[2].Trim().Length > 0).Select(f => (f[0], f[1])).ToList();
    }

    [Test]
    public void EveryBaselineLineNamesAScenarioAndGivesAReason()
    {
        var names = ScenarioCatalog.Create().Scenarios.Select(s => s.GetType().Name).ToHashSet();
        Assert.That(Accepted().Select(a => a.Scenario).Distinct(), Is.SubsetOf(names));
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

    // Pulls whose recording can't be trusted, by file name prefix and pull.
    private static readonly (string File, int Pull, string Why)[] Untrusted =
    [
        ("1122_20261204_003713", 2, "fast-forwarded: Laser Shower to Ion Efflux in 2.8 s"),
        ("777_20261118_214720", 17, "cast rows hold one Eruption and Feather Rain per volley while the cast bars show more"),
        ("777_20261206_180557", 2, "timestamps squeezed and stretched: Predation 2.8 s after Homing Lasers"),
        ("1363_20261205_222301", 7, "Stray Spray set off by players walking into the orbs while the party wiped"),
        ("1122_20261204_221501", 10, "casts scatter up to 5 s off their beats: Wave Repeater +5.14 after Wave Cannon +0.86"),
        ("1327_20261219_091057", 1, "the client stalled before Ravenous Reach: Act 1's cast row lands 0.68 s late, 2.30 s before its hit"),
        ("1363_20261210_190511", 7, "the client stalled 6 s: Graven Image's cast row lands with Mystery Magic's, 22.6 s after Revolting Ruin III"),
        ("777_20261217_232030", 19, "the client stalled for 3 s during Ifrit's first Eruptions and caught up in a burst: 4.8 s between volleys instead of 2"),
        ("777_20261215_002357", 6, "wiped at Ultima right after Primal Roulette's Tank Purge; its Ultimate Predation absorbs and Eruptions pass for the roulette's"),
        ("777_20261215_060413", 5, "wiped in Ultimate Annihilation, before Primal Roulette; its Ultimate Predation absorbs and Eruptions pass for the roulette's"),
        ("777_20261209_183539", 14, "wiping from the gaols on: six players are dead when Titan casts Weight of the Land, and no puddle comes"),
        ("1238_20261209_000952", 8, "a duty recording played back with seeks: a whole P1 rotation lands in 2 s and Crystallize Time repeats every few seconds"),
        ("1238_20261122_160924", 16, "the tank dies to Quadruple Slap's first hit and the second never comes, though it does with a dead tank in another pull of the file"),
    ];

    private static readonly ConcurrentDictionary<uint, Lazy<TerritoryRun>> Territories = new();

    private sealed record TerritoryRun(List<PullRun> Pulls, Dictionary<Type, Dictionary<string, (float Min, float Max)>> Waits, Dictionary<Type, HashSet<string>> Seen);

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
            {
                if (Untrusted.Any(u => Path.GetFileName(file).StartsWith(u.File) && u.Pull == i + 1)) continue;
                foreach (var scenario in scenarios)
                    if (Play(scenario, split[i]) is { } run) pulls.Add(run with { File = file, Pull = i + 1 });
            }
        }
        pulls.RemoveAll(p => pulls.Any(o => IsOtherStretch(p, o)));
        var waits = scenarios.ToDictionary(s => s, s => pulls.Where(p => p.Scenario == s).SelectMany(p => p.EveryWait)
            .GroupBy(w => w.Key).ToDictionary(g => g.Key, g => (g.Min(w => w.Real), g.Max(w => w.Real))));
        var seen = scenarios.ToDictionary(s => s, s => pulls.Where(p => p.Scenario == s).SelectMany(p => p.Matched).Select(m => BeatKey(m.Sim)).ToHashSet());
        return new TerritoryRun(pulls, waits, seen);
    }

    // A short pull of one stretch also reads as another that opens alike (both Vamp Stomps on Hardcore).
    private static bool IsOtherStretch(PullRun p, PullRun o)
        => p.Missing.Count > 0 && o.Scenario != p.Scenario && o.File == p.File && o.Pull == p.Pull
            && o.Missing.Count < p.Missing.Count && o.Matched.Any(m => m.Real == p.Matched[0].Real)
            && p.Missing.All(c => !Sim(o.Scenario, o.Seed).Any(s => SameAction(s, c)));

    private static string BeatKey(CastRow c) => $"{c.T:0.0}:{c.ActionId}";

    private static PullRun? Play(Type scenario, List<Dictionary<string, string>> rows)
    {
        var real = Casts(rows);
        var wipe = rows.Where(r => r.GetValueOrDefault("kind") == "duty" && r.GetValueOrDefault("id") == "wipe").Select(SimTimeline.Time).Cast<float?>().FirstOrDefault();
        var deaths = rows.Where(r => r.GetValueOrDefault("kind") == "death")
            .Select(r => (SimTimeline.Time(r), uint.TryParse(r.GetValueOrDefault("actor"), System.Globalization.NumberStyles.HexNumber, null, out var a) ? a : 0u)).ToList();
        // An opening the scenario rolls (a fire or a lightning Cyclonic Break) plays only against the seeds that
        // roll it, and has to pass on its own: a stray cast of the other one must not take its place.
        return Best(Seeds.Where(seed => Sim(scenario, seed).Count > 0).GroupBy(seed => Sim(scenario, seed)[0].ActionId)
            .Select(seeds => Best(Openings(real, Sim(scenario, seeds.First()))
                .SelectMany(t0 => seeds.Select(seed => Align(scenario, seed, Sim(scenario, seed), real, t0, wipe, deaths)))
                .Where(p => !p.CasterNeverSeen)))
            .Where(IsThisStretch).Select(p => p!));
    }

    private static PullRun? Best(IEnumerable<PullRun> runs)
        => runs.OrderBy(p => p.Missing.Count).ThenBy(p => p.Drifted.Count).ThenBy(p => p.Waits.Sum(w => Math.Abs(w.Real - w.Sim)))
            .ThenByDescending(p => p.Matched.Count).FirstOrDefault();

    private static bool IsThisStretch(PullRun? best)
    {
        if (best is null) return false;
        var matchedBeats = best.Matched.Select(m => m.Sim.T).Distinct().Count();
        var missingBeats = best.Missing.Select(c => c.T).Distinct().Count(t => !best.Matched.Any(m => m.Sim.T == t));
        return best.InStepBeats >= MinMatchedBeats && matchedBeats > (matchedBeats + missingBeats) * RecordingParityRun.MinMatchedShare;
    }

    // Every cast of the opening action, unless the scenario repeats it itself: then only those a
    // whole stretch apart, since a repeat inside one stretch isn't an opening.
    private static List<float> Openings(List<CastRow> real, List<CastRow> sim)
    {
        var opener = sim[0].ActionId;
        var all = real.Where(c => c.ActionId == opener).Select(c => c.T).Distinct().ToList();
        if (sim.Count(c => c.ActionId == opener && c.T - sim[0].T > SameVolley) == 0) return all;
        var span = sim[^1].T - sim[0].T;
        var openings = new List<float>();
        foreach (var t in all)
            if (openings.Count == 0 || t - openings[^1] > span) openings.Add(t);
        return openings;
    }

    private sealed record Match(CastRow Sim, CastRow Real);
    private sealed record Wait(string Key, string Text, float Sim, float Real);

    private sealed record PullRun(Type Scenario, int Seed, List<Match> Matched, List<CastRow> Missing, List<CastRow> Jumped, List<string> Drifted,
        List<Wait> Waits, List<Wait> EveryWait, int InStepBeats, bool CasterNeverSeen, string Report)
    {
        public string File { get; init; } = "";
        public int Pull { get; init; }

        // A wait no recorded pull of this scenario ever made is the sim's; one some pull made is the
        // fight's. A cast a push jumped over is the sim's only if no pull ever cast it there.
        public IEnumerable<string> Problems(Dictionary<string, (float Min, float Max)> recorded, HashSet<string> seen)
            => Missing.Concat(Jumped.Where(c => !seen.Contains(BeatKey(c)))).Select(c => $"{c.T:0.00} {c.Name} ({c.ActionId}) the recording never had")
                .Concat(Drifted)
                .Concat(Waits.Where(w => Math.Abs(w.Real - w.Sim) > Slack && recorded.TryGetValue(w.Key, out var r) && (w.Sim < r.Min - Slack || w.Sim > r.Max + Slack))
                    .Select(w => $"{w.Text}: sim {w.Sim:0.00} s, recorded {recorded[w.Key].Min:0.00}-{recorded[w.Key].Max:0.00} s"));
    }

    // What each caster casts at each beat across every seed: a rolled variant (Future's or Past's End)
    // is the same beat.
    private static readonly ConcurrentDictionary<Type, Dictionary<string, HashSet<uint>>> Rolled = new();

    private static Dictionary<string, HashSet<uint>> RolledAt(Type scenario)
        => Rolled.GetOrAdd(scenario, s => Seeds.SelectMany(seed => Sim(s, seed)).GroupBy(c => $"{MathF.Round(c.T, 1)}:{c.ActorName}")
            .ToDictionary(g => g.Key, g => g.Select(c => c.ActionId).ToHashSet()));

    // Beat by beat: casts the sim makes at one time pair with the real casts nearest where the last
    // beat put them; once a few beats line up, a beat none of whose casts shows there is looked for
    // further on, a stretch the party's play moved. What a beat landed on carries to the next.
    private static PullRun Align(Type scenario, int seed, List<CastRow> sim, List<CastRow> real, float t0, float? wipe, List<(float T, uint Actor)> deaths)
    {
        var rolled = RolledAt(scenario);
        bool Same(CastRow s, CastRow r) => SameAction(s, r) || Rolled(s, r);
        bool Rolled(CastRow s, CastRow r) => rolled.TryGetValue($"{MathF.Round(s.T, 1)}:{s.ActorName}", out var alts) && alts.Contains(r.ActionId);
        var actors = new Dictionary<uint, uint>();
        var taken = new bool[real.Count];
        var matched = new List<Match>();
        var unpaired = new List<(CastRow Sim, float Expected, float Offset)>();
        var waits = new List<Wait>();
        var drifted = new List<string>();
        var report = new System.Text.StringBuilder();
        var anchor = real.FindIndex(c => c.T >= t0 && Same(sim[0], c));
        if (anchor < 0) return new PullRun(scenario, seed, [], sim, [], [], [], [], 0, true, "");
        var offset = real[anchor].T - sim[0].T;
        var steady = offset;
        (float SimT, float Offset, string Name)? last = null;
        var beats = new List<(float SimT, float Offset)>();
        var inStep = 0;
        var skipped = 0;

        foreach (var beat in sim.GroupBy(c => MathF.Round(c.T, 1)).Select(g => g.ToList()))
        {
            var pairs = PairBeat(beat, real, taken, offset, PairWindow, Rolled, actors);
            // A beat the party moved (Gigastorm when the plume dies) doesn't move the ones after it.
            if (pairs.Count == 0 && steady != offset) pairs = PairBeat(beat, real, taken, steady, PairWindow, Rolled, actors);
            var moved = pairs.Count == 0;
            if (!moved) inStep++;
            else if (inStep >= 2)
            {
                // Forward of what the last beat landed on: casts keep their order.
                var ahead = (bool[])taken.Clone();
                var lastReal = matched.Max(m => m.Real.T);
                for (var i = 0; i < real.Count; i++) ahead[i] |= real[i].T <= lastReal;
                foreach (var s in beat)
                {
                    // The sim's own action only: a same-name variant that far off is another stretch's.
                    if (Nearest(s, real, ahead, offset, StepWindow, (a, b) => a.ActionId == b.ActionId, actors) is not (>= 0 and var far)) continue;
                    pairs = PairBeat(beat, real, taken, real[far].T - s.T, PairWindow, Rolled, actors);
                    break;
                }
            }
            foreach (var (s, r) in pairs)
            {
                taken[r] = true;
                actors.TryAdd(s.Actor, real[r].Actor);
            }
            var beatMatches = pairs.Select(p => new Match(p.Sim, real[p.Real])).ToList();
            foreach (var s in beat.Where(s => !pairs.Any(p => p.Sim == s))) unpaired.Add((s, s.T + offset, offset));
            if (beatMatches.Count == 0)
            {
                skipped++;
                continue;
            }
            var dts = beatMatches.Select(m => m.Real.T - m.Sim.T).Order().ToList();
            var beatOffset = dts[dts.Count / 2];
            var judged = wipe is not { } w || beat[0].T + beatOffset <= w - WipeMargin;
            foreach (var m in beatMatches)
            {
                var dt = m.Real.T - m.Sim.T - beatOffset;
                report.AppendLine($"{m.Sim.T,8:0.00} {beatOffset - (last?.Offset ?? beatOffset),+7:+0.00;-0.00} {dt,+7:+0.00;-0.00}{(Math.Abs(dt) > Slack ? "!" : " ")} {m.Sim.Name} ({m.Sim.ActionId}) {m.Sim.ActorName}");
                if (judged && Math.Abs(dt) > Slack) drifted.Add($"{m.Sim.Name} {dt:+0.00;-0.00} off the casts it comes with");
            }
            // A wait across beats the pull skipped (a push past Hardcore) is the party's, not the sim's.
            if (last is { } prev && judged && !(moved && skipped > 0))
                waits.Add(new Wait($"{prev.SimT:0.0}>{beat[0].T:0.0}", $"{prev.Name} -> {beat[0].Name}", beat[0].T - prev.SimT, beat[0].T - prev.SimT + beatOffset - prev.Offset));
            matched.AddRange(beatMatches);
            offset = beatOffset;
            if (!moved) steady = beatOffset;
            skipped = 0;
            last = (beat[0].T, beatOffset, beat[0].Name);
            if (judged) beats.Add((beat[0].T, beatOffset));
        }

        var realEnd = RealEnd(sim, real, matched, wipe);
        var missing = new List<CastRow>();
        var jumped = new List<CastRow>();
        foreach (var (s, expected, at) in unpaired)
        {
            if (expected + PairWindow > realEnd) continue;
            if (matched.Any(m => SameAction(m.Sim, s) && Math.Abs(m.Sim.T - s.T) <= SameVolley)) continue;
            if (CutShort(matched, s)) continue;
            // The pull took another variant of it earlier (Titan's Landslide unawakened): its follow-ups are that branch's.
            if (matched.Any(m => m.Sim.T < s.T && SameName(m.Sim.ActionId, s.ActionId) && m.Real.ActionId != m.Sim.ActionId)) continue;
            // One per living target (Light Pillar): with the party dying, fewer come.
            if (deaths.Any(d => d.T < expected) && matched.Any(m => m.Sim.ActionId == s.ActionId)) continue;
            // Its caster, or the boss it volleys with, was killed first (Living Liquid pushed before its proteans).
            if (sim.Where(c => Math.Abs(c.T - s.T) <= SameVolley).Any(c => actors.TryGetValue(c.Actor, out var a) && deaths.Any(d => d.Actor == a && d.T < expected))) continue;
            // The bosses did something the sim never does instead, between the beats around it: a branch
            // their HP picked (Bull's Steel for a dimension, Brutal Rain for Hardcore, an enrage).
            var before = matched.Where(m => m.Sim.T < s.T).Select(m => m.Real.T).DefaultIfEmpty(float.MinValue).Max();
            var after = matched.Where(m => m.Sim.T > s.T).Select(m => m.Real.T).DefaultIfEmpty(expected + StepWindow).Min();
            if (real.Any(r => r.T > before && r.T < after && Math.Abs(r.T - expected) <= StepWindow && !sim.Any(c => Same(c, r)))) continue;
            // The fight jumped ahead past it (a push): the next beat landed earlier than this one would have.
            if (matched.Where(m => m.Sim.T > s.T).MinBy(m => m.Sim.T) is { } next && next.Real.T - next.Sim.T < at - Slack)
            {
                jumped.Add(s);
                continue;
            }
            missing.Add(s);
            report.AppendLine($"{s.T,8:0.00}   sim only          {s.Name} ({s.ActionId}) {s.ActorName}");
        }
        // A caster whose casts the pull lived to see and none of which showed: the pull isn't this stretch.
        var casters = unpaired.Where(u => u.Expected + PairWindow <= realEnd && u.Sim.ActorName.Length > 0).Select(u => u.Sim.ActorName).ToHashSet();
        var neverSeen = casters.Any(name => !matched.Any(m => m.Sim.ActorName == name));
        // Every pair of beats a pull saw: a pull that skipped a beat the sim plays still waited from one to the other.
        var everyWait = beats.SelectMany((a, i) => beats.Skip(i + 1).Select(b => new Wait($"{a.SimT:0.0}>{b.SimT:0.0}", "", b.SimT - a.SimT, b.SimT - a.SimT + b.Offset - a.Offset))).ToList();
        return new PullRun(scenario, seed, matched, missing, jumped, drifted, waits, everyWait, inStep, neverSeen, report.ToString());
    }

    private static List<(CastRow Sim, int Real)> PairBeat(List<CastRow> beat, List<CastRow> real, bool[] taken, float offset, float window,
        Func<CastRow, CastRow, bool> rolled, Dictionary<uint, uint> actors)
    {
        var used = (bool[])taken.Clone();
        var pairs = new List<(CastRow, int)>();
        var firstCopy = new Dictionary<uint, float>();
        // The sim's own action first; a variant another seed rolls there only for what's left.
        foreach (var same in new Func<CastRow, CastRow, bool>[] { SameAction, rolled })
            foreach (var s in beat.Where(s => !pairs.Any(p => p.Item1 == s)).ToList())
            {
                // Copies of one action (one per player) land together; a dead player's missing copy mustn't take the next volley's.
                var i = firstCopy.TryGetValue(s.ActionId, out var at) ? Nearest(s, real, used, at - s.T, Slack, same, actors) : Nearest(s, real, used, offset, window, same, actors);
                if (i < 0) continue;
                firstCopy.TryAdd(s.ActionId, real[i].T);
                used[i] = true;
                pairs.Add((s, i));
            }
        return pairs;
    }

    private static int Nearest(CastRow s, List<CastRow> real, bool[] taken, float offset, float window, Func<CastRow, CastRow, bool> same, Dictionary<uint, uint> actors)
    {
        var best = -1;
        var bestDt = float.MaxValue;
        for (var i = 0; i < real.Count; i++)
        {
            if (taken[i] || !same(s, real[i])) continue;
            var dt = Math.Abs(real[i].T - s.T - offset);
            if (dt > window) continue;
            // The exact action, then the caster already paired with this one, win a near tie.
            if (real[i].ActionId != s.ActionId) dt += 0.01f;
            if (actors.TryGetValue(s.Actor, out var actor) && actor != real[i].Actor) dt += 0.05f;
            if (dt >= bestDt) continue;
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

    private static bool SameAction(CastRow a, CastRow b) => a.ActionId == b.ActionId || SameName(a.ActionId, b.ActionId);

    private static readonly DataminingGameData Data = new(new FakeRsvFunctions(new SimTimeline()));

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
