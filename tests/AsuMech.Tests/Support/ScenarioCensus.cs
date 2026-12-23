using AsuMech.Scenarios;

namespace AsuMech.Tests;

// Every strat of every scenario played solo, each once on the same seed, for a test that has to
// cover all the sim gives a client.
internal static class ScenarioCensus
{
    public static void EveryStrat(Action<string, FakeGame> played) => EveryStrat((_, run, fake) => played(run, fake));

    // played: the scenario, the run's name, and its fake game once it's over.
    public static void EveryStrat(Action<IScenario, string, FakeGame> played)
    {
        foreach (var scenario in ScenarioCatalog.Create().Scenarios)
        for (var strat = 0; strat < scenario.AiStrats.Count; strat++)
        {
            var run = $"{scenario.FullName()} [{scenario.AiStrats[strat].Name}]";
            ScenarioRun.Execute(scenario.GetType(), strat, 1, new ScenarioRunOptions
            {
                WriteArtifactsOnFailure = false,
                Finished = fake => played(scenario, run, fake),
            });
        }
    }
}
