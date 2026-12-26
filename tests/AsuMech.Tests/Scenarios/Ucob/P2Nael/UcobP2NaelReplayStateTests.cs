using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Ucob.P2Nael;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// A bot peer rebuilds the host's roll from its replay message; one no roll could have dealt is
// refused rather than played.
public class UcobP2NaelReplayStateTests
{
    private static readonly PartyRole[] FourDps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly PartyRole[][] Thunders = [[MainTank, OffTank], [RegenHealer, ShieldHealer], [MeleeDpsA, MeleeDpsB], [PhysRangedDps, CasterDps]];
    private static readonly PartyRole[][] Dooms = [[MainTank, OffTank], [RegenHealer, ShieldHealer, MeleeDpsA], [MeleeDpsB, PhysRangedDps, CasterDps]];
    private static readonly PartyRole[][] Wings = [[CasterDps, CasterDps], [MainTank, OffTank, MainTank], [MainTank, OffTank, OffTank]];
    private static readonly PartyRole[] Fires = [MainTank, OffTank, MainTank, CasterDps];

    [Test]
    public void ARollTheHostCouldHaveDealtIsRebuilt()
    {
        var state = Rebuild();
        Assert.Multiple(() =>
        {
            Assert.That(state?.Quotes[1], Is.EqualTo(UcobP2NaelState.QuoteChoices[1][1]));
            Assert.That(Rebuild(push: NaelPush.DivebombsOnly, baits: DivebombBaits.ReadTheDragons) is { Push: NaelPush.DivebombsOnly, DivebombBaits: DivebombBaits.ReadTheDragons });
            Assert.That(state?.DiveDragons, Is.EqualTo(new[] { new[] { 0, 2 }, [3], [5, 7] }));
        });
    }

    [Test]
    public void ARollNoDealCouldGiveIsRefused()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Rebuild(quotes: [0, 1, 2]), Is.Null, "a quote's third choice");
            Assert.That(Rebuild(thunders: [Thunders[0], [MainTank, MainTank], Thunders[2], Thunders[3]]), Is.Null, "one player with both Thunders");
            Assert.That(Rebuild(dragons: [0, 2, 3, 5, 5]), Is.Null, "two dragons on a spot");
            Assert.That(Rebuild(dragons: [0, 2, 3, 5, 8]), Is.Null, "a ninth spot");
            Assert.That(Rebuild(baits: (DivebombBaits)3), Is.Null, "a bait setting there is none of");
            Assert.That(Rebuild(push: (NaelPush)3), Is.Null, "neither a push nor none");
        });
    }

    private static UcobP2NaelState? Rebuild(int[]? quotes = null, PartyRole[][]? thunders = null, int[]? dragons = null, NaelPush push = NaelPush.NoPush,
        DivebombBaits baits = DivebombBaits.StratsOwn)
        => UcobP2NaelState.FromNetworkReplay(quotes ?? [0, 1, 0], Fires, thunders ?? Thunders, Dooms, Wings, MainTank, dragons ?? [7, 0, 3, 2, 5], push, 1,
            [MainTank, OffTank, CasterDps], FourDps, MainTank, baits);
}
