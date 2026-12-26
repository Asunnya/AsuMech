using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using static AsuMech.Tests.FruP3Tab;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// Lights N and S rolling anticlockwise: the last spokes to go off are NE and SW, so supports stack
// SW (red/purple side) and DPS NE. The main tank baits Darkest Dance on the far free spoke, and
// only gets there unclipped by the last wave if it crosses the exact center first.
public class FruP3ApocalypseLpduAiTests
{
    private static readonly int Lpdu = new FruP3OracleOfDarknessScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai.Name == "EU · LPDU")
        .index;

    [Test]
    public void LpduIsTheLastStrat()
        => Assert.That(Lpdu, Is.EqualTo(new FruP3OracleOfDarknessScenario().AiStrats.Count - 1));

    [Test]
    public void TheMainTankCrossesTheCenterThenBaitsOnTheFarSpoke()
    {
        var crossing = Capture(ApocalypseClock + 42.5f);
        var baiting = Capture(ApocalypseClock + 45.1f);
        Assert.Multiple(() =>
        {
            Assert.That(crossing[MainTank].Length(), Is.LessThan(0.5f), "in the center before walking out");
            Assert.That(baiting[MainTank].Length(), Is.GreaterThan(15f), "well outside the party by the time Darkest Dance picks the farthest");
            Assert.That(Octant(baiting[MainTank]), Is.EqualTo(2f).Within(0.08f), "east, across from the supports' south-west");
            Assert.That(baiting[OffTank].Length(), Is.LessThan(1.5f), "the off tank stays with the party");
        });
    }

    private static float Octant(Vector3 p) => (MathF.Atan2(p.X, -p.Z) / (MathF.PI / 4) + 8) % 8;

    private static Dictionary<PartyRole, Vector3> Capture(float at)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = ShieldHealer,
            Overrides = o =>
            {
                var overrides = TabApocalypse(o);
                overrides.Rotation = 0;
                overrides.Clockwise = false;
                overrides.WaterDurations = [0, 1, 2, 3, 0, 1, 2, 3];
                overrides.SpiritTakerTarget = OffTank;
            },
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member)
                        positions[role] = member.Position;
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), Lpdu, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return positions;
    }
}
