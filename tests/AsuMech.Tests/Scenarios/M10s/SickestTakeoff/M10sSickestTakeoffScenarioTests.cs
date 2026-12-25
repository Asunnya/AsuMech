using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.M10s.SickestTakeoff;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.M10s.M10sConstants;
using static AsuMech.Tests.NegativeRun;
using Scenario = AsuMech.Scenarios.M10s.SickestTakeoff.M10sSickestTakeoffScenario;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
public class M10sSickestTakeoffScenarioTests
{
    // The wave rises at the south wall and carries everyone north; Deep Blue surfs the west lane.
    // Light party one stacks in the east lane (x 13), two in the middle (x 0).
    private static void Pinned(M10sSickestTakeoffStateOverrides o)
    {
        o.WaveFrom = 2;
        o.Lane = -1;
        o.EightOrbs = false;
        o.DoubleDip = false;
        o.Facing = 0;
    }

    [Test]
    public void StandingInDeepBluesLaneKills()
        => Negative<Scenario>(CasterDps)
            .Overrides<M10sSickestTakeoffStateOverrides>(Pinned)
            .TeleportAt(30.5f, to: new Vector2(-15f, 5f))
            .ShouldKill(ActionId.SickestTakeoffLane, CasterDps);

    [Test]
    public void TheWaveCarriesThePartyAndALoneHealerDiesToTheStack()
        => Negative<Scenario>(RegenHealer)
            .Overrides<M10sSickestTakeoffStateOverrides>(Pinned)
            .At(32.6f, p =>
            {
                Assert.That(p.Member(MainTank)!.Position.Z, Is.InRange(-4.5f, -1.5f));
                Assert.That(p.Member(MainTank)!.Position.X, Is.InRange(11.5f, 14.5f));
            })
            .TeleportAt(33f, to: new Vector2(6.5f, -12f))
            .ShouldKill(ActionId.AwesomeSlab, RegenHealer);

    [Test]
    public void OverlappingSpreadsKillBoth()
        => Negative<Scenario>(CasterDps)
            .Overrides<M10sSickestTakeoffStateOverrides>(o => { Pinned(o); o.EightOrbs = true; })
            .TeleportAt(33.2f, to: new Vector2(16f, 0f))
            .ShouldKill(ActionId.AwesomeSplash, CasterDps, PhysRangedDps);

    [Test]
    public void SharingAProteanKillsBoth()
        => Negative<Scenario>(CasterDps)
            .Overrides<M10sSickestTakeoffStateOverrides>(Pinned)
            .TeleportAt(41.27f, to: new Vector2(2.83f, 2.83f))
            .ShouldKill(ActionId.ReverseAlleyOopFirst, CasterDps, MeleeDpsB);

    [Test]
    public void StayingForDoubleDipLeavesDamageDownAndAFarNonTankDiesToDeepImpact()
        => Negative<Scenario>(CasterDps)
            .Overrides<M10sSickestTakeoffStateOverrides>(o => { Pinned(o); o.DoubleDip = true; })
            .FreezeAt(40.97f)
            .At(45.17f, p => Assert.That(p.Member(CasterDps)!.HasStatus(StatusId.DamageDown), Is.True))
            .At(45.17f, p => Assert.That(p.Member(MeleeDpsB)!.HasStatus(StatusId.DamageDown), Is.False))
            .TeleportAt(45.97f, to: new Vector2(0f, 15f))
            .ShouldKill(ActionId.DeepImpactHit, CasterDps);

    // North, east, south, west: the clock turns with Deep Blue, and the tank baits Deep Impact in front of it.
    [TestCase(0, 0f, -1f)]
    [TestCase(1, 1f, 0f)]
    [TestCase(2, 0f, 1f)]
    [TestCase(3, -1f, 0f)]
    public void TheClockTurnsWithDeepBlue(int facing, float x, float z)
    {
        var front = new Vector2(x, z);
        var right = new Vector2(-z, x);
        var run = ScenarioRun.Execute(typeof(Scenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => ((M10sSickestTakeoffStateOverrides)o).Facing = facing,
            Probe = p =>
            {
                if (p.Crossed(Scenario.FirstConesAt - 0.1f))
                    Assert.Multiple(() =>
                    {
                        ExpectNear(p, MainTank, front * 4f);
                        ExpectNear(p, OffTank, front * -4f);
                        ExpectNear(p, RegenHealer, right * -4f);
                        ExpectNear(p, ShieldHealer, right * 4f);
                    });
                if (p.Crossed(Scenario.DeepImpactHitAt - 0.1f)) ExpectNear(p, MainTank, front * 12f);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
    }

    private static void ExpectNear(ScenarioProbe p, PartyRole role, Vector2 spot)
    {
        var at = p.Member(role)!.Position;
        Assert.That(Vector2.Distance(new Vector2(at.X, at.Z), spot), Is.LessThan(0.6f), $"{role}");
    }
}
