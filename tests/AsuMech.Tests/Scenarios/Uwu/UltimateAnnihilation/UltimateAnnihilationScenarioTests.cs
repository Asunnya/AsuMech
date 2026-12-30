using System.Collections.Generic;
using AsuMech.Core.Game.Party;
using System.Linq;
using System.Numerics;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Uwu.UltimateAnnihilation;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Uwu.UwuConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// With Ultima above 50%, another Eye + Radiant Plume round runs before Suppression.
public class UltimateAnnihilationScenarioTests
{
    [Test]
    public void LeavingTheEyeBeforeItResolvesDies()
        => Negative<UltimateAnnihilationScenario>(MeleeDpsA)
            .TeleportAt(65f, to: new Vector2(-10.5f, -10.5f))
            .ShouldKill(ActionId.EyeOfTheStorm, MeleeDpsA);

    [Test]
    public void StayingInTheStackDiesToARadiantPlume()
        => Negative<UltimateAnnihilationScenario>(CasterDps)
            .TeleportAt(66.6f, to: new Vector2(-6.5f, -6f))
            .ShouldKill(ActionId.RadiantPlumePuddle, CasterDps);

    [Test]
    public void StandingBehindTheMainTankDiesToDiffractiveLaser()
        => Negative<UltimateAnnihilationScenario>(RegenHealer)
            .TeleportAt(70.5f, to: new Vector2(0.5f, -10f))
            .ShouldKill(ActionId.DiffractiveLaser, RegenHealer);

    [Test]
    public void StandingBesideTheSearingWindHealerDiesToTheFirstPulse()
    {
        var run = ScenarioRun.Execute(typeof(UltimateAnnihilationScenario), 0, 1234, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            StopAt = 31f,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(29f, null)],
            Probe = probe =>
            {
                if (!probe.Crossed(29.1f)) return;
                var holder = probe.World.Party.ActiveMembers().First(m => m.HasStatus(StatusId.SearingWind));
                probe.Member(MeleeDpsA)!.SetPosition(holder.Position + new Vector3(2f, 0f, 0f));
            },
        });
        Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Is.EqualTo(new[] { (MeleeDpsA, ActionId.SearingWind) }));
    }

    [TestCase(true, 60f, 70f)]
    [TestCase(false, 80f, 90f)]
    public void SuppressionComesSoonerWhenUltimaIsPushedBelowHalf(bool pushed, float endsAfter, float endsBefore)
    {
        var run = ScenarioRun.Execute(typeof(UltimateAnnihilationScenario), 0, 99, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => ((UltimateAnnihilationStateOverrides)o).UltimaPushedBelowHalf = pushed,
        });
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(run.Elapsed, Is.InRange(endsAfter, endsBefore));
    }

    [TestCase(IfritCorner.SouthEast, 13.7f)]
    [TestCase(IfritCorner.SouthWest, -13.7f)]
    public void IfritAndTitanTakeOppositeSouthCorners(IfritCorner corner, float ifritX)
    {
        var (ifrit, titan) = PrimalsAfterTheWarp(1234, corner);
        Assert.That(ifrit, Is.EqualTo(new Vector2(ifritX, 13.7f)));
        Assert.That(titan, Is.EqualTo(new Vector2(-ifritX, 13.7f)));
    }

    [Test]
    public void IfritLandsInEitherSouthCornerAcrossPulls()
    {
        var corners = Enumerable.Range(0, 12).Select(seed => PrimalsAfterTheWarp(seed, IfritCorner.Random).Ifrit.X).Distinct();
        Assert.That(corners, Is.EquivalentTo(new[] { 13.7f, -13.7f }));
    }

    [TestCase(IfritCorner.SouthWest, 13.7f)]
    [TestCase(IfritCorner.SouthEast, -13.7f)]
    public void TitansLandslideRunsFromHisCornerTowardTheCentre(IfritCorner corner, float titanX)
    {
        var lines = new System.Collections.Generic.List<(Vector2 From, float Rotation)>();
        ScenarioRun.Execute(typeof(UltimateAnnihilationScenario), 0, 1234, new ScenarioRunOptions
        {
            StopAt = 31f,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((UltimateAnnihilationStateOverrides)o).IfritCorner = corner,
            Probe = probe =>
            {
                if (!probe.Crossed(30.5f)) return;
                lines.AddRange(probe.World.Children.OfType<SimEnemy>()
                    .Where(e => e.IsCasting && e.CastActionId == ActionId.LandslideLine)
                    .Select(e => (Flat(e.Position), e.Rotation)));
            },
        });

        Assert.That(lines, Is.Not.Empty);
        Assert.That(lines.Select(l => l.From).Distinct(), Is.EquivalentTo(new[] { new Vector2(titanX, 13.7f) }));
        Assert.That(lines.Any(l => MathF.Abs(float.Ieee754Remainder(l.Rotation - MathF.Atan2(-titanX, -13.7f), MathF.Tau)) < 0.05f));
    }

    [TestCase(IfritCorner.SouthWest, 5f)]
    [TestCase(IfritCorner.SouthEast, -5f)]
    public void IfritDashesFromHisCornerAcrossTheCentreWhoeverHowlTurnedHimTo(IfritCorner corner, float x)
        => Negative<UltimateAnnihilationScenario>(CasterDps)
            .Overrides<UltimateAnnihilationStateOverrides>(o => o.IfritCorner = corner)
            .TeleportAt(30.5f, to: new Vector2(x, -5f))
            .ShouldKill(ActionId.CrimsonCyclone, CasterDps);

    private static (Vector2 Ifrit, Vector2 Titan) PrimalsAfterTheWarp(int seed, IfritCorner corner)
    {
        Vector2 ifrit = default, titan = default;
        ScenarioRun.Execute(typeof(UltimateAnnihilationScenario), 0, seed, new ScenarioRunOptions
        {
            StopAt = 13f,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((UltimateAnnihilationStateOverrides)o).IfritCorner = corner,
            Probe = probe =>
            {
                if (!probe.Crossed(12.5f)) return;
                var enemies = probe.World.Children.OfType<SimEnemy>().ToList();
                ifrit = Flat(enemies.First(e => e.SpawnConfig.BNpcBaseId == BNpcBaseId.Ifrit).Position);
                titan = Flat(enemies.First(e => e.SpawnConfig.BNpcBaseId == BNpcBaseId.Titan).Position);
            },
        });
        return (ifrit, titan);
    }

    private static Vector2 Flat(Vector3 p) => new(MathF.Round(p.X, 1), MathF.Round(p.Z, 1));

    [Test]
    public void TheFirstTetherPlayerReturnsRoundTheWest([Range(0, 9)] int seed)
    {
        var sides = new List<float>();
        var run = ScenarioRun.Execute(typeof(UltimateAnnihilationScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = MainTank, WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Crossed(24.8f) || p.Crossed(27.5f)) sides.Add(p.Member(PhysRangedDps)!.Position.X);
            },
        });
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(sides, Has.Count.EqualTo(2).And.All.LessThan(-4f));
    }

    [TestCase(0, 2, OffTank)]
    [TestCase(1, 3, MainTank)]
    [TestCase(2, 1, MainTank)]
    public void TheFirstTwoOrbsAreSoakedByTheStratsNumberAndTheLastTwoByOneTank(int strat, int firstSoakers, PartyRole lastSoaker)
    {
        foreach (var seed in Enumerable.Range(0, 10))
        {
            var soakers = new List<PartyRole[]>();
            var unpopped = 0;
            var run = ScenarioRun.Execute(typeof(UltimateAnnihilationScenario), strat, seed, new ScenarioRunOptions
            {
                StopAt = 45f,
                Probe = probe =>
                {
                    var now = ((UltimateAnnihilationScenario)probe.Game.ActiveScenario!).LastState!.UnpoppedOrbs;
                    // The soaking tank is already waiting on the last one: it pops the frame it appears.
                    if (now < unpopped || probe.Crossed(39f))
                        soakers.Add(probe.World.Party.ActiveMembers().Where(m => Vector3.Distance(m.Position, new Vector3(2f, 0f, -4f)) <= 6f)
                            .Select(m => ((ISimPartyMember)m).Role).Order().ToArray());
                    unpopped = now;
                },
            });
            Assert.That(run.Deaths, Is.Empty);
            var together = new[] { MainTank, OffTank, MeleeDpsA }.Take(firstSoakers).Order().ToArray();
            Assert.That(soakers, Is.EqualTo(new[] { together, together, [lastSoaker], [lastSoaker] }), $"seed {seed}");
        }
    }

    [Test]
    public void KrOffTankWhoStaysOnTheOrbsIsHitWithTheMainTankAndStillLives()
    {
        var hit = false;
        ScenarioRun.Execute(typeof(UltimateAnnihilationScenario), 2, 4, new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            StopAt = 30f,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(23f, new Vector2(2.6f, -4.4f))],
            Probe = probe => hit |= probe.Time > 23.2f && probe.Member(OffTank)!.Health < probe.Member(OffTank)!.MaxHealth,
        });
        Assert.That(hit, Is.True);
    }
}
