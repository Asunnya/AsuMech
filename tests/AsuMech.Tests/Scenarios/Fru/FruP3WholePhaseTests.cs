using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

public class FruP3WholePhaseTests
{
    private static WholePhaseTimeline? recorded;
    private static WholePhaseTimeline Phase => recorded ??= WholePhaseTimeline.Record(typeof(FruP3OracleOfDarknessScenario));
    private static readonly string Oracle = new FruP3OracleOfDarknessScenario().Name;

    [Test]
    public void ItClearsStraightThrough()
        => Assert.That(Phase.Run.Passed, Phase.Run.ToString());

    [Test]
    public void TheOracleOfDarknessPlaysTheWholePhaseAsOnePart()
        => Assert.That(Phase.Parts, Is.EqualTo(new[] { Oracle }));

    [Test]
    public void OneOraclePlaysThePhaseThrough()
        => Assert.That(Phase.Rows.Count(r => r.Kind == "spawn" && r.Id == BNpcBaseId.OracleP3), Is.EqualTo(1));

    [TestCase(ActionId.HellsJudgment, 26.77f)]
    [TestCase(ActionId.UltimateRelativity, 35.03f)]
    [TestCase(ActionId.ShellCrusherCast, 89.84f)]
    [TestCase(ActionId.ShockwavePulsar, 96.29f)]
    [TestCase(ActionId.BlackHalo, 104.42f)]
    [TestCase(ActionId.SpellInWaitingRefrain, 116.79f)]
    [TestCase(ActionId.DarkWaterCast, 121.93f)]
    [TestCase(ActionId.ApocalypseCast, 130.07f)]
    [TestCase(ActionId.SpiritTakerCast, 136.19f)]
    [TestCase(ActionId.DarkEruptionCast, 145.75f)]
    [TestCase(ActionId.DarkestDanceCast, 153.43f)]
    [TestCase(ActionId.MemorysEnd, 174.48f)]
    public void TheCastStartsWhenRetailsDoes(uint actionId, float at)
        => Assert.That(Phase.FirstCast(Oracle, actionId) - Phase.PartStarts[0], Is.EqualTo(at).Within(0.15f), Phase.Describe(r => r.Kind == "cast"));

    [Test]
    public void ShockwavePulsarIsCastTwice()
    {
        var casts = Phase.Rows.Where(r => r.Kind == "cast" && r.Id == ActionId.ShockwavePulsar).Select(r => r.At - Phase.PartStarts[0]).ToList();
        Assert.That(casts, Is.EqualTo(new[] { 96.29f, 165.81f }).Within(0.15f));
    }

    [Test]
    public void TheHourglassesAreHiddenOnceUltimateRelativityIsOver()
    {
        const string hide = "flags=0x80004";
        var hidden = Phase.Rows.Where(r => r.Kind == "map_effect" && r.Id >= MapEffect.RelativityFirstHourglass && r.Id < MapEffect.RelativityFirstHourglass + 8 && (r.Raw.GetValueOrDefault("detail") ?? "").EndsWith(hide, StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(hidden, Has.Count.EqualTo(8), Phase.Describe(r => r.Kind == "map_effect"));
            Assert.That(hidden.Select(r => r.At - Phase.PartStarts[0]), Is.All.EqualTo(96.15f).Within(0.15f));
        });
    }

    [Test]
    public void ThePhaseEndsAsTheOracleLeaves()
        => Assert.That(Phase.Rows.Where(r => r.Kind is "cast" or "ability").Max(r => r.At) - Phase.PartStarts[0], Is.LessThanOrEqualTo(FruP3OracleOfDarknessPractice.PhaseEnd));

    public static IEnumerable<TestCaseData> EveryStratAndPractice()
        => from strat in Enumerable.Range(0, new FruP3OracleOfDarknessScenario().AiStrats.Count)
           from practice in Enum.GetValues<FruP3Practice>()
           select new TestCaseData(strat, practice).SetName($"EveryStratClearsEveryPractice(strat {strat}, {practice})");

    [TestCaseSource(nameof(EveryStratAndPractice))]
    public void EveryStratClearsEveryPractice(int strat, FruP3Practice practice)
    {
        var run = ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), strat, 1,
            new ScenarioRunOptions { Overrides = o => ((FruP3OracleOfDarknessStateOverrides)o).Practice = practice });
        Assert.That(run.Passed, run.ToString());
    }
}
