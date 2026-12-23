using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Uwu.P1Garuda;
using AsuMech.Scenarios.Uwu.P2Ifrit;
using AsuMech.Scenarios.Uwu.P3Titan;
using AsuMech.Scenarios.Uwu.PrimalRoulette;
using AsuMech.Scenarios.Uwu.UltimateAnnihilation;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// As UmadReplayStateTests.
public class UwuReplayStateTests
{
    private static readonly PartyRole[] Gaols = [OffTank, RegenHealer, CasterDps];

    [Test]
    public void ARollTheHostCouldHaveDealtIsRebuilt()
    {
        Assert.Multiple(() =>
        {
            for (var cardinal = 0; cardinal < 4; cardinal++)
            {
                var garuda = UwuP1GarudaState.FromNetworkReplay(cardinal, (cardinal + 1) % 4, ShieldHealer)!;
                Assert.That(UwuP1GarudaState.CardinalOf(garuda.SuparnaSongSpot), Is.EqualTo(cardinal), "Suparna's cardinal");
                var ifrit = UwuP2IfritState.FromNetworkReplay(cardinal, cardinal, RegenHealer, RegenHealer)!;
                Assert.That(UwuP2IfritState.CardinalOf(ifrit.OpenerSafeSpot), Is.EqualTo(cardinal), "Ifrit's safe cardinal");
                Assert.That(UwuP2IfritState.CardinalOf(ifrit.NailBearing), Is.EqualTo(cardinal), "the first nail's cardinal");
                Assert.That(ifrit.HowlThird, Is.EqualTo(ShieldHealer));
                var titan = UwuP3TitanState.FromNetworkReplay(cardinal, (cardinal + 3) % 4, false, Gaols, ShieldHealer)!;
                Assert.That(UwuP3TitanState.CardinalOf(titan.SecondJumpBearing), Is.EqualTo((cardinal + 3) % 4), "Titan's second jump");
                Assert.That(titan.SafeSide, Is.EqualTo(-1));
                Assert.That(PrimalRouletteState.FromNetworkReplay(cardinal)?.Order, Is.EqualTo(PrimalRouletteState.Orders[cardinal]));
            }
            Assert.That(UltimateAnnihilationState.FromNetworkReplay(RegenHealer, true, false)?.SearingWindTarget, Is.EqualTo(RegenHealer));
        });
    }

    [Test]
    public void ARollNoHostCouldHaveDealtIsRefused()
    {
        Assert.Multiple(() =>
        {
            Assert.That(UwuP1GarudaState.FromNetworkReplay(4, 0, RegenHealer), Is.Null, "a fifth cardinal");
            Assert.That(UwuP1GarudaState.FromNetworkReplay(1, 0, MainTank), Is.Null, "the song on a tank");
            Assert.That(UwuP2IfritState.FromNetworkReplay(-1, 0, RegenHealer, RegenHealer), Is.Null, "no cardinal");
            Assert.That(UwuP2IfritState.FromNetworkReplay(1, 0, RegenHealer, CasterDps), Is.Null, "a Howl on a DPS");
            Assert.That(UwuP3TitanState.FromNetworkReplay(1, 1, true, Gaols, RegenHealer), Is.Null, "two jumps to one edge");
            Assert.That(UwuP3TitanState.FromNetworkReplay(1, 2, true, null, RegenHealer), Is.Null, "no gaols");
            Assert.That(UwuP3TitanState.FromNetworkReplay(1, 2, true, [MainTank, OffTank, CasterDps], RegenHealer), Is.Null, "the main tank gaoled");
            Assert.That(UwuP3TitanState.FromNetworkReplay(1, 2, true, [OffTank, OffTank, CasterDps], RegenHealer), Is.Null, "a seat gaoled twice");
            Assert.That(UwuP3TitanState.FromNetworkReplay(1, 2, true, Gaols, MeleeDpsA), Is.Null, "a DPS as the jailed healer");
            Assert.That(UltimateAnnihilationState.FromNetworkReplay(OffTank, true, true), Is.Null, "Searing Wind on a tank");
            Assert.That(PrimalRouletteState.FromNetworkReplay(4), Is.Null, "a fifth order");
        });
    }
}
