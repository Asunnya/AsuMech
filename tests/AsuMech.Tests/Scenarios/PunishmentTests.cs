using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Game.Trace;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Legacy;

namespace AsuMech.Tests;

// The strat runs prove a scenario can be cleared; these prove it can be failed. A player who stands
// still, wanders at random, or steps into a lethal area must be punished. A scenario that lets one
// through fails unless punishment-baseline.txt accepts it with a reason. A sectioned scenario is judged
// tab by tab too: a whole phase ends an idle player at its first mechanic and says nothing of the rest.
public class PunishmentTests
{
    private const int Seed = 1;
    private static readonly int[] AfkSeeds = [1, 2, 3, 4, 5, 6, 7, 8];
    // A tab's clock is past this from the start, so there the player is idle at once.
    private const float TakeoverAt = 0.5f;
    private const float WanderEvery = 1.5f;
    private const float WanderRadius = 15f;
    // Points past this from the arena's centre are only used when nothing nearer is inside.
    private const float ArenaReach = 18f;
    // The player lands this long before the area snapshots.
    private const float StepInLead = 3 * ScenarioRun.FrameSeconds;
    // Damage lands within this of the snapshot; a death in it, to whatever the area turned into
    // (a combined action, an explosion it set off), is the punishment.
    private const float LethalWindow = 3f;

    private static string BaselinePath
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AsuMech.sln"))) dir = dir.Parent;
            return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("AsuMech.sln not found above the test binaries"),
                "tests", "AsuMech.Tests", "Scenarios", "punishment-baseline.txt");
        }
    }

    private static Dictionary<string, HashSet<string>> Accepted()
        => File.ReadAllLines(BaselinePath).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('\t')).Where(f => f.Length >= 3)
            .GroupBy(f => f[0]).ToDictionary(g => g.Key, g => g.Select(f => f[1]).ToHashSet());

    public sealed record Part(Type Scenario, int? Section, string Name)
    {
        public override string ToString() => Name;
    }

    private static IEnumerable<Part> PartsOf(IScenario scenario)
    {
        var type = scenario.GetType();
        yield return new Part(type, null, type.Name);
        if (scenario is not ISectionedScenario { Sections: var sections }) yield break;
        for (var i = 1; i < sections.Count; i++) yield return new Part(type, i, $"{type.Name}/{sections[i].Label}");
    }

    private static IEnumerable<Part> Parts()
        => ScenarioCatalog.Create().Scenarios.Where(s => s.AiStrats.Count > 0).DistinctBy(s => s.GetType()).OrderBy(s => s.GetType().Name).SelectMany(PartsOf);

    private static IEnumerable<TestCaseData> Scenarios() => Parts().Select(p => new TestCaseData(p).SetName(p.Name));

    [Test]
    public void EveryBaselineLineNamesAScenarioAndGivesAReason()
    {
        var names = Parts().Select(p => p.Name).ToHashSet();
        foreach (var line in File.ReadAllLines(BaselinePath).Where(l => l.Length > 0 && !l.StartsWith('#')))
        {
            var fields = line.Split('\t');
            Assert.That(fields, Has.Length.EqualTo(3), line);
            Assert.That(names, Does.Contain(fields[0]), line);
            Assert.That(fields[2].Trim(), Is.Not.Empty, line);
        }
    }

    // Punished: someone dies, a mechanic fails, or the player picks up a status the strat never
    // gives them (Damage Down, a vulnerability).
    [TestCaseSource(nameof(Scenarios))]
    public void StandingStillIsPunished(Part part)
    {
        var problems = new Dictionary<string, string>();
        foreach (var role in PerRole.All)
        {
            // A roll can leave the start spot safe; a seat no roll punishes for standing there has nothing to do.
            var cleared = 0;
            foreach (var seed in AfkSeeds)
            {
                var strat = StatusesOf(part, role, seed, afk: false, out var strategy);
                // Nor presses anything: the hits that ask for mitigation ask it of them too.
                var afk = StatusesOf(part, role, seed, afk: true, out var run);
                if (!strategy.Passed)
                {
                    problems[$"afk {role} strat"] = $"the strat itself fails: {strategy}";
                    break;
                }
                if (run.Failure is not null) problems[$"afk {role} threw"] = $"seed {seed}: {run.Failure}";
                else if (run.Passed && afk.IsSubsetOf(strat)) cleared++;
                else
                {
                    TestContext.Out.WriteLine($"{part.Name}: idle {role}, seed {seed}: {Punishment(run, afk.Except(strat))}");
                    break;
                }
            }
            if (cleared == AfkSeeds.Length) problems[$"afk {role}"] = $"a {role} who never moves clears it unharmed on every roll tried";
        }
        Judge(part, problems, "afk ");
    }

    private static string Punishment(ScenarioRun run, IEnumerable<ushort> statuses)
        => run.Deaths.Count > 0 ? string.Join(", ", run.Deaths.Take(3).Select(d => $"{d.Role} died to {d.Cause} at {d.Time:F1}"))
            : run.MechanicFailures.Count > 0 ? run.MechanicFailures[0].Reason
            : "picked up " + string.Join(", ", statuses.Select(s => $"{Natives.Data.StatusName(s)} ({s})"));

    private static HashSet<ushort> StatusesOf(Part part, PartyRole role, int seed, bool afk, out ScenarioRun run)
    {
        var seen = new HashSet<ushort>();
        run = ScenarioRun.Execute(part.Scenario, 0, seed, new ScenarioRunOptions
        {
            PlayerRole = role, Section = part.Section, WriteArtifactsOnFailure = false, UserActionsEnabled = afk,
            Takeovers = afk ? [new Takeover(TakeoverAt, null)] : [],
            Probe = p =>
            {
                if (p.Member(role) is { } player) seen.UnionWith(player.ActiveStatuses.Select(s => s.StatusId));
            },
        });
        return seen;
    }

    [TestCaseSource(nameof(Scenarios))]
    public void WanderingDiesToSomethingNamed(Part part)
    {
        var rng = new Random(Seed);
        var next = TakeoverAt;
        var role = SeatFor(part);
        var run = ScenarioRun.Execute(part.Scenario, 0, Seed, new ScenarioRunOptions
        {
            PlayerRole = role, Section = part.Section, WriteArtifactsOnFailure = false, Takeovers = [new Takeover(TakeoverAt, null)],
            Probe = p =>
            {
                if (p.Time < next || p.Member(role) is not { } player || !player.IsAlive()) return;
                next = p.Time + WanderEvery;
                var angle = rng.NextSingle() * MathF.Tau;
                var r = WanderRadius * MathF.Sqrt(rng.NextSingle());
                player.StopMoving();
                player.SetPosition(new Vector3(r * MathF.Cos(angle), 0f, r * MathF.Sin(angle)));
            },
        });
        var problems = new Dictionary<string, string>();
        if (run.Failure is not null) problems["wander threw"] = run.Failure;
        foreach (var death in run.Deaths.Where(d => string.IsNullOrWhiteSpace(d.Cause)))
            problems[$"wander unnamed {death.Role}"] = $"{death.Role} died at t={death.Time:F2} with no cause to show";
        Judge(part, problems, "wander ");
    }

    [TestCaseSource(nameof(Scenarios))]
    public void SteppingIntoALethalAreaKills(Part part)
    {
        var lethal = ActionTraits.Of(part.Scenario).Values.Where(t => t.AlwaysLethal).Select(t => t.ActionId).ToHashSet();
        var role = PerRole.All.SkipWhile(r => r != SeatFor(part)).Concat(PerRole.All).First(r => ClearsAs(part, r));

        var firsts = new Dictionary<uint, (float Time, Vector2 Inside)>();
        var now = 0f;
        void Record(AoeQuery q)
        {
            if (!firsts.ContainsKey(q.ActionId) && InsidePoint(q) is { } inside)
                firsts[q.ActionId] = (now + ScenarioRun.FrameSeconds, inside);
        }
        void OnSunny(AoeQuery q)
        {
            if (lethal.Contains(q.ActionId)) Record(q);
        }
        AoeQuery.Evaluated += OnSunny;
        DamageSolver.LethalAreaResolving += Record;
        ScenarioRun sunny;
        try
        {
            sunny = ScenarioRun.Execute(part.Scenario, 0, Seed, new ScenarioRunOptions
            {
                PlayerRole = role, Section = part.Section, WriteArtifactsOnFailure = false, Probe = p => now = p.Time,
            });
        }
        finally
        {
            AoeQuery.Evaluated -= OnSunny;
            DamageSolver.LethalAreaResolving -= Record;
        }
        Assume.That(sunny.Passed, $"the strat run itself fails: {sunny}");
        if (firsts.Count == 0) Assert.Pass($"{part.Name}: no area that always kills");

        var problems = new Dictionary<string, string>();
        var missed = new List<string>();
        foreach (var (actionId, (time, inside)) in firsts.OrderBy(f => f.Value.Time))
        {
            var wasInside = false;
            ScenarioProbe? probe = null;
            void OnProbe(AoeQuery q)
            {
                if (q.ActionId != actionId || probe?.Member(role) is not { } player) return;
                if (Math.Abs(probe.Time - time) <= 0.5f && q.SignedDistance(player.Position) is < 0f) wasInside = true;
            }
            AoeQuery.Evaluated += OnProbe;
            ScenarioRun run;
            try
            {
                run = ScenarioRun.Execute(part.Scenario, 0, Seed, new ScenarioRunOptions
                {
                    PlayerRole = role, Section = part.Section, WriteArtifactsOnFailure = false, StopAt = time + LethalWindow,
                    Takeovers = [new Takeover(time - StepInLead, inside)], Probe = p => probe = p,
                });
            }
            finally { AoeQuery.Evaluated -= OnProbe; }

            var name = $"{Natives.Data.ActionName(actionId)} ({actionId}) at t={time:F2}";
            var killed = run.Deaths.Any(d => d.Role == role && d.Time >= time - StepInLead && d.Time <= time + LethalWindow);
            if (run.Failure is not null) problems[$"step {actionId} threw"] = $"{name}: {run.Failure}";
            else if (killed) continue;
            else if (!wasInside) missed.Add($"{name}: the area moved off ({inside.X:F1},{inside.Y:F1}) before it snapshot");
            else problems[$"step {actionId}"] = $"{name}: {role} stood inside at ({inside.X:F1},{inside.Y:F1}) and lived";
        }
        TestContext.Out.WriteLine($"{part.Name}: {firsts.Count} lethal areas stepped into as {role}");
        if (missed.Count > 0) TestContext.Out.WriteLine("not checked:" + Environment.NewLine + string.Join(Environment.NewLine, missed));
        Judge(part, problems, "step ");
    }

    // A tab puts only the bots on their first spots, so the strat can lose a player seat it had to have in place.
    private static bool ClearsAs(Part part, PartyRole role)
        => part.Section is null || ScenarioRun.Execute(part.Scenario, 0, Seed, new ScenarioRunOptions { PlayerRole = role, Section = part.Section, WriteArtifactsOnFailure = false }).Passed;

    // Spread over the seats, the same on every run.
    private static PartyRole SeatFor(Part part) => PerRole.All[part.Name.Sum(c => c) % 8];

    // The deepest point of the area within the arena's reach.
    private static Vector2? InsidePoint(AoeQuery q)
    {
        var src = new Vector2(q.Source.Position.X, q.Source.Position.Z);
        var best = (Score: float.MaxValue, Point: Vector2.Zero);
        foreach (var point in Candidates(src))
        {
            if (q.SignedDistance(new Vector3(point.X, 0f, point.Y)) is not { } d || d > -0.5f) continue;
            var score = d + MathF.Max(0f, point.Length() - ArenaReach) * 10f;
            if (score < best.Score) best = (score, point);
        }
        return best.Score == float.MaxValue ? null : best.Point;
    }

    private static IEnumerable<Vector2> Candidates(Vector2 source)
    {
        foreach (var center in new[] { source, Vector2.Zero })
        {
            yield return center;
            foreach (var r in new[] { 0.5f, 1f, 2f, 3f, 5f, 8f, 12f, 16f, 20f, 25f, 30f })
                for (var i = 0; i < 24; i++)
                    yield return center + r * new Vector2(MathF.Cos(i * MathF.Tau / 24), MathF.Sin(i * MathF.Tau / 24));
        }
    }

    // An accepted line that no longer shows fails too, so the baseline stays true.
    private static void Judge(Part part, Dictionary<string, string> problems, string kind)
    {
        var accepted = Accepted().GetValueOrDefault(part.Name, []).Where(k => k.StartsWith(kind, StringComparison.Ordinal)).ToHashSet();
        var unexpected = problems.Where(p => !accepted.Contains(p.Key)).Select(p => $"[{p.Key}] {p.Value}")
            .Concat(accepted.Where(k => !problems.ContainsKey(k)).Select(k => $"[{k}] accepted in punishment-baseline.txt but no longer happens"))
            .ToList();
        Assert.That(unexpected, Is.Empty, () => string.Join(Environment.NewLine, unexpected));
    }
}
