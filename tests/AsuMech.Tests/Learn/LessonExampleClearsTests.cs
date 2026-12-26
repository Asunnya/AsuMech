using AsuMech.Learn;
using AsuMech.Learn.Toolbox;
using AsuMech.Scenarios;
using NUnit.Framework;

namespace AsuMech.Tests.Learn;

// A lesson replays its example roll, so the bots have to live through it.
public class LessonExampleClearsTests
{
    private static readonly ScenarioCatalog Catalog = ScenarioCatalog.Create();

    public static IEnumerable<TestCaseData> Examples()
        => LessonLoader.All.Where(l => l.Toolbox is { ExampleSeed: not null })
            .Select(l => new TestCaseData(l.Scenario, l.Strat).SetName($"ExampleClears({l.Scenario},{l.Strat})".Replace("(", " ").Replace(")", "")));

    [TestCaseSource(nameof(Examples))]
    public void TheBotsClearTheLessonsExample(string scenarioName, string strat)
    {
        var scenario = Catalog.Scenarios.Single(s => s.GetType().Name == scenarioName);
        var stratIndex = scenario.AiStrats.ToList().FindIndex(a => a.Name == strat);
        var link = LessonLoader.For(scenario, scenario.AiStrats[stratIndex])!.Toolbox!;
        var run = ScenarioRun.Execute(scenario.GetType(), stratIndex, link.ExampleSeed!.Value, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = link.Example is { Count: > 0 } example ? o => ExampleOverrides.Apply(o, example) : null,
        });
        Assert.That(run.Passed, Is.True, run.ToString);
    }
}
