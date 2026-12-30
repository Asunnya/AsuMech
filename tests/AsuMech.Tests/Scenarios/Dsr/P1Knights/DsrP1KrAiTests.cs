using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr;
using AsuMech.Scenarios.Dsr.P1Knights;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class DsrP1KrAiTests
{
    [Test]
    public void TheLaterRoleOfTheTwoCirclesGoesEastAndTheOtherSymbolsStayWhereEveryStratHasThem()
    {
        var kr = new DsrP1KnightsAi(DsrStrat.Kr);
        var naur = new DsrP1KnightsAi();
        Assert.Multiple(() =>
        {
            for (var seed = 0; seed < 100; seed++)
            {
                var state = new DsrP1KnightsState(new Rng(seed));
                var circles = state.Symbols.Where(kv => kv.Value == ChainSymbol.Circle).Select(kv => kv.Key).Order().ToArray();
                Assert.That(circles.Select(r => kr.ChainBearing(state, r)), Is.EqualTo(new[] { 270f, 90f }), $"seed {seed}");
                foreach (var role in PerRole.All.Except(circles))
                    Assert.That(kr.ChainBearing(state, role), Is.EqualTo(naur.ChainBearing(state, role)), $"{role}, seed {seed}");
            }
        });
    }

    [Test]
    public void TheOtherStratsKeepSendingTheMeleeCircleEast([Values(DsrStrat.Naur, DsrStrat.Oce, DsrStrat.Lpdu)] DsrStrat strat)
    {
        var ai = new DsrP1KnightsAi(strat);
        for (var seed = 0; seed < 100; seed++)
        {
            var state = new DsrP1KnightsState(new Rng(seed));
            var circles = state.Symbols.Where(kv => kv.Value == ChainSymbol.Circle).Select(kv => kv.Key).Order().ToArray();
            var east = circles.Count(DsrP1KnightsState.IsMelee) == 1 ? circles.Single(DsrP1KnightsState.IsMelee) : circles[0];
            Assert.That(ai.ChainBearing(state, east), Is.EqualTo(90f), $"seed {seed}");
        }
    }

    [Test]
    public void AdelphelsTankLeavesThePartyOnlyForExecution([Values(1, 2, 3)] int seed)
    {
        var at = DsrKr.At<DsrP1KnightsScenario>(seed, [62f, 64.7f]);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(at[62f][MainTank], at[62f][MeleeDpsA]), Is.LessThan(1.5f), "still with the party");
            foreach (var role in PerRole.All.Where(r => r != MainTank))
                Assert.That(Vector2.Distance(at[64.7f][MainTank], at[64.7f][role]), Is.GreaterThan(5.5f), $"{role}");
        });
    }

    [Test]
    public void AdelphelsTankStayingWithThePartyTakesThemAllIntoExecution()
        => Negative<DsrP1KnightsScenario>(MainTank, DsrKr.Index<DsrP1KnightsScenario>())
            .FreezeAt(62.6f)
            .ShouldKill(ActionId.Execution, AllBut());
}
