using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P5Pandora;
using static AsuMech.Tests.FruP5Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Pinned: towers unturned with the east one second, dark wing first.
// Times below count from ParadiseClock up to the last tower, and from ParadiseLinesClock for the Cruel Paths.
//
//   15.72 tower (0,7): RH (-0.65,7) + SH (0.65,7); dark cleave (120° towards (-0.87,-0.5)) on MT (-6,-3.5).
//   16.52 dark buster on the nearest: OT at (0,1).
//   19.22 tower (6.1,-3.5): M2 + C; 19.42 light cleave (towards (-0.87,0.5)) on OT (-6.1,3.5).
//   20.22 light buster on the farthest: MT at (0,-14). 22.72 tower (-6.1,-3.5): M1 + R.
//   37.13 Cruel Paths from (0,0), 6y wide: light at MT (-4,4) with RH M1 R at (-6,6), dark at OT (4,4)
//         with SH M2 C at (6,6). MT keeps Light Resistance Down for the next round.
//   39.52 their echo where they went. 41.73 light at M1 (-4,4) with OT RH R, dark at M2 (4,4) with MT SH C.
public class FruP5ParadiseRegainedScenarioTests
{
    private static NegativeRun<FruP5PandoraScenario> Paradise(PartyRole player)
        => Negative<FruP5PandoraScenario>(player)
            .Overrides<FruP5PandoraStateOverrides>(o =>
            {
                TabParadiseRegained(o);
                o.Rotation = 0;
                o.EastSecond = true;
                o.DarkFirst = true;
            });

    [TestCase(ShieldHealer, ParadiseClock + 15.5f, 3f, 12f)]
    [TestCase(CasterDps, ParadiseClock + 19f, 6f, -10f)]
    [TestCase(PhysRangedDps, ParadiseClock + 22.5f, -6f, -10f)]
    public void TowerSoakedAloneWipes(PartyRole leaver, float at, float x, float z)
        => Paradise(leaver)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(ActionId.ParadiseTowerFailure, PerRole.All);

    [Test]
    public void SoakingTwoTowersDies()
        => Paradise(RegenHealer)
            .TeleportAt(ParadiseClock + 19f, to: new(6.1f, -3.5f))
            .ShouldKill(ActionId.ParadiseTowerExplosion, RegenHealer);

    [TestCase(ParadiseClock + 15.5f, -7f, -4f, ActionId.WingsCleaveDark)]
    [TestCase(ParadiseClock + 19.2f, -7f, 4f, ActionId.WingsCleaveLight)]
    public void NonTankInWingCleaveDies(float at, float x, float z, uint cleave)
        => Paradise(MeleeDpsA)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(cleave, MeleeDpsA);

    [Test]
    public void SameTankTakingBothCleavesDies()
        => Paradise(MainTank)
            .TeleportAt(ParadiseClock + 19.2f, to: new(-7, 4))
            .ShouldKill(ActionId.WingsCleaveLight, MainTank);

    [TestCase(ParadiseClock + 16.3f, 0.3f, 0.3f, ActionId.WingsBusterDark)]
    [TestCase(ParadiseClock + 20f, 0f, -18f, ActionId.WingsBusterLight)]
    public void NonTankTakingWingBusterDies(float at, float x, float z, uint buster)
        => Paradise(MeleeDpsA)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(buster, MeleeDpsA);

    [Test]
    public void CruelPathShortABodyKillsStackers()
        => Paradise(PhysRangedDps)
            .TeleportAt(ParadiseLinesClock + 36.9f, to: new(-8, 0))
            .ShouldKill(ActionId.CruelPathOfLight, MainTank, RegenHealer, MeleeDpsA);

    // MT leaving the dark line also leaves it a body short.
    [Test]
    public void FrontBaitTwiceSameColourDies()
        => Paradise(MainTank)
            .TeleportAt(ParadiseLinesClock + 41.6f, to: new(-6, 6))
            .ShouldKill(ActionId.CruelPathOfLight, MainTank)
            .ShouldKill(ActionId.CruelPathOfDarkness, MeleeDpsB, ShieldHealer, CasterDps);

    // After the lines are aimed, RH stands where they cross and counts towards both.
    [Test]
    public void InBothLinesDies()
        => Paradise(RegenHealer)
            .TeleportAt(ParadiseLinesClock + 37f, to: new(0, 1))
            .ShouldKill(ActionId.CruelPathOfDarkness, RegenHealer);

    [Test]
    public void StandingInEchoDies()
        => Paradise(RegenHealer)
            .TeleportAt(ParadiseLinesClock + 39.3f, to: new(-6, 6))
            .ShouldKill(ActionId.CruelPathOfLightEcho, RegenHealer);
}

// The second pass: the same towers and wings, then Polarizing Strikes 5.47s sooner, its first lines at 31.59.
public class FruP5ParadiseRegained2ScenarioTests
{
    private static NegativeRun<FruP5PandoraScenario> Paradise(PartyRole player)
        => Negative<FruP5PandoraScenario>(player)
            .Overrides<FruP5PandoraStateOverrides>(o =>
            {
                TabParadiseRegained2(o);
                o.Rotation = 0;
                o.EastSecond = true;
                o.DarkFirst = true;
            });

    [Test]
    public void TowerSoakedAloneWipes()
        => Paradise(PhysRangedDps)
            .TeleportAt(Paradise2Clock + 22.5f, to: new(-6f, -10f))
            .ShouldKill(ActionId.ParadiseTowerFailure, PerRole.All);

    [Test]
    public void CruelPathShortABodyKillsStackers()
        => Paradise(PhysRangedDps)
            .TeleportAt(Paradise2LinesClock + 31.4f, to: new(-8, 0))
            .ShouldKill(ActionId.CruelPathOfLight, MainTank, RegenHealer, MeleeDpsA);

    [Test]
    public void StandingInEchoDies()
        => Paradise(RegenHealer)
            .TeleportAt(Paradise2LinesClock + 33.8f, to: new(-6, 6))
            .ShouldKill(ActionId.CruelPathOfLightEcho, RegenHealer);

    [Test]
    public void PolarizingStrikesComesSoonerOnTheSecondPassAndRunsTheSame()
    {
        var overrides = new FruP5PandoraStateOverrides();
        var first = new FruP5PandoraState.ParadiseRegainedRolls(new Rng(1), overrides, 0);
        var second = new FruP5PandoraState.ParadiseRegainedRolls(new Rng(1), overrides, 1);
        Assert.Multiple(() =>
        {
            Assert.That(first.PolarizingStrikesAt - first.CastAt, Is.EqualTo(29.03f).Within(0.01f));
            Assert.That(second.PolarizingStrikesAt - second.CastAt, Is.EqualTo(23.69f).Within(0.01f));
            Assert.That(second.EchoAt(3) - second.LinesAt(0), Is.EqualTo(first.EchoAt(3) - first.LinesAt(0)).Within(0.001f));
        });
    }
}
