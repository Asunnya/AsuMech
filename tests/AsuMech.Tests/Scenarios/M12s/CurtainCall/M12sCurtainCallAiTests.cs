using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M12s.CurtainCall;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class M12sCurtainCallAiTests
{
    private static readonly Vector2[] NorthEdge = [new(-9f, -13.5f), new(-1.3f, -13.5f), new(6.2f, -13.5f), new(8.8f, -6.8f), new(0.4f, -5.7f)];

    [TestCase(true)]
    [TestCase(false)]
    public void ThePuddlesGoEastAlongTheNorthEdgeWhicheverSideTheHeadRises(bool dragonEast)
    {
        var times = M12sCurtainCallScenario.SpotlightAt.Select(t => t - 0.05f).ToArray();
        var spots = BotSpots.At<M12sCurtainCallScenario>(1, times, overrides: o => ((M12sCurtainCallStateOverrides)o).DragonEast = dragonEast);
        for (var wave = 0; wave < times.Length; wave++)
            foreach (var (role, spot) in spots[times[wave]])
                Assert.That(Vector2.Distance(spot, NorthEdge[wave]), Is.LessThan(2f), $"wave {wave + 1}: {role} at {spot}");
    }
}
