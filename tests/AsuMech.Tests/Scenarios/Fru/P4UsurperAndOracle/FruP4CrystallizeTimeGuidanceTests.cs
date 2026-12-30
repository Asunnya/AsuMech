using AsuMech.Core.Game.Ai;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using static AsuMech.Tests.FruP4Tab;

namespace AsuMech.Tests;

public class FruP4CrystallizeTimeGuidanceTests
{
    private sealed class Collect : IPlayerGuidanceSink
    {
        public readonly List<GuidanceOrder> Orders = [];
        public void OnMove(GuidanceOrder order) => Orders.Add(order);
    }

    // The strat places each seat as the fight unfolds and still tells the player's seat where to
    // go, keyed like a timeline order, so a lesson can guide it.
    [Test]
    public void ThePlayerSeatIsGuided([Values(Na, JpMana, Kr)] int strat)
    {
        var sink = new Collect();
        var run = ScenarioRun.Execute(typeof(FruP4UsurperAndOracleScenario), strat, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => TabCrystallizeTime(o),
            Probe = p => p.World.Guidance ??= sink,
        });
        Assert.That(run.Passed, run.Failure);
        Assert.That(sink.Orders, Is.Not.Empty);
        Assert.That(sink.Orders.Select(o => o.Key.StratClass).Distinct(), Is.EqualTo(new[] { "FruP4UsurperAndOracleAi" }));
        Assert.That(sink.Orders.Select(o => o.Key.Source).Distinct().Count(), Is.GreaterThanOrEqualTo(2), "each step from its own line");
    }
}
