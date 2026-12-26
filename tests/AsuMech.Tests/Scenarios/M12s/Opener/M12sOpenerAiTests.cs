using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M12s.Opener;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class M12sOpenerAiTests
{
    [Test]
    public void WhoeverBaitedAnOrbWaitsInTheNorthCorner([Range(1, 10)] int seed)
    {
        var time = M12sOpenerScenario.OrbsHitAt[^1] - 0.1f;
        var spots = BotSpots.At<M12sOpenerScenario>(seed, [time])[time];
        Assert.That(spots.Values.Count(s => s.Y < -10f && MathF.Abs(s.X) > 14f), Is.EqualTo(6));
    }
}
