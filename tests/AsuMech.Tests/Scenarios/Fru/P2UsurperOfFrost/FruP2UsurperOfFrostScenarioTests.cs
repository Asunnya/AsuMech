using System.Globalization;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

//    10.35  Quadruple Slap, the second at 16.98.
//    25.98  Mirror Image, Diamond Dust at 31.08.
//    78.40  Hallowed Ray, Mirror, Mirror at 90.02.
//   127.84  Light Rampant; its House of Light resolves at 170.79.
public class FruP2UsurperOfFrostScenarioTests
{
    private sealed record Row(float At, string Kind, uint Id);

    private static (ScenarioRun Run, List<Row> Rows) Play(P2Practice practice, int strat = 0, int seed = 1)
    {
        var rows = new List<Row>();
        var run = ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), strat, seed, new ScenarioRunOptions
        {
            Overrides = o => ((FruP2UsurperOfFrostStateOverrides)o).Practice = practice,
            Finished = fake => rows = fake.Timeline.Rows
                .Select(r => new Row(float.Parse(r["t"], CultureInfo.InvariantCulture), r["kind"], uint.TryParse(r.GetValueOrDefault("id"), out var id) ? id : 0))
                .ToList(),
        });
        return (run, rows);
    }

    private static (ScenarioRun Run, List<Row> Rows)? wholePhase;
    private static (ScenarioRun Run, List<Row> Rows) WholePhase => wholePhase ??= Play(P2Practice.WholePhase);

    private static float FirstCast(List<Row> rows, uint actionId) => rows.First(r => r.Kind == "cast" && r.Id == actionId).At;

    [Test]
    public void EveryStratClearsEveryPractice([Values] P2Practice practice, [Values(0, 1, 2)] int strat)
    {
        var (run, _) = Play(practice, strat, seed: 7);
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void OneUsurperLastsTheWholePhase()
        => Assert.That(WholePhase.Rows.Count(r => r.Kind == "spawn" && r.Id == BNpcBaseId.UsurperP2), Is.EqualTo(1));

    [TestCase(ActionId.QuadrupleSlap, 10.35f)]
    [TestCase(ActionId.QuadrupleSlapSecond, 16.98f)]
    [TestCase(ActionId.MirrorImage, 25.98f)]
    [TestCase(ActionId.DiamondDust, 31.08f)]
    [TestCase(ActionId.HallowedRayCast, 78.40f)]
    [TestCase(ActionId.MirrorMirror, 90.02f)]
    [TestCase(ActionId.LightRampant, 127.84f)]
    public void EachCastComesWhenRetailsDoes(uint actionId, float at)
        => Assert.That(FirstCast(WholePhase.Rows, actionId), Is.EqualTo(at).Within(0.1f));

    [Test]
    public void SheAutoAttacksHerTankBetweenTheMechanics()
    {
        var swings = WholePhase.Rows.Where(r => r.Kind == "ability" && r.Id == ActionId.UsurperAttack).Select(r => r.At).ToList();
        Assert.That(swings, Has.Count.GreaterThanOrEqualTo(13), string.Join(" ", swings));
        Assert.That(swings, Has.Some.InRange(20f, 24f), "after the slaps");
        Assert.That(swings, Has.Some.InRange(160f, 177f), "after Light Rampant");
    }

    private static System.Numerics.Vector2 WhereSheStandsWithAPersonHoldingHer(P2Practice practice, System.Numerics.Vector2 person, float at, PartyRole seat = PartyRole.MainTank)
    {
        var she = System.Numerics.Vector2.Zero;
        ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(At: FruP2UsurperOfFrostPractice.Of(practice).Start + 5f, TeleportTo: person)],
            Overrides = o => ((FruP2UsurperOfFrostStateOverrides)o).Practice = practice,
            StopAt = at + 0.5f,
            Probe = probe =>
            {
                if (seat == PartyRole.OffTank && probe.Crossed(FruP2UsurperOfFrostPractice.Of(practice).Start + 6f) && probe.Member(seat) is { } provoker) probe.World.Children.OfType<AsuMech.Core.SimObjects.SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.UsurperP2)?.Provoke(provoker);
                if (probe.Crossed(at) && probe.World.Children.OfType<AsuMech.Core.SimObjects.SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.UsurperP2) is { } usurper) she = new(usurper.Position.X, usurper.Position.Z);
            },
        });
        return she;
    }

    [Test]
    public void SheClosesOnAPersonHoldingHerThroughTheSlaps()
    {
        var she = WhereSheStandsWithAPersonHoldingHer(P2Practice.QuadrupleSlap, new(0f, -17f), at: 16f);
        Assert.That(she.X, Is.EqualTo(0f).Within(0.5f));
        Assert.That(she.Y, Is.EqualTo(-8.6f).Within(0.5f));
    }

    [Test]
    public void APersonHoldingHerDragsHerToTheKick()
    {
        var she = WhereSheStandsWithAPersonHoldingHer(P2Practice.MirrorMirror, new(0f, 17f), at: 100.67f);
        Assert.That(System.Numerics.Vector2.Distance(she, new(0f, 17f)), Is.EqualTo(8.4f).Within(0.5f));
    }

    [Test]
    public void APersonWhoProvokesHerDragsHerToo()
    {
        var she = WhereSheStandsWithAPersonHoldingHer(P2Practice.MirrorMirror, new(0f, 17f), at: 100.67f, seat: PartyRole.OffTank);
        Assert.That(System.Numerics.Vector2.Distance(she, new(0f, 17f)), Is.EqualTo(8.4f).Within(0.5f));
    }

    [Test]
    public void APersonDraggingHerToTheWrongSpotGetsTheBotsBesideHerKicked()
    {
        var run = ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MainTank,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(At: 81.17f, TeleportTo: new(0f, 17f))],
            Overrides = o => ((FruP2UsurperOfFrostStateOverrides)o).Practice = P2Practice.MirrorMirror,
        });
        Assert.That(run.Deaths.Where(d => d.ActionId == ActionId.ScytheKick).Select(d => d.Role), Has.Some.Not.EqualTo(PartyRole.MainTank), run.ToString());
    }

    [Test]
    public void APracticePlaysItsMechanicAloneFromItsOwnStart()
    {
        var (run, rows) = Play(P2Practice.MirrorMirror);
        Assert.That(run.Passed, run.ToString());
        Assert.That(rows.Any(r => r.Kind == "cast" && r.Id is ActionId.QuadrupleSlap or ActionId.MirrorImage or ActionId.LightRampant), Is.False);
        Assert.That(FirstCast(rows, ActionId.HallowedRayCast), Is.EqualTo(78.40f).Within(0.1f));
    }

    [Test]
    public void APracticeStartsTheTrackWhereRetailIsThen()
    {
        var scenario = new FruP2UsurperOfFrostScenario { SelectedSection = (int)P2Practice.LightRampant };
        Assert.That(scenario.BgmSecondsAtStart, Is.EqualTo(124.84f));
    }
}
