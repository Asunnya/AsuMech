using System.Globalization;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Tea;
using AsuMech.Scenarios.Tea.P2BjCc;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Tea.TeaConstants;

namespace AsuMech.Tests;

// The Tollgate strat: both robots stacked in the centre, the MT on Cruise Chaser.
public class TeaP2BjCcTollgateAiTests
{
    private static readonly int Strat = new TeaP2BjCcScenario().AiStrats.ToList().FindIndex(ai => ai is TeaP2BjCcTollgateAi);

    // Wider: `-- 'TestRunParameters.Parameter(name="SunnySeeds", value="50")'`.
    [Test]
    public void EverySeatClears([Values] PartyRole player)
    {
        var seeds = TestContext.Parameters.Get("SunnySeeds", 2);
        var stopAt = TestContext.Parameters.Get("StopAt") is { } text ? float.Parse(text, CultureInfo.InvariantCulture) : (float?)null;
        var failed = Enumerable.Range(1, seeds).Select(k => 1000 * (int)player + k)
            .Select(seed => ScenarioRun.Execute(typeof(TeaP2BjCcScenario), Strat, seed, new ScenarioRunOptions { PlayerRole = player, StopAt = stopAt }))
            .Where(run => !run.Passed).ToList();
        Assert.That(failed, Is.Empty, () => $"{failed.Count}/{seeds} failed:{Environment.NewLine}" + string.Join(Environment.NewLine, failed));
    }

    private static ScenarioRun Run(int seed, PartyRole player, float stopAt, Action<ScenarioProbe>? probe = null, Action<TeaP2BjCcStateOverrides>? overrides = null,
        Takeover[]? takeovers = null)
        => ScenarioRun.Execute(typeof(TeaP2BjCcScenario), Strat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            Probe = probe,
            Overrides = o => overrides?.Invoke((TeaP2BjCcStateOverrides)o),
            Takeovers = takeovers ?? [],
        });

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector2 At(ScenarioProbe p, PartyRole role) => Flat(p.Member(role)!.Position);

    private static TeaP2BjCcState State(ScenarioProbe p) => p.Game.Catalog.Scenarios.OfType<TeaP2BjCcScenario>().Single().LastState!;

    private static NisiLetter? NisiOf(ScenarioProbe p, PartyRole role)
        => Enum.GetValues<NisiLetter>().Where(l => p.Member(role)!.HasStatus(StatusId.FinalDecreeNisi(l))).Cast<NisiLetter?>().FirstOrDefault();

    private static PartyRole? Holder(ScenarioProbe p, ushort status)
        => PerRole.All.Where(r => p.Member(r)!.HasStatus(status)).Cast<PartyRole?>().FirstOrDefault();

    // Autos land on whoever each robot follows; the older strats keep Brute Justice on the MT.
    [Test]
    public void EachRobotFollowsTheTankStandingByIt([Values] bool tollgate)
    {
        var (bruteJustice, cruiseChaser) = ("", "");
        var (mainTank, offTank) = ("", "");
        var run = ScenarioRun.Execute(typeof(TeaP2BjCcScenario), tollgate ? Strat : 0, 7, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            StopAt = 16f,
            Finished = fake =>
            {
                string TargetOf(uint attack) => fake.Timeline.Rows.First(r => r["kind"] == "ability" && r["id"] == attack.ToString())["targets"];
                (bruteJustice, cruiseChaser) = (TargetOf(ActionId.BruteJusticeAttack), TargetOf(ActionId.CruiseChaserAttack));
            },
            Probe = p =>
            {
                if (!p.Crossed(10f)) return;
                (mainTank, offTank) = ($"{p.Member(MainTank)!.EntityId:X8}", $"{p.Member(OffTank)!.EntityId:X8}");
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(bruteJustice, Does.Contain(tollgate ? offTank : mainTank).IgnoreCase);
        Assert.That(cruiseChaser, Does.Contain(tollgate ? mainTank : offTank).IgnoreCase);
    }

    [Test]
    public void TheTanksCrossAtPhotonAndStackTheRobots()
    {
        var run = Run(11, CasterDps, 46f, p =>
        {
            if (p.Crossed(34.8f)) Assert.That(At(p, MainTank).X, Is.GreaterThan(4f));
            if (!p.Crossed(45f)) return;
            Assert.That(At(p, MainTank).X, Is.LessThan(-6f));
            Assert.That(At(p, OffTank).X, Is.GreaterThan(6f));
            foreach (var robot in new[] { State(p).Objects.BruteJustice!, State(p).Objects.CruiseChaser! })
                Assert.That(Flat(robot.Position).Length(), Is.LessThan(2f));
        });
        Assert.That(run.Passed, run.ToString);
    }

    // Water A, C, then 3; lightning a DPS, ST, MT, H1.
    [Test]
    public void TheStacksGoRoundTheirFixedSpots([Values(21, 22, 23)] int seed, [Values(MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps)] PartyRole lightning)
    {
        var holders = new List<PartyRole?>();
        var tornadoes = new List<Vector2>();
        var run = Run(seed, OffTank, 116f, p =>
        {
            foreach (var t in (float[])[52.9f, 82.6f, 112.3f, 115f])
                if (p.Crossed(t)) holders.Add(Holder(p, StatusId.CompressedLightning));
            if (p.Crossed(115f)) tornadoes.AddRange(State(p).Objects.Tornadoes.Select(t => Flat(t.Position)));
        }, o => o.FirstLightning[lightning] = true);
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(holders, Is.EqualTo(new PartyRole?[] { lightning, OffTank, MainTank, RegenHealer }));
            Assert.That(Vector2.Distance(tornadoes[0], new(0f, -12f)), Is.LessThan(1.5f));
            Assert.That(tornadoes[1].Y, Is.InRange(12f, 17f));
            Assert.That(MathF.Abs(tornadoes[1].X), Is.LessThan(2.5f));
            Assert.That(Vector2.Distance(tornadoes[2], new(7.8f, 7.8f)), Is.LessThan(7f));
        });
    }

    // The melee trade sides only when one side would have both Enumerations, or neither.
    [TestCase(MeleeDpsA, PhysRangedDps, true)]
    [TestCase(MeleeDpsB, CasterDps, true)]
    [TestCase(MeleeDpsA, MeleeDpsB, false)]
    [TestCase(PhysRangedDps, CasterDps, false)]
    [TestCase(MeleeDpsA, CasterDps, false)]
    [TestCase(MeleeDpsB, PhysRangedDps, false)]
    public void TheMeleeSwapForUnevenEnumerations(PartyRole first, PartyRole second, bool swap)
    {
        var west = 0f;
        var run = Run(31, RegenHealer, 80f, p =>
        {
            if (p.Crossed(68.6f)) west = At(p, MeleeDpsA).X;
        }, o =>
        {
            o.Enumeration[first] = true;
            o.Enumeration[second] = true;
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(west, swap ? Is.GreaterThan(3f) : Is.LessThan(-3f));
    }

    [Test]
    public void TheHealersBaitTheFireAndTheMines([Values(MainTank, OffTank)] PartyRole ice)
    {
        var run = Run(41, MeleeDpsB, 80f, p =>
        {
            foreach (var t in (float[])[61.6f, 63.6f])
            {
                if (!p.Crossed(t)) continue;
                var from = Flat(State(p).Objects.BruteJustice!.Position);
                var farthest = PerRole.All.OrderByDescending(r => Vector2.Distance(At(p, r), from)).Take(2);
                Assert.That(farthest, Is.EquivalentTo(new[] { RegenHealer, ShieldHealer }), $"{t}");
            }
            if (p.Crossed(79f)) Assert.That(State(p).Objects.GelidGaol, Is.Not.Null);
        }, o => o.IceTank = ice);
        Assert.That(run.Passed, run.ToString);
    }

    // No copy lands before one can last to Gavel, and the last line runs MT, H1, ST, H2 away from the ice.
    [Test]
    public void TheTollgateAndTheLastLineLeaveEveryoneTheirJudgment([Values] bool nisiOnDps, [Values(51, 52, 53, 54)] int seed)
    {
        var first = new Dictionary<PartyRole, float>();
        var run = Run(seed, PhysRangedDps, 135f, p =>
        {
            if (p.Time > 90f)
                foreach (var role in PerRole.All)
                    if (NisiOf(p, role) == State(p).Judgment[role] && p.Member(role)!.FindStatus(StatusId.FinalDecreeNisi(State(p).Judgment[role]))!.RemainingTime > 35.5f)
                        first.TryAdd(role, p.Time);
            if (!p.Crossed(133f)) return;
            Assert.That(PerRole.All.Where(r => NisiOf(p, r) != State(p).Judgment[r]), Is.Empty);
            Assert.That(new[] { ShieldHealer, OffTank, RegenHealer, MainTank }.Select(r => At(p, r).X), Is.Ordered);
        }, o => o.NisiOnDps = nisiOnDps);
        Assert.That(run.Passed, run.ToString);
        Assert.That(first.Values.Min(), Is.GreaterThan(97.2f));
    }

    [Test]
    public void D3TakesTheSuperJumpSouth()
    {
        var landed = Vector2.Zero;
        var run = Run(61, MainTank, 170f, p =>
        {
            if (p.Crossed(159f)) landed = Flat(State(p).Objects.BruteJustice!.Position);
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(landed.Y, Is.GreaterThan(14f));
        Assert.That(MathF.Abs(landed.X), Is.LessThan(2f));
    }

    // The human tank stands 2.5y off its spot for pass 2: its melee comes to it.
    [TestCase(MainTank)]
    [TestCase(OffTank)]
    public void AMeleeFollowsATankOffItsSpot(PartyRole tank)
    {
        var passed = false;
        var spot = new Vector2(tank == MainTank ? -6.2f : 5.6f, 3.6f);
        var run = Run(71, tank, 74.5f, p =>
        {
            if (p.Crossed(74f)) passed = PerRole.All.Count(r => NisiOf(p, r) == NisiOf(p, tank)) == 2;
        }, o => o.IceTank = tank == MainTank ? OffTank : MainTank, [new Takeover(69.3f, spot)]);
        Assert.That(run.Passed, run.ToString);
        Assert.That(passed);
    }

    // A live player runs at 6y/s and sets off late.
    [Test]
    public void NoStepAsksForMoreThanAPlayerCanRun([Values(81, 82, 83, 84, 85, 86)] int seed)
    {
        const float reaction = 0.3f;
        var tooFast = new HashSet<string>();
        var seen = new Dictionary<PartyRole, float>();
        var run = Run(seed, MainTank, 185f, p =>
        {
            foreach (var (role, order) in p.World.LastOrders)
            {
                if (order.ArrivalTime is not { } by || seen.GetValueOrDefault(role, -1f) == order.IssuedAt) continue;
                seen[role] = order.IssuedAt;
                var distance = Vector2.Distance(At(p, role), Flat(order.Target));
                var pace = distance / MathF.Max(by - order.IssuedAt - reaction, 0.1f);
                if (distance > 1f && pace > 5.5f) tooFast.Add($"{role} at {order.IssuedAt:F1}: {distance:F1}y by {by} is {pace:F1}y/s");
            }
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(tooFast, Is.Empty);
    }

    [Explicit]
    [Test]
    public void Trace()
    {
        var seed = TestContext.Parameters.Get("Seed", 1);
        var next = 0f;
        var run = ScenarioRun.Execute(typeof(TeaP2BjCcScenario), Strat, seed, new ScenarioRunOptions
        {
            PlayerRole = (PartyRole)(seed / 1000),
            Probe = p =>
            {
                if (p.Time < next) return;
                next = p.Time + 0.5f;
                string At(SimCharacter? m) => m is null ? "-" : $"{m.Position.X,5:F1},{m.Position.Z,5:F1}";
                string Nisi(SimCharacter m) => string.Concat(Enum.GetValues<NisiLetter>().Where(l => m.HasStatus(StatusId.FinalDecreeNisi(l))).Select(l => l.ToString()[..1]));
                var robots = p.World.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId is BNpcBaseId.BruteJustice or BNpcBaseId.CruiseChaser or BNpcBaseId.PlasmaShield)
                    .Select(e => $"{e.BNpcBaseId}[{At(e)} r{e.HitboxRadius:F1} f{float.RadiansToDegrees(e.Rotation):F0}]");
                TestContext.Out.WriteLine($"{p.Time,6:F1} " + string.Join(" ", PerRole.All.Select(r => $"{new[] { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" }[(int)r]}({At(p.Member(r))}){Nisi(p.Member(r)!)}")) + " " + string.Join(" ", robots));
            },
        });
        TestContext.Out.WriteLine(run);
    }
}
