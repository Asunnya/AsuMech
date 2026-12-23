using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Umad.P1Opening;
using AsuMech.Scenarios.Umad.P2Trines;
using AsuMech.Scenarios.Umad.P3DecisiveBattle;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// A bot peer rebuilds the host's roll from its replay message; one no roll could have dealt is
// refused rather than played.
public class UmadReplayStateTests
{
    private static readonly PartyRole[] Lasers = [MainTank, RegenHealer, MeleeDpsA, CasterDps];
    private static readonly PartyRole[] Confetti = [OffTank, MeleeDpsB, OffTank, PhysRangedDps];

    private static UmadP1OpeningState? Opening(bool[]? ice = null, int thunder = 1, PartyRole[]? lasers = null, PartyRole[]? confetti = null, bool[]? rounds = null)
        => UmadP1OpeningState.FromNetworkReplay(true, false, ice ?? [true, false, true], thunder, true, lasers ?? Lasers, confetti ?? Confetti, rounds ?? [true, false], [false, true]);

    [Test]
    public void ARollTheHostCouldHaveDealtIsRebuilt()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Opening()?.Confetti[1], Is.EqualTo((OffTank, PhysRangedDps)));
            Assert.That(Opening()?.SecondIce.RealNwSe, Is.False);
            Assert.That(UmadP2TrinesState.FromNetworkReplay(true, false, [3, 1, 6, 2, 5, 4])?.ThirdSet, Is.EqualTo(new[] { UmadP2TrinesState.Middle, 5, 4 }));
            Assert.That(UmadP3DecisiveBattleState.FromNetworkReplay(3, true, false, true, OffTank, CasterDps)?.FireSpot, Is.EqualTo(0));
        });
    }

    [Test]
    public void ARollNoHostCouldHaveDealtIsRefused()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Opening(ice: [true]), Is.Null, "one ice set");
            Assert.That(Opening(thunder: 2), Is.Null, "a third thunder offset");
            Assert.That(Opening(lasers: [MainTank, OffTank, RegenHealer, CasterDps]), Is.Null, "three supports lasered");
            Assert.That(Opening(confetti: [MeleeDpsA, OffTank, OffTank, PhysRangedDps]), Is.Null, "a DPS as the support");
            Assert.That(Opening(rounds: []), Is.Null, "no gravity rounds");
            Assert.That(UmadP2TrinesState.FromNetworkReplay(true, false, null), Is.Null, "no trines");
            Assert.That(UmadP2TrinesState.FromNetworkReplay(true, false, [1, 1, 2, 3, 4, 5]), Is.Null, "a trine twice");
            Assert.That(UmadP2TrinesState.FromNetworkReplay(true, false, [1, 2, 3, 4, 5, 7]), Is.Null, "an eighth trine");
            Assert.That(UmadP3DecisiveBattleState.FromNetworkReplay(4, true, false, true, OffTank, CasterDps), Is.Null, "a fifth crystal spot");
            Assert.That(UmadP3DecisiveBattleState.FromNetworkReplay(0, true, false, true, MeleeDpsA, CasterDps), Is.Null, "Entropy on two DPS");
        });
    }
}
