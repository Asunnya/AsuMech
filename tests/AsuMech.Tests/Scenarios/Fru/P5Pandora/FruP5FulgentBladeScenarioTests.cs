using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru.P5Pandora;
using static AsuMech.Tests.FruP5Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Pinned: the pocket south, unturned and unmirrored, every cardinal dark strip rolling inward; each
// Akh Morn picks the furthest to its side.
// Times below count from FulgentBladeClock.
//
//   18.28 the first seams fire: light from (0,17) southward over z 17-22, dark northward over z 12-17,
//         and a diagonal pair from (10.6,10.6). Each strip is 5y deep and rolls on 5y every ~2.05s:
//         20.67 dark from (0,12) over z 7-12, the diagonal light from (7.1,7.1) towards the NW.
//   34.47 Akh Morn (4y, 4 to share) on the east group OT SH M2 C at (4.2,6) and the west group R MT RH M1
//         at (-4.3,6.1), each picked at 34.05 by bearing from Pandora.
public class FruP5FulgentBladeScenarioTests
{
    private static NegativeRun<FruP5PandoraScenario> FulgentBlade(PartyRole player)
        => Negative<FruP5PandoraScenario>(player)
            .Overrides<FruP5PandoraStateOverrides>(o =>
            {
                TabFulgentBlade(o);
                o.PositionIndex = 0;
                o.RotationIndex = 0;
                o.Mirrored = false;
                o.CardinalDarkInward = [true, true, true];
                o.AkhMornLeftPick = 0;
                o.AkhMornRightPick = 0;
            });

    [TestCase(FulgentBladeClock + 18f, -3f, 18.5f, ActionId.PathOfLightFirst)]
    [TestCase(FulgentBladeClock + 18f, -3f, 14.5f, ActionId.PathOfDarknessFirst)]
    [TestCase(FulgentBladeClock + 20.5f, 5f, 5f, ActionId.PathOfLightRest)]
    [TestCase(FulgentBladeClock + 20.5f, -3f, 9.5f, ActionId.PathOfDarknessRest)]
    public void StandingInExalineDies(float at, float x, float z, uint strip)
        => FulgentBlade(MainTank)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(strip, MainTank);

    // Each stack's target is whoever stands furthest round to that side, which a fraction of a yalm
    // decides within a group; SH is never the east one's.
    [Test]
    public void AkhMornShortABodyKillsStackers()
        => FulgentBlade(ShieldHealer)
            .TeleportAt(FulgentBladeClock + 34f, to: new(0, 15))
            .ShouldKill(ActionId.AkhMornPandoraLeft, OffTank, MeleeDpsB, CasterDps);

    // Out west, R is sure to be picked at 34.05, then carries that stack into the east one.
    [Test]
    public void AkhMornStacksOverlappingKillEveryoneInBoth()
        => FulgentBlade(PhysRangedDps)
            .TeleportAt(FulgentBladeClock + 33.9f, to: new(-7, 2))
            .TeleportAt(FulgentBladeClock + 34.3f, to: new(3.5f, 6))
            .ShouldKill(ActionId.AkhMornPandoraRight, PhysRangedDps, OffTank, ShieldHealer, MeleeDpsB, CasterDps);
}

// The later passes run the same exalines and Akh Morn on the same clock.
public class FruP5FulgentBladeRepeatsScenarioTests
{
    private static void Pin(FruP5PandoraStateOverrides o)
    {
        o.PositionIndex = 0;
        o.RotationIndex = 0;
        o.Mirrored = false;
        o.CardinalDarkInward = [true, true, true];
        o.AkhMornLeftPick = 0;
        o.AkhMornRightPick = 0;
    }

    [Test]
    public void SecondPassExalineKills()
        => Negative<FruP5PandoraScenario>(MainTank)
            .Overrides<FruP5PandoraStateOverrides>(o => Pin(TabFulgentBlade2(o)))
            .TeleportAt(FulgentBlade2Clock + 18f, to: new(-3f, 18.5f))
            .ShouldKill(ActionId.PathOfLightFirst, MainTank);

    [Test]
    public void ThirdPassAkhMornShortABodyKillsStackers()
        => Negative<FruP5PandoraScenario>(ShieldHealer)
            .Overrides<FruP5PandoraStateOverrides>(o => Pin(TabFulgentBlade3(o)))
            .TeleportAt(FulgentBlade3Clock + 34f, to: new(0, 15))
            .ShouldKill(ActionId.AkhMornPandoraLeft, OffTank, MeleeDpsB, CasterDps);
}
