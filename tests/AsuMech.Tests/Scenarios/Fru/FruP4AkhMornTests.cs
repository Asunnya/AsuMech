using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P4CrystallizeTime;
using AsuMech.Scenarios.Fru.P4DarklitDragonsong;

namespace AsuMech.Tests;

// Every strat clears both P4 Akh Morns either way.
public class FruP4AkhMornTests
{
    public static IEnumerable<TestCaseData> Strats()
        => from scenario in new IScenario[] { new FruP4DarklitDragonsongScenario(), new FruP4CrystallizeTimeScenario() }
           from index in Enumerable.Range(0, scenario.AiStrats.Count)
           from lightParties in new[] { false, true }
           select new TestCaseData(scenario.GetType(), index, lightParties)
               .SetName($"{scenario.GetType().Name} {scenario.AiStrats[index].Name} {(lightParties ? "4-4" : "7-1")}".Replace("(", "").Replace(")", ""));

    [TestCaseSource(nameof(Strats))]
    public void AkhMornIsSplitAsAsked(Type scenario, int strat, bool lightParties)
    {
        var (from, crossed) = (scenario == typeof(FruP4DarklitDragonsongScenario) ? 57.6f : 68.8f, false);
        foreach (var seed in new[] { 1, 2, 3 })
        {
            var run = ScenarioRun.Execute(scenario, strat, seed, new ScenarioRunOptions
            {
                Overrides = o =>
                {
                    if (o is FruP4DarklitDragonsongStateOverrides darklit) darklit.LightPartyAkhMorn = lightParties;
                    else ((FruP4CrystallizeTimeStateOverrides)o).LightPartyAkhMorn = lightParties;
                },
                Probe = p =>
                {
                    if (!p.Crossed(from)) return;
                    crossed = true;
                    Assert.That(PerRole.All.Count(r => p.Member(r)!.Position.X < -3f), Is.EqualTo(lightParties ? 4 : 1).Or.EqualTo(lightParties ? 4 : 0));
                    Assert.That(PerRole.All.Count(r => MathF.Abs(p.Member(r)!.Position.X) > 3f), Is.EqualTo(lightParties ? 8 : 1));
                },
            });
            Assert.That(run.Passed, Is.True, run.ToString);
        }
        Assert.That(crossed, Is.True);
    }
}
