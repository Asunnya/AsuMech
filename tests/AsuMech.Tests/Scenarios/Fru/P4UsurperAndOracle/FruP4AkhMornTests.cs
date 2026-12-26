using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using static AsuMech.Tests.FruP4Tab;

namespace AsuMech.Tests;

// Every strat clears both P4 Akh Morns either way.
public class FruP4AkhMornTests
{
    public static IEnumerable<TestCaseData> Strats()
        => from practice in new[] { FruP4Practice.DarklitDragonsong, FruP4Practice.CrystallizeTime }
           from strat in new FruP4UsurperAndOracleScenario().AiStrats.Select((ai, index) => (ai.Name, Index: index))
           from lightParties in new[] { false, true }
           select new TestCaseData(practice, strat.Index, lightParties)
               .SetName($"FruP4 {practice} {strat.Name} {(lightParties ? "4-4" : "7-1")}".Replace("(", "").Replace(")", ""));

    [TestCaseSource(nameof(Strats))]
    public void AkhMornIsSplitAsAsked(FruP4Practice practice, int strat, bool lightParties)
    {
        var from = practice == FruP4Practice.DarklitDragonsong ? DarklitDragonsongStarts + 57.6f : CrystallizeTimeStarts + 68.8f;
        foreach (var seed in new[] { 1, 2, 3 })
        {
            var crossed = false;
            var run = ScenarioRun.Execute(typeof(FruP4UsurperAndOracleScenario), strat, seed, new ScenarioRunOptions
            {
                Overrides = o =>
                {
                    var overrides = (FruP4UsurperAndOracleStateOverrides)o;
                    overrides.Practice = practice;
                    overrides.LightPartyAkhMorn = practice == FruP4Practice.DarklitDragonsong && lightParties;
                    overrides.CrystallizeLightPartyAkhMorn = practice == FruP4Practice.CrystallizeTime && lightParties;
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
            Assert.That(crossed, Is.True);
        }
    }
}
