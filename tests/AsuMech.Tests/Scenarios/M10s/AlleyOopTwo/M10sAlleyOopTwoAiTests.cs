using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M10s.AlleyOopTwo;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class M10sAlleyOopTwoAiTests
{
    [Test]
    public void TheOffTankIsFurthestFromDeepBlueForDeepImpact([Range(1, 5)] int seed)
    {
        var time = M10sAlleyOopTwoScenario.DeepImpactHitAt - 0.1f;
        var boss = new Vector2(M10sAlleyOopTwoScenario.DeepBlueImpactSpot.X, M10sAlleyOopTwoScenario.DeepBlueImpactSpot.Z);
        var spots = BotSpots.At<M10sAlleyOopTwoScenario>(seed, [time])[time];
        Assert.That(spots.MaxBy(kv => Vector2.Distance(kv.Value, boss)).Key, Is.EqualTo(OffTank));
    }
}
