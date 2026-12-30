using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Top;
using AsuMech.Scenarios.Top.P6AlphaOmega;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P6AlphaOmega;

public class TopP6AlphaOmegaKrTests
{
    private const float Opening = 8f;
    private const float CosmoArrowOneCast = 21.57f;
    private const float FirstDive = 44.5f;
    private const float BeforeSecondPuddles = 129.5f;
    private static readonly int Kr = TopKrTests.StratOf<TopP6AlphaOmegaScenario>();
    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static float BearingOf(Vector2 at) => (TopCompass.Bearing(at) + 360f) % 360f;

    [Test]
    public void OffTankPullsFromTheWestAndTheTanksDodgeTheFirstArrowInTheirOwnCorners([Values(1, 2, 3, 4)] int seed)
    {
        var early = CosmoArrowOneCast + 6f;
        var spots = BotSpots.At<TopP6AlphaOmegaScenario>(seed, [Opening, early, FirstDive], Kr);
        TopKrTests.ExpectAt(spots[Opening], OffTank, new(-15.5f, 0f));
        Assert.That(BearingOf(spots[early][MainTank]), Is.InRange(290f, 340f), "MT north-west");
        Assert.That(BearingOf(spots[early][OffTank]), Is.InRange(20f, 70f), "OT north-east");
        foreach (var role in NonTanks) Assert.That(BearingOf(spots[early][role]), Is.InRange(200f, 250f), $"{role} south-west");

        foreach (var role in NonTanks) Assert.That(BearingOf(spots[FirstDive][role]), Is.InRange(215f, 235f), $"{role} in the dive stack");
        Assert.That(new[] { MainTank, OffTank }.Select(tank => BearingOf(spots[FirstDive][tank])).Order().First(), Is.EqualTo(42f).Within(6f));
        Assert.That(new[] { MainTank, OffTank }.Select(tank => BearingOf(spots[FirstDive][tank])).Order().Last(), Is.EqualTo(320f).Within(6f));
    }

    [Test]
    public void OffTankTakesTheAutosSouthWestBeforeTheSecondPuddles()
    {
        var spots = BotSpots.At<TopP6AlphaOmegaScenario>(1, [BeforeSecondPuddles], Kr)[BeforeSecondPuddles];
        Assert.That(BearingOf(spots[OffTank]), Is.EqualTo(210f).Within(5f));
        Assert.That(spots[OffTank].Length(), Is.GreaterThan(10f));
    }

    [Test]
    public void ATankKeepingItsDiveInThePartyKillsIt()
        => Negative<TopP6AlphaOmegaScenario>(OffTank, Kr)
            .Seed(1)
            .At(44.6f, p => p.Member(OffTank)!.SetPosition(p.Member(RegenHealer)!.Position * 0.95f))
            .TeleportAt(44f, to: TopCompass.Point(11f, 225f))
            .ShouldKillSomeone(ActionId.CosmoDive_7BA7);
}
