using System.Globalization;
using AsuMech.Scenarios.Fru.P1Fatebreaker;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

//     3.00  Cyclonic Break, Powder Mark Trail at 14.97, Utopian Sky at 26.70.
//    44.48  the image's Cyclonic Break, Turn of the Heavens at 52.50, Burnished Glory at 77.10.
//    88.64  Fall of Faith, Powder Mark Trail at 121.00, Burnt Strike at 131.11, the enrage at 146.77.
public class FruP1FatebreakerScenarioTests
{
    private sealed record Row(float At, string Kind, uint Id);

    private static (ScenarioRun Run, List<Row> Rows) Play(P1Practice practice, int strat = 0, int seed = 1)
    {
        var rows = new List<Row>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), strat, seed, new ScenarioRunOptions
        {
            Overrides = o => ((FruP1FatebreakerStateOverrides)o).Practice = practice,
            Finished = fake => rows = fake.Timeline.Rows
                .Select(r => new Row(float.Parse(r["t"], CultureInfo.InvariantCulture), r["kind"], uint.TryParse(r.GetValueOrDefault("id"), out var id) ? id : 0))
                .ToList(),
        });
        return (run, rows);
    }

    private static (ScenarioRun Run, List<Row> Rows)? wholePhase;
    private static (ScenarioRun Run, List<Row> Rows) WholePhase => wholePhase ??= Play(P1Practice.WholePhase);

    private static float FirstCast(List<Row> rows, params uint[] actionIds) => rows.First(r => r.Kind == "cast" && actionIds.Contains(r.Id)).At;

    [Test]
    public void EveryStratClearsEveryPractice([Values] P1Practice practice, [Values(0, 1)] int strat)
    {
        var (run, _) = Play(practice, strat, seed: 7);
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void OneFatebreakerLastsTheWholePhase()
        => Assert.That(WholePhase.Rows.Count(r => r.Kind == "spawn" && r.Id == BNpcBaseId.Fatebreaker), Is.EqualTo(1));

    [TestCase(3f, ActionId.CyclonicBreakFire, ActionId.CyclonicBreakLightning)]
    [TestCase(14.97f, ActionId.PowderMarkTrail)]
    [TestCase(26.7f, ActionId.UtopianSkyFire, ActionId.UtopianSkyLightning)]
    [TestCase(44.48f, ActionId.CyclonicBreakImageFire, ActionId.CyclonicBreakImageLightning)]
    [TestCase(52.5f, ActionId.TurnOfTheHeavensFire, ActionId.TurnOfTheHeavensLightning)]
    [TestCase(77.1f, ActionId.BurnishedGlory)]
    [TestCase(88.64f, ActionId.FallOfFaithFire, ActionId.FallOfFaithLightning)]
    [TestCase(131.11f, ActionId.BurntStrikeFire, ActionId.BurntStrikeLightning)]
    [TestCase(146.77f, ActionId.BurnishedGloryEnrage)]
    public void EachCastComesWhenRetailsDoes(float at, params uint[] actionIds)
        => Assert.That(FirstCast(WholePhase.Rows, actionIds), Is.EqualTo(at).Within(0.1f));

    [Test]
    public void HeAutoAttacksHisTankBetweenTheMechanics()
    {
        var swings = WholePhase.Rows.Where(r => r.Kind == "ability" && r.Id == ActionId.FatebreakerAttack).Select(r => r.At).ToList();
        Assert.That(swings, Has.Count.GreaterThanOrEqualTo(8), string.Join(" ", swings));
        Assert.That(swings, Has.Some.InRange(20f, 26f), "after Powder Mark Trail");
        Assert.That(swings, Has.Some.InRange(110f, 121f), "after Fall of Faith");
    }

    [Test]
    public void APracticePlaysItsMechanicAloneFromItsOwnStart()
    {
        var (run, rows) = Play(P1Practice.TurnOfTheHeavens);
        Assert.That(run.Passed, run.ToString());
        Assert.That(rows.Any(r => r.Kind == "cast" && r.Id is ActionId.UtopianSkyFire or ActionId.UtopianSkyLightning or ActionId.FallOfFaithFire or ActionId.FallOfFaithLightning), Is.False);
        Assert.That(FirstCast(rows, ActionId.CyclonicBreakImageFire, ActionId.CyclonicBreakImageLightning), Is.EqualTo(44.48f).Within(0.1f));
    }

    [Test]
    public void APracticeStartsTheTrackWhereRetailIsThen()
    {
        var scenario = new FruP1FatebreakerScenario { SelectedSection = (int)P1Practice.FallOfFaith };
        Assert.That(scenario.BgmSecondsAtStart, Is.EqualTo(85.64f));
    }
}
