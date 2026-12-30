using AsuMech.Scenarios.Uwu.UltimatePredation;
using static AsuMech.Scenarios.Uwu.UwuConstants;
using static AsuMech.Scenarios.Uwu.UwuConstants.DirectionEnum;

namespace AsuMech.Tests;

public class UltimatePredationLayoutTests
{
    // Random seeds rarely roll the layouts that leave a single way through the two dodges.
    [Test]
    public void TheBotsClearEveryBossLayout([Values(NE, SE, SW, NW)] DirectionEnum garuda, [Values(NE, SE, SW, NW)] DirectionEnum ultima, [Values(N, E, S, W)] DirectionEnum titan, [Values(1, 5, 14, 23)] int seed)
    {
        Assert.Multiple(() =>
        {
            foreach (var ifrit in new[] { NE, SE, SW, NW }.Where(d => d != ultima))
                foreach (var right in new[] { true, false })
                {
                    var run = ScenarioRun.Execute(typeof(UltimatePredationScenario), 0, seed, new ScenarioRunOptions
                    {
                        StopAt = 27f,
                        WriteArtifactsOnFailure = false,
                        Overrides = o =>
                        {
                            var pins = (UltimatePredationStateOverrides)o;
                            (pins.Garuda, pins.Ultima, pins.Ifrit, pins.Titan, pins.TitanOffsetRight) = (garuda, ultima, ifrit, titan, right);
                        },
                    });
                    Assert.That(run.Passed, Is.True, $"Ifrit {ifrit}, Titan offset {(right ? "right" : "left")}: {run.Deaths.FirstOrDefault()}");
                }
        });
    }
}
