using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Tea.P2BjCc;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Tea.TeaConstants;

namespace AsuMech.Tests;

public class TeaP2BjCcKrAiTests
{
    private static readonly int Kr = TeaKrStratTests.StratOf(typeof(TeaP2BjCcScenario));

    private static ScenarioRun Run(int seed, PartyRole player, float stopAt, Action<ScenarioProbe>? probe = null, Action<TeaP2BjCcStateOverrides>? pin = null,
        Takeover[]? takeovers = null)
        => ScenarioRun.Execute(typeof(TeaP2BjCcScenario), Kr, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            Probe = probe,
            Overrides = o => pin?.Invoke((TeaP2BjCcStateOverrides)o),
            Takeovers = takeovers ?? [],
            WriteArtifactsOnFailure = takeovers is null,
        });

    private static Vector2 At(ScenarioProbe p, PartyRole role) => new(p.Member(role)!.Position.X, p.Member(role)!.Position.Z);

    private static TeaP2BjCcState State(ScenarioProbe p) => p.Game.Catalog.Scenarios.OfType<TeaP2BjCcScenario>().Single().LastState!;

    private static NisiLetter? NisiOf(ScenarioProbe p, PartyRole role)
        => Enum.GetValues<NisiLetter>().Where(l => p.Member(role)!.HasStatus(StatusId.FinalDecreeNisi(l))).Cast<NisiLetter?>().FirstOrDefault();

    [Test]
    public void ThePartyOpensOnTheClockWithD2AtElevenAndTheShieldHealerAtOne()
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = Run(1, CasterDps, 18f, p =>
        {
            if (!p.Crossed(16f)) return;
            foreach (var role in PerRole.All) at[role] = At(p, role);
        });
        Assert.That(run.Passed, run.ToString);
        PartyRole[] clockwise = [ShieldHealer, CasterDps, OffTank, MeleeDpsA, RegenHealer, PhysRangedDps, MainTank, MeleeDpsB];
        Assert.That(clockwise.Select(r => (float.RadiansToDegrees(MathF.Atan2(at[r].X, -at[r].Y)) + 360f) % 360f), Is.Ordered);
    }

    [Test]
    public void TheHealersTakeTheFireAndTheMinesEast([Values(MainTank, OffTank)] PartyRole ice)
    {
        var baited = new List<PartyRole[]>();
        var run = Run(41, MeleeDpsB, 80f, p =>
        {
            foreach (var t in (float[])[61.6f, 63.6f])
            {
                if (!p.Crossed(t)) continue;
                var bruteJustice = State(p).Objects.BruteJustice!.Position;
                var from = new Vector2(bruteJustice.X, bruteJustice.Z);
                baited.Add(PerRole.All.OrderByDescending(r => Vector2.Distance(At(p, r), from)).Take(2).Order().ToArray());
                Assert.That(At(p, RegenHealer).X, Is.GreaterThan(8f));
                Assert.That(At(p, ShieldHealer).X, Is.GreaterThan(8f));
            }
        }, o => o.IceTank = ice);
        Assert.That(run.Passed, run.ToString);
        Assert.That(baited, Is.EqualTo(new[] { new[] { RegenHealer, ShieldHealer }, new[] { RegenHealer, ShieldHealer } }));
    }

    [Test]
    public void TheFirstWaterFallsAtAAndTheOtherTwoAtC([Values(21, 22, 23)] int seed)
    {
        var dropped = new List<Vector2>();
        var run = Run(seed, RegenHealer, 113f, p =>
        {
            foreach (var t in (float[])[52.8f, 82.5f, 112.2f])
                if (p.Crossed(t)) dropped.Add(At(p, PerRole.All.Single(r => p.Member(r)!.HasStatus(StatusId.CompressedWater))));
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(dropped[0], new Vector2(0f, -12f)), Is.LessThan(1.5f));
            Assert.That(Vector2.Distance(dropped[1], new Vector2(0f, 12.2f)), Is.LessThan(1.5f));
            Assert.That(Vector2.Distance(dropped[2], new Vector2(0f, 12.2f)), Is.LessThan(1.5f));
        });
    }

    [Test]
    public void TheLastLineRunsAlphaToDeltaAwayFromTheIceAndEveryoneHasTheirJudgment([Values] bool nisiOnDps, [Values(51, 52, 53, 54)] int seed)
    {
        var first = new Dictionary<PartyRole, float>();
        PartyRole[] eastToWest = [];
        var run = Run(seed, PhysRangedDps, 135f, p =>
        {
            if (p.Time > 90f)
                foreach (var role in PerRole.All)
                    if (NisiOf(p, role) == State(p).Judgment[role] && p.Member(role)!.FindStatus(StatusId.FinalDecreeNisi(State(p).Judgment[role]))!.RemainingTime > 35.5f)
                        first.TryAdd(role, p.Time);
            if (!p.Crossed(133f)) return;
            Assert.That(PerRole.All.Where(r => NisiOf(p, r) != State(p).Judgment[r]), Is.Empty);
            eastToWest = PerRole.All.Where(r => !r.IsDps()).OrderByDescending(r => At(p, r).X).ToArray();
            Assert.That(eastToWest.Select(r => State(p).Judgment[r]), Is.Ordered);
        }, o => o.NisiOnDps = nisiOnDps);
        Assert.That(run.Passed, run.ToString);
        Assert.That(first.Values.Min(), Is.GreaterThan(97.2f));
    }

    [Test]
    public void D3TakesTheSuperJumpAtFive()
    {
        var landed = Vector2.Zero;
        var run = Run(61, MainTank, 170f, p =>
        {
            if (p.Crossed(159f)) landed = new Vector2(State(p).Objects.BruteJustice!.Position.X, State(p).Objects.BruteJustice!.Position.Z);
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(landed.X, Is.GreaterThan(5f));
        Assert.That(landed.Y, Is.GreaterThan(10f));
    }

    [Test]
    public void MinesTheOffTankLeavesGoOffOnTheParty()
    {
        var run = Run(41, OffTank, 80f, takeovers: [new Takeover(68.95f, new Vector2(4f, -8f))]);
        Assert.That(run.Deaths, Is.Not.Empty);
    }

    [Test]
    public void AHealerMissingTheLastLineLosesItsJudgment()
    {
        var run = Run(51, RegenHealer, 137f, takeovers: [new Takeover(113.5f, new Vector2(14f, 10f))]);
        Assert.That(run.Deaths.Select(d => d.Cause), Has.Some.Contains("Final Judgment"));
    }

    // The human tank stands off its spot for the second pass: its melee comes to it.
    [Test]
    public void AMeleeFollowsATankOffItsSpot()
    {
        var passed = false;
        var run = Run(71, MainTank, 74.5f, p =>
        {
            if (p.Crossed(74f)) passed = PerRole.All.Count(r => NisiOf(p, r) == NisiOf(p, MainTank)) == 2;
        }, o => o.IceTank = OffTank, [new Takeover(69.3f, new Vector2(-11.3f, 1.2f))]);
        Assert.That(run.Passed, run.ToString);
        Assert.That(passed);
    }

    // A roll where the healer's straight way to the outermost place brushes the DPS next to it.
    [Test]
    public void TheHealerComesUpItsOwnColumnToTheLastLine()
    {
        var run = Run(423096109, RegenHealer, 185f);
        Assert.That(run.Passed, run.ToString);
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
                var distance = Vector2.Distance(At(p, role), new Vector2(order.Target.X, order.Target.Z));
                var pace = distance / MathF.Max(by - order.IssuedAt - reaction, 0.1f);
                if (distance > 1f && pace > 5.5f) tooFast.Add($"{role} at {order.IssuedAt:F1}: {distance:F1}y by {by} is {pace:F1}y/s");
            }
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(tooFast, Is.Empty);
    }
}
