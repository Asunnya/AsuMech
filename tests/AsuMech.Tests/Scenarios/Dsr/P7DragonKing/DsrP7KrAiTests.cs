using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr.P7DragonKing;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;
using Scenario = AsuMech.Scenarios.Dsr.P7DragonKing.DsrP7DragonKingScenario;

namespace AsuMech.Tests;

public class DsrP7KrAiTests
{
    private static readonly float[] FirstCycle = [.. Scenario.TrinityHits[..6].Select(t => t - 0.1f)];

    private static readonly PartyRole[] Tanks = [MainTank, OffTank];

    // Each swing one player stands right under him; both tanks are the furthest of the rest from each other's spot.
    [Test]
    public void AfterTheExaflaresTheTopEnmityTankIsWestAndTheOtherEast()
    {
        var at = DsrKr.At<Scenario>(1, FirstCycle);
        Assert.Multiple(() =>
        {
            foreach (var swing in FirstCycle[..2])
            {
                Assert.That(at[swing][MainTank].X, Is.LessThan(-6f), $"{swing}");
                Assert.That(at[swing][OffTank].X, Is.GreaterThan(6f), $"{swing}");
            }
        });
    }

    [Test]
    public void TheTanksStayApartOnEveryTrinity([Values(1, 2, 3)] int seed)
    {
        var at = DsrKr.At<Scenario>(seed, FirstCycle);
        Assert.Multiple(() =>
        {
            foreach (var swing in FirstCycle)
            {
                Assert.That(Vector2.Distance(at[swing][MainTank], at[swing][OffTank]), Is.GreaterThan(5f), $"{swing}");
                Assert.That(PerRole.All.Except(Tanks).Count(r => at[swing][r].Length() < 1.5f), Is.EqualTo(1), $"one bait under him at {swing}");
            }
        });
    }

    [Test]
    public void TheHealersAndTheOffTankTakeTheFirstMornAfahTowers()
    {
        var at = DsrKr.At<Scenario>(1, Scenario.MornAfahsEdgeFirstTowers - 1f);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
                Assert.That(at[role].Length() > 7f, Is.EqualTo(role is RegenHealer or ShieldHealer or OffTank), $"{role} at {at[role]}");
        });
    }

    [Test]
    public void ThePartyMemberUnderHimTwiceInARowDies()
        => Negative<Scenario>(MeleeDpsA, DsrKr.Index<Scenario>())
            .TeleportAt(58.5f, to: new Vector2(0f, 0.5f))
            .ShouldKill(ActionId.TrinityNearest, MeleeDpsA);
}
