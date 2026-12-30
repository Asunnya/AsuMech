using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using static AsuMech.Tests.FruP4Tab;

namespace AsuMech.Tests;

// Every strat clears both P4 Akh Morns either way.
public class FruP4AkhMornTests
{
    private const float FirstAkhMorn = DarklitDragonsongStarts + 57.6f;
    private const float SecondAkhMorn = CrystallizeTimeStarts + 68.8f;

    public static IEnumerable<TestCaseData> Strats()
        => from strat in new FruP4UsurperAndOracleScenario().AiStrats.Select((ai, index) => (ai.Name, index))
           from lightParties in new[] { false, true }
           select new TestCaseData(strat.index, lightParties).SetArgDisplayNames(strat.Name, lightParties ? "4-4" : "7-1");

    [TestCaseSource(nameof(Strats))]
    public void BothAkhMornsAreSplitAsAsked(int strat, bool lightParties)
    {
        var checkedAt = 0;
        foreach (var seed in new[] { 1, 2, 3 })
        {
            var run = ScenarioRun.Execute(typeof(FruP4UsurperAndOracleScenario), strat, seed, new ScenarioRunOptions
            {
                Overrides = o =>
                {
                    var overrides = (FruP4UsurperAndOracleStateOverrides)o;
                    overrides.Practice = FruP4Practice.WholePhase;
                    overrides.LightPartyAkhMorn = lightParties;
                },
                Probe = p =>
                {
                    if (!p.Crossed(FirstAkhMorn) && !p.Crossed(SecondAkhMorn)) return;
                    checkedAt++;
                    var west = PerRole.All.Count(r => p.Member(r)!.Position.X < -3f);
                    var east = PerRole.All.Count(r => p.Member(r)!.Position.X > 3f);
                    if (lightParties) Assert.That((west, east), Is.EqualTo((4, 4)));
                    else Assert.That(PerRole.All.Count(r => p.Member(r)!.Position.Length() > 3f), Is.EqualTo(1), "one tank stands apart from the seven");
                },
            });
            Assert.That(run.Passed, Is.True, run.ToString);
        }
        Assert.That(checkedAt, Is.EqualTo(6));
    }
}
