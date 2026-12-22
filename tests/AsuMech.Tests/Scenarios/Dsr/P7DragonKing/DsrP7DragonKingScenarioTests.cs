using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Dsr.P7DragonKing;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
// Pinned to the clear: Flames on the first three Edges, Ice on the second Exaflare.
public class DsrP7DragonKingScenarioTests
{
    private static void Pinned(DsrP7DragonKingStateOverrides o)
    {
        var pinned = DsrP7DragonKingStateTests.Pinned();
        o.ExaflareHeadings = pinned.ExaflareHeadings;
        o.Elements = pinned.Elements;
        o.GigaflareOrder = pinned.GigaflareOrder;
    }

    private static void IceFirst(DsrP7DragonKingStateOverrides o)
    {
        Pinned(o);
        o.Elements = [AscalonElement.Ice, .. o.Elements!.Skip(1)];
    }

    [Test]
    public void StandingOnAnExaflareStartKills()
        => Negative<DsrP7DragonKingScenario>(MeleeDpsB)
            .Overrides<DsrP7DragonKingStateOverrides>(Pinned)
            .TeleportAt(46.5f, to: new Vector2(-6.93f, -4f))
            .ShouldKill(ActionId.ExaflaresEdgeFirst, MeleeDpsB);

    // The main tank holds enmity for the first Exaflare; from behind him the spots flip to his south.
    [Test]
    public void TheTopEnmityTankTurnsTheExaflaresWithTheDragonKing()
        => Negative<DsrP7DragonKingScenario>(MainTank)
            .Overrides<DsrP7DragonKingStateOverrides>(Pinned)
            .TeleportAt(38f, to: new Vector2(0f, 6f))
            .TeleportAt(46.5f, to: new Vector2(6.93f, 4f))
            .ShouldKill(ActionId.ExaflaresEdgeFirst, MainTank);

    [Test]
    public void StayingNearTheDragonKingForFlamesKills()
        => Negative<DsrP7DragonKingScenario>(CasterDps)
            .Overrides<DsrP7DragonKingStateOverrides>(Pinned)
            .TeleportAt(46.5f, to: new Vector2(2f, 0f))
            .ShouldKill(ActionId.FlamesOfAscalon, CasterDps);

    [Test]
    public void StayingAwayForIceKills()
        => Negative<DsrP7DragonKingScenario>(CasterDps)
            .Overrides<DsrP7DragonKingStateOverrides>(IceFirst)
            .TeleportAt(46.5f, to: new Vector2(0f, -15f))
            .ShouldKill(ActionId.IceOfAscalon, CasterDps);

    [Test]
    public void TheBotsClearThePinnedPullWithIceOnTheFirstExaflare()
        => Negative<DsrP7DragonKingScenario>(PhysRangedDps)
            .Overrides<DsrP7DragonKingStateOverrides>(IceFirst)
            .ShouldKillNoOneElse();

    [Test]
    public void BaitingTrinityTwiceInARowKills()
        => Negative<DsrP7DragonKingScenario>(MeleeDpsA)
            .Overrides<DsrP7DragonKingStateOverrides>(Pinned)
            .TeleportAt(58.5f, to: new Vector2(0f, 0.5f))
            .ShouldKill(ActionId.TrinityNearest, MeleeDpsA);

    [Test]
    public void TheTanksTradeTrinityElementsEachPair()
        => Negative<DsrP7DragonKingScenario>(PhysRangedDps)
            .Overrides<DsrP7DragonKingStateOverrides>(Pinned)
            .At(60f, p =>
            {
                Assert.That(p.Member(MainTank)!.HasStatus(StatusId.DarkResistanceDown));
                Assert.That(p.Member(OffTank)!.HasStatus(StatusId.TrinityLightResistanceDown));
                Assert.That(p.Member(MeleeDpsA)!.HasStatus(StatusId.PhysicalVulnerabilityUp));
                Assert.That(p.Member(MeleeDpsB)!.HasStatus(StatusId.PhysicalVulnerabilityUp));
                Assert.That(p.Member(PhysRangedDps)!.HasStatus(StatusId.PhysicalVulnerabilityUp), Is.False);
            })
            .At(84.5f, p =>
            {
                Assert.That(p.Member(OffTank)!.HasStatus(StatusId.DarkResistanceDown));
                Assert.That(p.Member(MainTank)!.HasStatus(StatusId.TrinityLightResistanceDown));
            })
            .ShouldKillNoOneElse();

    [Test]
    public void HoldingTheTankAkhMornWithoutAnInvulnKills()
        => Negative<DsrP7DragonKingScenario>(MainTank)
            .Overrides<DsrP7DragonKingStateOverrides>(Pinned)
            .WithMitigationChecks()
            .TeleportAt(145f, to: new Vector2(0f, 9f))
            .ShouldKill(ActionId.AkhMornsEdgeTanks, MainTank);

    // His swings draw the Akh Morn hits around his facing, so the tank taking enmity at the cast
    // (south, in the rear tower) mustn't turn him until the last hit.
    [Test]
    public void TheDragonKingHoldsHisFacingUntilAkhMornResolves()
        => Negative<DsrP7DragonKingScenario>(PhysRangedDps)
            .Overrides<DsrP7DragonKingStateOverrides>(Pinned)
            .At(DsrP7DragonKingScenario.AkhMornLastHit(1) - 0.1f, p =>
            {
                var thordan = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.DragonKingThordan);
                Assert.That(MathF.Abs(MathF.IEEERemainder(thordan.Rotation - MathF.PI, MathF.Tau)), Is.LessThan(0.05f));
            })
            .ShouldKillNoOneElse();

    // Each Edge is laid out around his facing at its cast start: the strat turns him north, south for Gigaflare.
    [TestCaseSource(nameof(Seeds))]
    public void TheTopEnmityTankHasHimFacedBeforeEachEdgeCast(int seed)
    {
        var casts = DsrP7DragonKingScenario.ExaflareCasts.Select(t => (t, MathF.PI))
            .Concat(DsrP7DragonKingScenario.AkhMornCasts.Select(t => (t, MathF.PI)))
            .Concat(DsrP7DragonKingScenario.GigaflareCasts.Select(t => (t, 0f)))
            .ToList();
        var off = new System.Collections.Generic.List<string>();
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, seed, new ScenarioRunOptions
        {
            Probe = p =>
            {
                foreach (var (at, heading) in casts)
                {
                    if (!p.Crossed(at - 0.05f)) continue;
                    var thordan = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.DragonKingThordan);
                    var error = MathF.Abs(MathF.IEEERemainder(thordan.Rotation - heading, MathF.Tau));
                    if (error > 0.05f) off.Add($"{at}: {thordan.Rotation:F3}");
                }
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(off, Is.Empty);
    }

    private static System.Collections.Generic.IEnumerable<int> Seeds() => Enumerable.Range(0, 8);

    // OCE and LPDU keep 3/3/2 on every Akh Morn: both tanks share the rear tower.
    [Test]
    public void OceAndLpduTanksShareTheRearTowerOnEveryAkhMorn([Values(1, 2)] int strat, [ValueSource(nameof(Seeds))] int seed)
    {
        var wrong = new System.Collections.Generic.List<string>();
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), strat, seed, new ScenarioRunOptions
        {
            Probe = p =>
            {
                for (var c = 0; c < DsrP7DragonKingScenario.AkhMornCasts.Length; c++)
                {
                    if (!p.Crossed(DsrP7DragonKingScenario.AkhMornLastHit(c) - 0.05f)) continue;
                    foreach (var tank in new[] { MainTank, OffTank })
                    {
                        var rear = p.Member(tank == MainTank ? OffTank : MainTank)!.Position;
                        if (Vector3.Distance(p.Member(tank)!.Position, rear) > 2f) wrong.Add($"Akh Morn {c}: tanks apart");
                    }
                    var inTanksTower = new[] { RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps }
                        .Count(r => Vector3.Distance(p.Member(r)!.Position, p.Member(MainTank)!.Position) < 4f);
                    if (inTanksTower > 0) wrong.Add($"Akh Morn {c}: {inTanksTower} non-tanks in the rear tower");
                }
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(wrong, Is.Empty);
    }


    // From the step back behind the last exaflare to the first Trinity hit.
    [Test]
    public void LpduTanksReachTheirTrinitySpotAtAJog()
    {
        var walk = DsrP7DragonKingScenario.TrinityHits[0] - DsrP7DragonKingScenario.ExaflareFirstHits[0] - DsrP7DragonKingAi.StepForwardDelay;
        foreach (var spot in new[] { DsrP7DragonKingAi.MainTankRearLeft, DsrP7DragonKingAi.OffTankRearRight })
            Assert.That(Vector2.Distance(DsrP7DragonKingAi.StepBackFromTheRearExaflare, spot) / walk, Is.LessThan(5.5f));
    }

    private static readonly Vector2 SecondAkhMornSideTower = new(7.8f, -4.5f);

    [Test]
    public void KitchenSinkingTheSideTowerWithoutMitigationKills()
        => Negative<DsrP7DragonKingScenario>(OffTank)
            .Overrides<DsrP7DragonKingStateOverrides>(Pinned)
            .WithMitigationChecks()
            .TeleportAt(141f, to: SecondAkhMornSideTower)
            .ShouldKill(ActionId.AkhMornsEdgeParty, OffTank);

    // Rampart and Damnation; standing on at the front right, the next death is the first Gigaflare.
    [Test]
    public void KitchenSinkingTheSideTowerOnMitigationLives()
        => Negative<DsrP7DragonKingScenario>(OffTank)
            .Overrides<DsrP7DragonKingStateOverrides>(Pinned)
            .WithMitigationChecks()
            .TeleportAt(141f, to: SecondAkhMornSideTower)
            .At(146f, p =>
            {
                p.Member(OffTank)!.AddStatus(1191, 20f);
                p.Member(OffTank)!.AddStatus(3832, 20f);
            })
            .TeleportAt(DsrP7DragonKingScenario.AkhMornLastHit(1) + 0.3f, to: new Vector2(7.8f, -7.8f))
            .ShouldKill(ActionId.GigaflaresEdgeSecond, OffTank);

    [Test]
    public void TheBotsClearWithTheOffTankInvulningFirst()
        => Negative<DsrP7DragonKingScenario>(PhysRangedDps)
            .Overrides<DsrP7DragonKingStateOverrides>(o => { Pinned(o); o.FirstInvulnTank = OffTank; })
            .ShouldKillNoOneElse();

    [Test]
    public void StandingInTheMiddleForGigaflareKills()
        => Negative<DsrP7DragonKingScenario>(CasterDps)
            .Overrides<DsrP7DragonKingStateOverrides>(Pinned)
            .TeleportAt(94.3f, to: Vector2.Zero)
            .ShouldKill(ActionId.GigaflaresEdgeFirst, CasterDps);

    [Test]
    public void ThordanSpeaksEachEdgeLineOnceOnItsFirstCast()
    {
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, 1, new ScenarioRunOptions { Overrides = o => Pinned((DsrP7DragonKingStateOverrides)o) });
        Assert.That(run.Passed, run.ToString);
        var talks = ((FakeBattleCharas)AsuMech.Core.Native.Interfaces.Natives.BattleCharas).Timeline.Rows.Where(r => r["kind"] == "battle_talk").ToList();
        Assert.Multiple(() =>
        {
            Assert.That(talks.Select(r => r["id"]), Is.EqualTo(new[] { BattleTalkId.PurgeTheTainted, BattleTalkId.ConsignTheWicked, BattleTalkId.ScorchTheEarth, BattleTalkId.YourTimeIsCome }.Select(id => id.ToString())));
            Assert.That(talks.Select(r => float.Parse(r["t"], System.Globalization.CultureInfo.InvariantCulture)),
                Is.EqualTo(new[] { DsrP7DragonKingScenario.ExaflareCasts[0], DsrP7DragonKingScenario.AkhMornCasts[0], DsrP7DragonKingScenario.GigaflareCasts[0], DsrP7DragonKingScenario.MornAfahsEdgeCast }).Within(0.05f));
            Assert.That(talks.Select(r => r["detail"]), Has.All.StartsWith($"speaker={BNpcNameId.DragonKingThordan} "));
        });
    }
}
