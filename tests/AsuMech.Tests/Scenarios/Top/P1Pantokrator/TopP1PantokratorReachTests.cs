using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top.P1Pantokrator;

namespace AsuMech.Tests.Scenarios.Top.P1Pantokrator;

// Every strat has to be playable by a person in any seat: a player slower than a bot still kills nobody.
public class TopP1PantokratorReachTests
{
    // The live client covers 5.9 on these runs.
    private const float SlowRunSpeed = 5.3f;

    private static IEnumerable<int> Strats() => Enumerable.Range(0, new TopP1PantokratorScenario().AiStrats.Count);

    private static IEnumerable<TestCaseData> EveryStratSeatAndSeed()
    {
        foreach (var strat in Strats())
        foreach (var seat in PerRole.All)
        foreach (var seed in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 119864870, 1617088015 })
            yield return new TestCaseData(strat, seat, seed);
    }

    [TestCaseSource(nameof(EveryStratSeatAndSeed))]
    public void ASlowClientInAnySeatKillsNobody(int strat, PartyRole seat, int seed)
    {
        var run = ScenarioRun.Execute(typeof(TopP1PantokratorScenario), strat, seed, new ScenarioRunOptions
        {
            PlayerRole = seat,
            Probe = _ => ((FakeLocalPlayerInput)Natives.PlayerInput).ClientRunSpeed = SlowRunSpeed,
        });
        Assert.That(run.Passed, run.ToString());
    }
}
