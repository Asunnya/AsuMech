using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Umad.P2Trines;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class UmadP2TrinesAiTests
{
    [Test]
    public void ThePartyWaitsInTheMiddleForTheFirstExplosion([Range(1, 10)] int seed)
    {
        var time = UmadP2TrinesScenario.TrineExplodeAt[0] - 0.2f;
        foreach (var (role, spot) in BotSpots.At<UmadP2TrinesScenario>(seed, [time])[time])
            Assert.That(spot.Length(), Is.LessThan(3f), $"{role} at {spot}");
    }
}
