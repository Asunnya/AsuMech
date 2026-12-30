using AsuMech.Scenarios.Top.P1ProgramLoop;
using AsuMech.Scenarios.Top.P5Sigma;

namespace AsuMech.Tests.Scenarios.Top;

public class TopProgramLoopCastTests
{
    private const uint P1 = 31491, Sigma = 31640;

    // P1 and Sigma each have a Program Loop of their own, under the same name.
    [TestCase(typeof(TopP1ProgramLoopScenario), P1, Sigma)]
    [TestCase(typeof(TopP5SigmaScenario), Sigma, P1)]
    public void EachPhaseUsesItsOwnProgramLoop(Type scenario, uint own, uint other)
    {
        var shown = ShownRun.Execute(scenario, 0, 1, new ScenarioRunOptions { StopAt = 30f });
        Assert.That(shown.Of("ability", own).Count(), Is.EqualTo(1));
        Assert.That(shown.Of("ability", other), Is.Empty);
    }
}
