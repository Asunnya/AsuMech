using System.Globalization;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

//     9.85  Materialization, the Oracle at 17.46, Darklit Dragonsong at 33.56, Hallowed Wings at 52.76.
//    70.36  Akh Morn, Morn Afah at 78.51, Crystallize Time from 88.57, the second Morn Afah at 161.20.
//   170.38  the enrage. 180.22  the two fade, are back side by side at 183.66, and the Usurper's farewell is at 188.88.
public class FruP4UsurperAndOracleScenarioTests
{
    private const string ActionTimeline = "0x197";

    private static (ScenarioRun Run, List<Dictionary<string, string>> Rows) Play(FruP4Practice practice, int strat = 0, int seed = 1)
    {
        var rows = new List<Dictionary<string, string>>();
        var run = ScenarioRun.Execute(typeof(FruP4UsurperAndOracleScenario), strat, seed, new ScenarioRunOptions
        {
            Overrides = o => ((FruP4UsurperAndOracleStateOverrides)o).Practice = practice,
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
        return (run, rows);
    }

    private static (ScenarioRun Run, List<Dictionary<string, string>> Rows)? wholePhase;
    private static (ScenarioRun Run, List<Dictionary<string, string>> Rows) WholePhase => wholePhase ??= Play(FruP4Practice.WholePhase);

    private static float At(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);
    private static float Cell(Dictionary<string, string> row, string column) => float.Parse(row[column], CultureInfo.InvariantCulture);
    private static bool Row(Dictionary<string, string> row, string kind, params uint[] ids) => row["kind"] == kind && ids.Any(id => row["id"] == id.ToString());
    private static string Usurper(List<Dictionary<string, string>> rows) => rows.First(r => Row(r, "spawn", BNpcBaseId.UsurperP4))["actor"];

    [Test]
    public void EveryStratClearsEveryPractice([Values] FruP4Practice practice, [Values(0, 1, 2, 3, 4)] int strat)
    {
        var (run, _) = Play(practice, strat, seed: 7);
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void OneUsurperAndOneOracleLastTheWholePhase()
        => Assert.Multiple(() =>
        {
            Assert.That(WholePhase.Rows.Count(r => Row(r, "spawn", BNpcBaseId.UsurperP4)), Is.EqualTo(1));
            Assert.That(WholePhase.Rows.Count(r => Row(r, "spawn", BNpcBaseId.OracleP4)), Is.EqualTo(1));
        });

    [TestCase(9.85f, ActionId.Materialization)]
    [TestCase(33.56f, ActionId.DarklitDragonsong)]
    [TestCase(52.76f, ActionId.HallowedWingsLeft, ActionId.HallowedWingsRight)]
    [TestCase(70.36f, ActionId.AkhMornUsurper)]
    [TestCase(78.51f, ActionId.MornAfahUsurper)]
        public void EachCastComesWhenRetailsDoes(float at, params uint[] actionIds)
        => Assert.That(At(WholePhase.Rows.First(r => Row(r, "cast", actionIds))), Is.EqualTo(at).Within(0.1f));

    [Test]
    public void TheSecondMornAfahComesWhenRetailsDoes()
        => Assert.That(At(WholePhase.Rows.Last(r => Row(r, "cast", ActionId.MornAfahUsurper))), Is.EqualTo(161.2f).Within(0.1f));

    [Test]
    public void SheAutoAttacksHerTankBeforeTheSong()
    {
        var swings = WholePhase.Rows.Where(r => Row(r, "ability", ActionId.UsurperDragonAttack)).Select(At).ToList();
        Assert.That(swings, Has.Some.InRange(26.5f, 31f), string.Join(" ", swings));
    }

    [Test]
    public void SheCastsHallowedWingsFromTheCentreFacingNorth()
    {
        var wings = WholePhase.Rows.First(r => Row(r, "cast", ActionId.HallowedWingsLeft, ActionId.HallowedWingsRight));
        Assert.That(wings["actor"], Is.EqualTo(Usurper(WholePhase.Rows)));
        Assert.That(MathF.Abs(Cell(wings, "rot")), Is.EqualTo(MathF.PI).Within(0.01f));
    }

    [Test]
    public void SheNeitherTurnsNorWalksFromHerJumpToTheCentreUntilAkhMorn()
    {
        var usurper = Usurper(WholePhase.Rows);
        var planted = WholePhase.Rows.Where(r => r["actor"] == usurper && At(r) is > 33.1f and < 67.8f).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(planted.Where(r => r["kind"] == "move").Select(At), Is.Empty, "she walked");
            Assert.That(planted.Where(r => r["kind"] is "cast" or "ability" && r["rot"] != "").Select(r => MathF.Abs(Cell(r, "rot"))),
                Is.Not.Empty.And.All.EqualTo(MathF.PI).Within(0.01f), "she turned");
        });
    }

    [Test]
    public void TheDarklitTabOpensTenSecondsBeforeAkhRhai()
    {
        Assert.That(FruP4UsurperAndOraclePractice.Of(FruP4Practice.DarklitDragonsong).Start, Is.EqualTo(13.46f));
        var (run, rows) = Play(FruP4Practice.DarklitDragonsong);
        Assert.That(run.Passed, run.ToString());
        Assert.That(rows.Any(r => Row(r, "cast", ActionId.Materialization)), Is.False);
        Assert.That(At(rows.First(r => Row(r, "cast", ActionId.DarklitDragonsong))), Is.EqualTo(33.56f).Within(0.1f));
    }

    [Test]
    public void TheMaterializationTabStillRunsToTheFragment()
        => Assert.That(FruP4UsurperAndOraclePractice.RunEnd(FruP4Practice.Materialization), Is.GreaterThan(FruP4UsurperAndOracleState.FragmentAt));

    [TestCase(0x1Cu, 1.6f)]
    [TestCase(0x1Du, 9.7f)]
    [TestCase(0x5u, 18.86f)]
    [TestCase(0x6u, 33.46f)]
    [TestCase(0x7u, 41.56f)]
    [TestCase(0x8u, 46.56f)]
    [TestCase(0x9u, 52.46f)]
    [TestCase(0x35u, 70.26f)]
    [TestCase(0x36u, 185.76f)]
    public void EachLineIsSpokenWhenRetailsIs(uint line, float at)
    {
        var said = WholePhase.Rows
            .Where(r => r["kind"] == "director" && r["id"] == "0x80000027" && Convert.ToUInt32(r["detail"]["values=".Length..].Split(',')[0], 16) == line)
            .Select(At).ToList();
        Assert.That(said, Has.Count.EqualTo(1));
        Assert.That(said[0], Is.EqualTo(at).Within(0.05f));
    }

    [TestCase(ActionId.AbsoluteZeroEnrage)]
    [TestCase(ActionId.MemorysEndEnrage)]
    public void TheEnrageRunsItsWholeBarAndNeverLands(uint enrage)
    {
        var bar = WholePhase.Rows.Single(r => Row(r, "cast", enrage));
        var fade = WholePhase.Rows.Last(r => r["kind"] == "ac" && r["id"] == ActionTimeline && r["actor"] == bar["actor"]
            && r["p"].Split(',')[0] is var played && (played == $"0x{TimelineId.UsurperHide:X}" || played == $"0x{TimelineId.OracleHide:X}"));
        Assert.Multiple(() =>
        {
            Assert.That(At(bar), Is.EqualTo(170.38f).Within(0.05f));
            Assert.That(At(fade) - At(bar), Is.GreaterThan(9.7f));
            Assert.That(WholePhase.Rows.Any(r => Row(r, "ability", enrage)), Is.False, "it landed");
        });
    }

    [Test]
    public void HerReturnForTheFirstWaveRunsOutFiveSecondsBeforeTheSecond()
    {
        var returns = WholePhase.Rows.Where(r => Row(r, "status_gain", StatusId.UsurperReturn)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(returns.Select(At), Is.EqualTo(new[] { 117.87f, 123.87f }).Within(0.05f));
            Assert.That(returns.Select(r => r["detail"].Split(' ')[0]), Is.EqualTo(new[] { "dur=23.0", "dur=22.0" }));
        });
    }

    [Test]
    public void TheEnrageIsLeftOutOfTheCrystallizeTimeTab()
        => Assert.That(Play(FruP4Practice.CrystallizeTime).Rows.Any(r => Row(r, "cast", ActionId.AbsoluteZeroEnrage, ActionId.MemorysEndEnrage)), Is.False);

    [Test]
    public void TheTwoFadeThenReturnSideBySideForTheFarewell()
    {
        var usurper = Usurper(WholePhase.Rows);
        var hide = WholePhase.Rows.Last(r => r["kind"] == "ac" && r["id"] == ActionTimeline && r["actor"] == usurper && r["p"].Split(',')[0] == $"0x{TimelineId.UsurperHide:X}");
        var farewell = WholePhase.Rows.Single(r => Row(r, "ability", ActionId.UsurperFarewell));
        Assert.Multiple(() =>
        {
            Assert.That(At(hide), Is.EqualTo(180.22f).Within(0.05f));
            Assert.That(At(farewell), Is.EqualTo(188.88f).Within(0.05f));
            Assert.That(Cell(farewell, "x"), Is.EqualTo(94.5f).Within(0.05f));
            Assert.That(Cell(farewell, "z"), Is.EqualTo(100f).Within(0.05f));
        });
    }

    [Test]
    public void TheFarewellIsLeftOutOfTheCrystallizeTimeTab()
    {
        var (_, rows) = Play(FruP4Practice.CrystallizeTime);
        Assert.That(rows.Any(r => Row(r, "ability", ActionId.UsurperFarewell)), Is.False);
        Assert.That(rows.Where(r => r["kind"] is "cast" or "ability").Max(At), Is.LessThan(FruP4UsurperAndOraclePractice.CrystallizeTimeEnd + 2f));
    }
}
