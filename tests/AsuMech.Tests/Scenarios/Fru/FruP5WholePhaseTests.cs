using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Fru.P5Pandora;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

public class FruP5WholePhaseTests
{
    private static WholePhaseTimeline? recorded;
    private static WholePhaseTimeline Phase => recorded ??= WholePhaseTimeline.Record(typeof(FruP5PandoraScenario));
    private static readonly string Pandora = new FruP5PandoraScenario().Name;

    private static List<float> Casts(uint actionId) => Seen("cast", actionId);

    private static List<float> Seen(string kind, uint actionId)
        => Phase.Rows.Where(r => r.Kind == kind && r.Id == actionId).Select(r => r.At - Phase.PartStarts[0]).ToList();

    [Test]
    public void ItClearsStraightThrough()
        => Assert.That(Phase.Run.Passed, Phase.Run.ToString());

    [Test]
    public void PandoraPlaysTheWholePhaseAsOnePart()
        => Assert.That(Phase.Parts, Is.EqualTo(new[] { Pandora }));

    [Test]
    public void OnePandoraPlaysThePhaseThrough()
        => Assert.That(Phase.Rows.Count(r => r.Kind == "spawn" && r.Id == BNpcBaseId.Pandora), Is.EqualTo(1));

    [Test]
    public void FulgentBladeIsCastThreeTimesWhenRetailsIs()
        => Assert.That(Casts(ActionId.FulgentBlade), Is.EqualTo(new[] { 5.26f, 118.5f, 209.12f }).Within(0.15f));

    [Test]
    public void ParadiseRegainedIsCastTwiceWhenRetailsIs()
        => Assert.That(Casts(ActionId.ParadiseRegained), Is.EqualTo(new[] { 42.45f, 159.78f }).Within(0.15f));

    [Test]
    public void PolarizingStrikesComesSoonerAfterTheSecondParadiseRegained()
        => Assert.That(Casts(ActionId.PolarizingStrikes), Is.EqualTo(new[] { 71.48f, 183.47f }).Within(0.15f));

    [Test]
    public void PandorasBoxIsCastWhenRetailsIs()
        => Assert.That(Casts(ActionId.PandorasBox), Is.EqualTo(new[] { 100.3f }).Within(0.15f));

    [Test]
    public void ParadiseLostIsCastWhenRetailsIs()
        => Assert.That(Casts(ActionId.ParadiseLost), Is.EqualTo(new[] { 250.52f }).Within(0.15f));

    [Test]
    public void SheSwingsAtHerTanksBetweenTheMechanics()
    {
        var swings = Seen("ability", ActionId.PandoraAttack);
        Assert.Multiple(() =>
        {
            Assert.That(swings, Has.Count.GreaterThanOrEqualTo(15), string.Join(" ", swings));
            Assert.That(swings, Has.Some.EqualTo(3.12f).Within(0.15f), "before the first Fulgent Blade");
            Assert.That(swings, Has.Some.InRange(125f, 141f), "after the second Fulgent Blade");
            Assert.That(swings, Has.Some.InRange(216f, 232f), "after the third Fulgent Blade");
            Assert.That(swings, Has.None.GreaterThan(250.52f), "none under Paradise Lost");
        });
    }

    [Test]
    public void ThePhaseEndsAfterTheEnrageCastRunsOut()
        => Assert.That(Phase.Rows.Where(r => r.Kind is "cast" or "ability").Max(r => r.At) - Phase.PartStarts[0], Is.LessThanOrEqualTo(FruP5PandoraPractice.PhaseEnd));

    [Test]
    public void SheKeepsTheCentreAndFollowsNoOne()
    {
        var farthest = 0f;
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MainTank,
            Probe = p =>
            {
                if (p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.Pandora) is { } pandora)
                    farthest = MathF.Max(farthest, new Vector2(pandora.Position.X, pandora.Position.Z).Length());
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString());
            Assert.That(farthest, Is.LessThan(0.1f));
        });
    }

    public static IEnumerable<TestCaseData> EveryStratAndPractice()
        => from strat in Enumerable.Range(0, new FruP5PandoraScenario().AiStrats.Count)
           from practice in Enum.GetValues<FruP5Practice>()
           select new TestCaseData(strat, practice).SetName($"EveryStratClearsEveryPractice(strat {strat}, {practice})");

    [TestCaseSource(nameof(EveryStratAndPractice))]
    public void EveryStratClearsEveryPractice(int strat, FruP5Practice practice)
    {
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), strat, 1,
            new ScenarioRunOptions { Overrides = o => ((FruP5PandoraStateOverrides)o).Practice = practice });
        Assert.That(run.Passed, run.ToString());
    }
}
