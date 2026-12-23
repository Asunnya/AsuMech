using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru.IntermissionIceVeil;
using AsuMech.Scenarios.Fru.P1FallOfFaith;
using AsuMech.Scenarios.Fru.P1TurnOfTheHeavens;
using AsuMech.Scenarios.Fru.P1UtopianSky;
using AsuMech.Scenarios.Fru.P2DiamondDust;
using AsuMech.Scenarios.Fru.P2LightRampant;
using AsuMech.Scenarios.Fru.P2MirrorMirror;
using AsuMech.Scenarios.Fru.P3Apocalypse;
using AsuMech.Scenarios.Fru.P3UltimateRelativity;
using AsuMech.Scenarios.Fru.P4CrystallizeTime;
using AsuMech.Scenarios.Fru.P4DarklitDragonsong;
using AsuMech.Scenarios.Fru.P5FulgentBlade;
using AsuMech.Scenarios.Fru.P5PandorasBox;
using AsuMech.Scenarios.Fru.P5ParadiseRegained;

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
            Assert.That(FruP2DiamondDustState.FromNetworkReplay(3, true, false, 7, true, 0), Is.Not.Null);
            Assert.That(FruP2LightRampantState.FromNetworkReplay(Roles, true, false)?.Slot(7), Is.EqualTo(Roles[7]));
            Assert.That(FruP3ApocalypseState.FromNetworkReplay([3, 0, 1, 2, 0, 1, 2, 3], 2, true)?.WaterDuration(PartyRole.MainTank), Is.EqualTo(3));
            Assert.That(FruP3UltimateRelativityState.FromNetworkReplay(
                [RelativityDebuff.LongSupport, RelativityDebuff.ShortSupport, RelativityDebuff.MediumSupport, RelativityDebuff.LongSupport,
                 RelativityDebuff.ShortDps, RelativityDebuff.LongDps, RelativityDebuff.MediumDps, RelativityDebuff.ShortDps], true, 5, 200)?
                .Debuff(PartyRole.MainTank), Is.EqualTo(RelativityDebuff.LongSupport));
            Assert.That(FruP4CrystallizeTimeState.FromNetworkReplay(
                [CrystallizeDebuff.BlueWater, CrystallizeDebuff.RedAero, CrystallizeDebuff.RedIce, CrystallizeDebuff.BlueIce,
                 CrystallizeDebuff.RedAero, CrystallizeDebuff.BlueEruption, CrystallizeDebuff.RedIce, CrystallizeDebuff.BlueDarkness],
                true, CrystallizeCorner.SE)?.Debuff(PartyRole.MainTank), Is.EqualTo(CrystallizeDebuff.BlueWater));
            Assert.That(FruP4DarklitDragonsongState.FromNetworkReplay(Roles, 1, 2, true, PartyRole.OffTank)?.SomberTank, Is.EqualTo(PartyRole.OffTank));
            Assert.That(FruP5FulgentBladeState.FromNetworkReplay(3, 1, true), Is.Not.Null);
            Assert.That(FruP5ParadiseRegainedState.FromNetworkReplay(2, true, 37.06f), Is.Not.Null);
            Assert.That(FruP1UtopianSkyState.FromNetworkReplay(true, false, 1, [4, 2, 7])?.ActiveImages, Is.EqualTo(new[] { 4, 2, 7 }));
            Assert.That(FruP1TurnOfTheHeavensState.FromNetworkReplay(true, true, false, [Roles[6], Roles[1]])?.SmallHalosWest, Is.True);
            Assert.That(FruP1FallOfFaithState.FromNetworkReplay(Roles[4..], [true, false, false, true], true, false, [1, 3, 2])?.FaithIndex(Roles[5]), Is.EqualTo(1));
            Assert.That(FruP2MirrorMirrorState.FromNetworkReplay(0, 7, PartyRole.CasterDps, true)?.RedOctants, Is.EqualTo(new[] { 7, 1 }));
            Assert.That(FruIceVeilState.FromNetworkReplay([2, 0, 3, 1])?.LightFallsAt(1), Is.EqualTo(FruIceVeilState.LastLightFallsAt));
            Assert.That(FruP5PandorasBoxState.FromNetworkReplay(PartyRole.OffTank)?.LimitBreakTank, Is.EqualTo(PartyRole.OffTank));
        });
    }

    [Test]
    public void ARollNoDealCouldGiveIsRefused()
    {
        Assert.Multiple(() =>
        {
            Assert.That(FruP2DiamondDustState.FromNetworkReplay(4, true, false, 7, true, 0), Is.Null, "a fifth icicle");
            Assert.That(FruP2LightRampantState.FromNetworkReplay([.. Roles[..7], Roles[0]], true, false), Is.Null, "a seat twice");
            Assert.That(FruP2LightRampantState.FromNetworkReplay(null, true, false), Is.Null, "no slots");
            Assert.That(FruP3ApocalypseState.FromNetworkReplay([3, 3, 1, 2, 0, 1, 2, 3], 2, true), Is.Null, "three long waters");
            Assert.That(FruP3UltimateRelativityState.FromNetworkReplay(
                [RelativityDebuff.LongDps, RelativityDebuff.ShortSupport, RelativityDebuff.MediumSupport, RelativityDebuff.LongSupport,
                 RelativityDebuff.ShortDps, RelativityDebuff.LongSupport, RelativityDebuff.MediumDps, RelativityDebuff.ShortDps], true, 5, 200),
                Is.Null, "a dps debuff on a support");
            Assert.That(FruP4CrystallizeTimeState.FromNetworkReplay(
                [CrystallizeDebuff.RedAero, CrystallizeDebuff.RedAero, CrystallizeDebuff.RedAero, CrystallizeDebuff.BlueIce,
                 CrystallizeDebuff.RedIce, CrystallizeDebuff.BlueEruption, CrystallizeDebuff.RedIce, CrystallizeDebuff.BlueDarkness],
                true, CrystallizeCorner.SE), Is.Null, "three red aeros");
            Assert.That(FruP4DarklitDragonsongState.FromNetworkReplay(Roles, 1, 2, true, PartyRole.CasterDps), Is.Null, "a dps baiting Somber Dance");
            Assert.That(FruP5FulgentBladeState.FromNetworkReplay(4, 1, true), Is.Null, "a fifth pocket");
            Assert.That(FruP5ParadiseRegainedState.FromNetworkReplay(3, true, 37.06f), Is.Null, "a fourth rotation");
            Assert.That(FruP1UtopianSkyState.FromNetworkReplay(true, false, 1, [4, 1, 7]), Is.Null, "an image on the safe axis");
            Assert.That(FruP1UtopianSkyState.FromNetworkReplay(true, false, 1, [4, 2, -1]), Is.Null, "an image off the clock");
            Assert.That(FruP1UtopianSkyState.FromNetworkReplay(true, false, 1, null), Is.Null, "no images");
            Assert.That(FruP1TurnOfTheHeavensState.FromNetworkReplay(true, true, false, [Roles[1], Roles[1]]), Is.Null, "both tethers on one seat");
            Assert.That(FruP1FallOfFaithState.FromNetworkReplay([Roles[0], .. Roles[..3]], [true, false, false, true], true, false, [1, 3, 2]), Is.Null, "a seat tethered twice");
            Assert.That(FruP1FallOfFaithState.FromNetworkReplay(Roles[4..], [true, false, false], true, false, [1, 3, 2]), Is.Null, "a tether without its element");
            Assert.That(FruP1FallOfFaithState.FromNetworkReplay(Roles[4..], [true, false, false, true], true, false, [3, 3, 0]), Is.Null, "towers no split gives");
            Assert.That(FruP2MirrorMirrorState.FromNetworkReplay(1, 7, PartyRole.CasterDps, true), Is.Null, "a red mirror on the blue one");
            Assert.That(FruP2MirrorMirrorState.FromNetworkReplay(0, 7, (PartyRole)8, true), Is.Null, "a ninth seat");
            Assert.That(FruIceVeilState.FromNetworkReplay([2, 0, 3, 3]), Is.Null, "a light falling twice");
            Assert.That(FruP5PandorasBoxState.FromNetworkReplay(PartyRole.RegenHealer), Is.Null, "a healer's tank limit break");
        });
    }
}
