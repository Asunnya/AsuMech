using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M11s.ArenaSplit;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class M11sArenaSplitAiTests
{
    [Test]
    public void TheLastTowersKeepTheSecondRoundsPlaces([Range(1, 20)] int seed)
    {
        var resolved = M11sArenaSplitScenario.BreathHitsAt[1] - 0.1f;
        var soaking = M11sArenaSplitScenario.TowerCastAt[2] + 8f;
        var spots = BotSpots.At<M11sArenaSplitScenario>(seed, [resolved, soaking]);
        foreach (var role in PerRole.All)
            Assert.That(Quadrant(spots[soaking][role]), Is.EqualTo(Quadrant(spots[resolved][role])), $"{role} went from {spots[resolved][role]} to {spots[soaking][role]}");
    }

    private static (int X, int Z) Quadrant(Vector2 spot) => (MathF.Sign(spot.X), MathF.Sign(spot.Y));
}
