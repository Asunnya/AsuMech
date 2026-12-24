using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Umad.P2Forsaken;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class UmadP2ForsakenFinalBaitTests
{
    private const float Gathered = 100.5f;

    [TestCase("[Old] p3Z Buddy Meow", false)]
    [TestCase("[Old] p3Z Buddy Meow", true)]
    [TestCase("[Old] zP6 South adjust", false)]
    [TestCase("[Old] zP6 South adjust", true)]
    public void TheLastBaitIsAtAUnlessBetweenTheTowersIsPicked(string strat, bool betweenTowers)
    {
        var index = ScenarioCatalog.Create().Scenarios.OfType<UmadP2ForsakenScenario>().Single().AiStrats.ToList().FindIndex(a => a.Name == strat);
        var spots = BotSpots.At<UmadP2ForsakenScenario>(3, [Gathered], index, o =>
        {
            var overrides = (UmadP2ForsakenStateOverrides)o;
            overrides.NewNorth = Direction.N;
            overrides.Rotation = 1;
            overrides.FinalBaitBetweenTowers = betweenTowers;
        })[Gathered];
        var bait = new Vector2(0f, -9.7f);
        if (betweenTowers) bait = 9.7f * new Vector2(-MathF.Sqrt(0.5f), -MathF.Sqrt(0.5f));
        foreach (var (role, spot) in spots)
            Assert.That(Vector2.Distance(spot, bait), Is.LessThan(2f), $"{role} at {spot}");
    }
}
