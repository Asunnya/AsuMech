using AsuMech.Scenarios;

namespace AsuMech.Tests.Scenarios;

public class SectionedScenarioTests
{
    private static IEnumerable<ISectionedScenario> Sectioned() => ScenarioCatalog.Create().Scenarios.OfType<ISectionedScenario>();

    [Test]
    public void TheMultiPartPhasesAreSectioned()
        => Assert.That(Sectioned().Select(s => s.GetType().Name), Is.EquivalentTo(new[]
            { "TeaP3AlexanderPrimeScenario", "TeaP4PerfectAlexanderScenario", "TopP6AlphaOmegaScenario", "UcobP2NaelScenario", "DsrP2ThordanScenario",
              "FruP1FatebreakerScenario", "FruP2UsurperOfFrostScenario", "FruP3OracleOfDarknessScenario",
              "FruP4UsurperAndOracleScenario", "FruP5PandoraScenario" }));

    [TestCaseSource(nameof(Sectioned))]
    public void APickedSectionIsThePracticeTheRunReads(ISectionedScenario scenario)
    {
        var overrides = scenario.SettingsOverrides!.GetType();
        var practice = overrides.GetProperty("Practice") ?? overrides.GetProperty("Push")!;
        for (var i = scenario.Sections.Count - 1; i >= 0; i--)
        {
            scenario.SelectedSection = i;
            Assert.That((int)practice.GetValue(scenario.SettingsOverrides)!, Is.EqualTo(i));
        }
    }
}
