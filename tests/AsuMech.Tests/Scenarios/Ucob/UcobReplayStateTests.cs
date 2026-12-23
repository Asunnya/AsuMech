using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Ucob.P1Twintania;
using AsuMech.Scenarios.Ucob.P3Blackfire;
using AsuMech.Scenarios.Ucob.P3Fellruin;
using AsuMech.Scenarios.Ucob.P3GrandOctet;
using AsuMech.Scenarios.Ucob.P3Heavensfall;
using AsuMech.Scenarios.Ucob.P3Quickmarch;
using AsuMech.Scenarios.Ucob.P3Tenstrike;
using AsuMech.Scenarios.Ucob.P4Adds;
using AsuMech.Scenarios.Ucob.P5GoldenBahamut;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// A bot peer rebuilds the host's roll from its replay message; one no roll could have dealt is
// refused rather than played.
public class UcobReplayStateTests
{
    private const PartyRole NoSuchRole = (PartyRole)8;
    private const float East = MathF.PI / 2f;
    private static readonly float[] Lanes = [-20f, -12f, -4f, 4f, 12f, 20f];
    private static readonly PartyRole[] FourDps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly PartyRole[][] P1Hatches = [[MeleeDpsA], [CasterDps], [MeleeDpsA, MeleeDpsB], [PhysRangedDps, CasterDps], [MeleeDpsA, CasterDps]];

    [Test]
    public void ARollTheHostCouldHaveDealtIsRebuilt()
    {
        Assert.Multiple(() =>
        {
            Assert.That(UcobP1TwintaniaState.FromNetworkReplay(RegenHealer, P1Hatches, MainTank)?.HatchTargets, Is.EqualTo(P1Hatches));
            Assert.That(UcobP3QuickmarchState.FromNetworkReplay(East, CasterDps)?.DiveFrom, Is.EqualTo(Direction.E));
            Assert.That(UcobP3BlackfireState.FromNetworkReplay(East, MainTank, [MainTank, OffTank, MeleeDpsA, MeleeDpsB])?.NaelFrom, Is.EqualTo(Direction.E));
            Assert.That(UcobP3FellruinState.FromNetworkReplay(1, 2, true)?.NaelBearing, Is.EqualTo(420f));
            Assert.That(Heavensfall()?.NaelBearing, Is.EqualTo(315f));
            Assert.That(UcobP3TenstrikeState.FromNetworkReplay([RegenHealer, MeleeDpsA, CasterDps], FourDps)?.SecondEarthShakers,
                Is.EqualTo(new[] { MainTank, OffTank, RegenHealer, ShieldHealer }));
            Assert.That(UcobP3GrandOctetState.FromNetworkReplay(0, 3, 7, MainTank, FourDps, FourDps)?.TwintaniaSlot, Is.EqualTo(7));
            Assert.That(UcobP4AddsState.FromNetworkReplay(OffTank, [0, 3], [FourDps[..3], FourDps[1..]])?.NaelQuotes[1], Is.EqualTo(UcobP4AddsState.QuoteChoices[3]));
            Assert.That(UcobP5GoldenBahamutState.FromNetworkReplay([0f, East, 0f, East], [Lanes, Lanes, Lanes, [.. Lanes.Reverse()]], OffTank)?.Exaflares[3].LaneOrder[0],
                Is.EqualTo(20f));
        });
    }

    [Test]
    public void ARollNoDealCouldGiveIsRefused()
    {
        Assert.Multiple(() =>
        {
            Assert.That(UcobP1TwintaniaState.FromNetworkReplay(NoSuchRole, P1Hatches, MainTank), Is.Null, "a ninth seat for the Fireball");
            Assert.That(UcobP1TwintaniaState.FromNetworkReplay(RegenHealer, P1Hatches[..4], MainTank), Is.Null, "four Generates");
            Assert.That(UcobP1TwintaniaState.FromNetworkReplay(RegenHealer, [[RegenHealer], .. P1Hatches[1..]], MainTank), Is.Null, "a healer's Hatch");
            Assert.That(UcobP1TwintaniaState.FromNetworkReplay(RegenHealer, [null, .. P1Hatches[1..]], MainTank), Is.Null, "a Generate without targets");
            Assert.That(UcobP3QuickmarchState.FromNetworkReplay(0.1f, CasterDps), Is.Null, "a dive off the compass");
            Assert.That(UcobP3QuickmarchState.FromNetworkReplay(float.NaN, CasterDps), Is.Null, "a dive from nowhere");
            Assert.That(UcobP3QuickmarchState.FromNetworkReplay(East, RegenHealer), Is.Null, "a healer as the DPS Earth Shaker");
            Assert.That(UcobP3BlackfireState.FromNetworkReplay(East, MainTank, FourDps), Is.Null, "four DPS stacking");
            Assert.That(UcobP3BlackfireState.FromNetworkReplay(East, MainTank, null), Is.Null, "no stack");
            Assert.That(UcobP3FellruinState.FromNetworkReplay(2, 0, true), Is.Null, "a third quote");
            Assert.That(UcobP3FellruinState.FromNetworkReplay(0, -1, true), Is.Null, "a spot before the first");
            Assert.That(Heavensfall(towers: [0, 1, 2, 3, 4, 5, 6, 16]), Is.Null, "a seventeenth tower spot");
            Assert.That(Heavensfall(twistingDive: MainTank), Is.Null, "both dives on one player");
            Assert.That(UcobP3TenstrikeState.FromNetworkReplay([RegenHealer, RegenHealer, CasterDps], FourDps), Is.Null, "two Hatches on one player");
            Assert.That(UcobP3TenstrikeState.FromNetworkReplay([RegenHealer, MeleeDpsA, CasterDps], FourDps[..3]), Is.Null, "three Earth Shakers");
            Assert.That(UcobP3GrandOctetState.FromNetworkReplay(0, 0, 7, MainTank, FourDps, FourDps), Is.Null, "Nael on Bahamut's spot");
            Assert.That(UcobP4AddsState.FromNetworkReplay(CasterDps, [0, 3], [FourDps[..3], FourDps[1..]]), Is.Null, "a caster tanking Twintania");
            Assert.That(UcobP4AddsState.FromNetworkReplay(OffTank, [0, 4], [FourDps[..3], FourDps[1..]]), Is.Null, "a fifth quote");
            Assert.That(UcobP5GoldenBahamutState.FromNetworkReplay([0f, 0f, 0f, 0f], [Lanes, Lanes, Lanes, [.. Lanes[..5], -20f]], OffTank), Is.Null, "a lane twice");
            Assert.That(UcobP5GoldenBahamutState.FromNetworkReplay([0f, 0f, 0f], [Lanes, Lanes, Lanes, Lanes], OffTank), Is.Null, "a set without a direction");
        });
    }

    private static UcobP3HeavensfallState? Heavensfall(int[]? towers = null, PartyRole twistingDive = OffTank)
        => UcobP3HeavensfallState.FromNetworkReplay(HeavensfallFormation.NaelBetween, 7, towers ?? [0, 1, 2, 3, 4, 5, 6, 15], MainTank, twistingDive, FourDps, FourDps, true);
}
