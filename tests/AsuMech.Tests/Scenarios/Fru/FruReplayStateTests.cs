using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru.P1Fatebreaker;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using AsuMech.Scenarios.Fru.P5Pandora;

namespace AsuMech.Tests;

// A bot peer rebuilds the host's roll from its replay message; one no roll could have dealt is
// refused rather than played.
public class FruReplayStateTests
{
    private static readonly PartyRole[] Roles = Enum.GetValues<PartyRole>();

    [Test]
    public void ARollTheHostCouldHaveDealtIsRebuilt()
    {
        Assert.Multiple(() =>
        {
            Assert.That(FruP2UsurperOfFrostState.DiamondDustRolls.FromNetworkReplay(3, true, false, 7, true, 0), Is.Not.Null);
            Assert.That(FruP2UsurperOfFrostState.LightRampantRolls.FromNetworkReplay(Roles, true, false)?.Slot(7), Is.EqualTo(Roles[7]));
            Assert.That(FruP3OracleOfDarknessState.ApocalypseRolls.FromNetworkReplay([3, 0, 1, 2, 0, 1, 2, 3], 2, true)?.WaterDuration(PartyRole.MainTank), Is.EqualTo(3));
            Assert.That(FruP3OracleOfDarknessState.UltimateRelativityRolls.FromNetworkReplay(
                [RelativityDebuff.LongSupport, RelativityDebuff.ShortSupport, RelativityDebuff.MediumSupport, RelativityDebuff.LongSupport,
                 RelativityDebuff.ShortDps, RelativityDebuff.LongDps, RelativityDebuff.MediumDps, RelativityDebuff.ShortDps], true, 5, 200)?
                .Debuff(PartyRole.MainTank), Is.EqualTo(RelativityDebuff.LongSupport));
            Assert.That(FruP4UsurperAndOracleState.CrystallizeTimeRolls.FromNetworkReplay(
                [CrystallizeDebuff.BlueWater, CrystallizeDebuff.RedAero, CrystallizeDebuff.RedIce, CrystallizeDebuff.BlueIce,
                 CrystallizeDebuff.RedAero, CrystallizeDebuff.BlueEruption, CrystallizeDebuff.RedIce, CrystallizeDebuff.BlueDarkness],
                true, CrystallizeCorner.SE)?.Debuff(PartyRole.MainTank), Is.EqualTo(CrystallizeDebuff.BlueWater));
            Assert.That(FruP4UsurperAndOracleState.DarklitDragonsongRolls.FromNetworkReplay(Roles, 1, 2, true, PartyRole.OffTank)?.SomberTank, Is.EqualTo(PartyRole.OffTank));
            Assert.That(FruP4UsurperAndOracleState.DarklitDragonsongRolls.FromNetworkReplay(Roles, 1, 2, true, PartyRole.OffTank, lightPartyAkhMorn: true)?.LightPartyAkhMorn, Is.True);
            Assert.That(FruP4UsurperAndOracleState.DarklitDragonsongRolls.FromNetworkReplay(Roles, 1, 2, true, PartyRole.OffTank, usurperNorth: true)?.UsurperNorth, Is.True);
            Assert.That(FruP5PandoraState.FulgentBladeRolls.FromNetworkReplay(0, 3, 1, true), Is.Not.Null);
            Assert.That(FruP5PandoraState.ParadiseRegainedRolls.FromNetworkReplay(0, 2, true), Is.Not.Null);
            Assert.That(FruP1FatebreakerState.UtopianSkyRolls.FromNetworkReplay(true, false, 1, [4, 2, 7])?.ActiveImages, Is.EqualTo(new[] { 4, 2, 7 }));
            Assert.That(FruP1FatebreakerState.TurnOfTheHeavensRolls.FromNetworkReplay(true, true, false, [Roles[6], Roles[1]])?.SmallHalosWest, Is.True);
            Assert.That(FruP1FatebreakerState.FallOfFaithRolls.FromNetworkReplay(Roles[4..], [true, false, false, true], true, false, [1, 3, 2])?.FaithIndex(Roles[5]), Is.EqualTo(1));
            Assert.That(FruP2UsurperOfFrostState.MirrorMirrorRolls.FromNetworkReplay(0, 7, PartyRole.CasterDps, true)?.RedOctants, Is.EqualTo(new[] { 7, 1 }));
            Assert.That(FruP2UsurperOfFrostState.IceVeilRolls.FromNetworkReplay([2, 0, 3, 1])?.LightFallsAt(1), Is.EqualTo(FruP2UsurperOfFrostState.IceVeilRolls.LastLightFallsAt));
        });
    }

    [Test]
    public void ARollNoDealCouldGiveIsRefused()
    {
        Assert.Multiple(() =>
        {
            Assert.That(FruP2UsurperOfFrostState.DiamondDustRolls.FromNetworkReplay(4, true, false, 7, true, 0), Is.Null, "a fifth icicle");
            Assert.That(FruP2UsurperOfFrostState.LightRampantRolls.FromNetworkReplay([.. Roles[..7], Roles[0]], true, false), Is.Null, "a seat twice");
            Assert.That(FruP2UsurperOfFrostState.LightRampantRolls.FromNetworkReplay(null, true, false), Is.Null, "no slots");
            Assert.That(FruP3OracleOfDarknessState.ApocalypseRolls.FromNetworkReplay([3, 3, 1, 2, 0, 1, 2, 3], 2, true), Is.Null, "three long waters");
            Assert.That(FruP3OracleOfDarknessState.UltimateRelativityRolls.FromNetworkReplay(
                [RelativityDebuff.LongDps, RelativityDebuff.ShortSupport, RelativityDebuff.MediumSupport, RelativityDebuff.LongSupport,
                 RelativityDebuff.ShortDps, RelativityDebuff.LongSupport, RelativityDebuff.MediumDps, RelativityDebuff.ShortDps], true, 5, 200),
                Is.Null, "a dps debuff on a support");
            Assert.That(FruP4UsurperAndOracleState.CrystallizeTimeRolls.FromNetworkReplay(
                [CrystallizeDebuff.RedAero, CrystallizeDebuff.RedAero, CrystallizeDebuff.RedAero, CrystallizeDebuff.BlueIce,
                 CrystallizeDebuff.RedIce, CrystallizeDebuff.BlueEruption, CrystallizeDebuff.RedIce, CrystallizeDebuff.BlueDarkness],
                true, CrystallizeCorner.SE), Is.Null, "three red aeros");
            Assert.That(FruP4UsurperAndOracleState.DarklitDragonsongRolls.FromNetworkReplay(Roles, 1, 2, true, PartyRole.CasterDps), Is.Null, "a dps baiting Somber Dance");
            Assert.That(FruP5PandoraState.FulgentBladeRolls.FromNetworkReplay(0, 4, 1, true), Is.Null, "a fifth pocket");
            Assert.That(FruP5PandoraState.ParadiseRegainedRolls.FromNetworkReplay(0, 3, true), Is.Null, "a fourth rotation");
            Assert.That(FruP1FatebreakerState.UtopianSkyRolls.FromNetworkReplay(true, false, 1, [4, 1, 7]), Is.Null, "an image on the safe axis");
            Assert.That(FruP1FatebreakerState.UtopianSkyRolls.FromNetworkReplay(true, false, 1, [4, 2, -1]), Is.Null, "an image off the clock");
            Assert.That(FruP1FatebreakerState.UtopianSkyRolls.FromNetworkReplay(true, false, 1, null), Is.Null, "no images");
            Assert.That(FruP1FatebreakerState.TurnOfTheHeavensRolls.FromNetworkReplay(true, true, false, [Roles[1], Roles[1]]), Is.Null, "both tethers on one seat");
            Assert.That(FruP1FatebreakerState.FallOfFaithRolls.FromNetworkReplay([Roles[0], .. Roles[..3]], [true, false, false, true], true, false, [1, 3, 2]), Is.Null, "a seat tethered twice");
            Assert.That(FruP1FatebreakerState.FallOfFaithRolls.FromNetworkReplay(Roles[4..], [true, false, false], true, false, [1, 3, 2]), Is.Null, "a tether without its element");
            Assert.That(FruP1FatebreakerState.FallOfFaithRolls.FromNetworkReplay(Roles[4..], [true, false, false, true], true, false, [3, 3, 0]), Is.Null, "towers no split gives");
            Assert.That(FruP2UsurperOfFrostState.MirrorMirrorRolls.FromNetworkReplay(1, 7, PartyRole.CasterDps, true), Is.Null, "a red mirror on the blue one");
            Assert.That(FruP2UsurperOfFrostState.MirrorMirrorRolls.FromNetworkReplay(0, 7, (PartyRole)8, true), Is.Null, "a ninth seat");
            Assert.That(FruP2UsurperOfFrostState.IceVeilRolls.FromNetworkReplay([2, 0, 3, 3]), Is.Null, "a light falling twice");
        });
    }
}
