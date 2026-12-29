using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using AsuMech.Scenarios.Top.P1ProgramLoop;
using AsuMech.Scenarios.Top.P3HelloWorld;
using AsuMech.Scenarios.Top.P3Intermission;
using AsuMech.Scenarios.Top.P3Monitors;
using AsuMech.Scenarios.Top.P5Omega;
using AsuMech.Scenarios.Ucob.P3Quickmarch;
using AsuMech.Scenarios.Ucob.P3SeventhUmbralEra;

namespace AsuMech.Tests.Core.Game;

public class FightChainTests
{
    private static readonly ScenarioCatalog Catalog = ScenarioCatalog.Create();

    private static RunScenarioParams Params(IScenario scenario, int? strat)
        => new(scenario, new LocalPartyProvider(), strat, 0);

    private static IScenario Of<T>() => Catalog.Scenarios.Single(s => s is T);

    [Test]
    public void AFightStartsAtItsFirstScenarioWhicheverIsPicked()
    {
        var first = FightChain.First(Catalog, Params(Of<TopP5OmegaScenario>(), 0));
        Assert.That(first?.Scenario, Is.InstanceOf<TopP1ProgramLoopScenario>());
        Assert.That(first!.Continued, Is.False);
    }

    [TestCaseSource(nameof(Fights))]
    public void NextWalksTheFightInOrderAndStopsAtItsEnd(IZone zone)
    {
        var fight = Catalog.FightOf(zone);
        var played = new List<IScenario>();
        for (var p = FightChain.First(Catalog, Params(fight[0], 0)); p is not null; p = FightChain.Next(Catalog, p))
        {
            played.Add(p.Scenario);
            Assert.That(p.Continued, Is.EqualTo(played.Count > 1));
            Assert.That(p.SelectedAi, Is.Not.Null);
        }
        Assert.That(played, Is.EqualTo(fight.Where(s => s.AiStrats.Count > 0 && s.InWholeRun).ToList()));
    }

    [Test]
    public void SoloSkipsTheScenariosThatNeedAParty()
    {
        foreach (var zone in Catalog.Zones)
        {
            var fight = Catalog.FightOf(zone);
            var played = new List<IScenario>();
            for (var p = FightChain.First(Catalog, Params(fight[0], null)); p is not null; p = FightChain.Next(Catalog, p))
                played.Add(p.Scenario);
            Assert.That(played, Is.EqualTo(fight.Where(s => s.SupportsSolo && s.InWholeRun).ToList()), zone.Name);
        }
    }

    [Test]
    public void TheNextScenarioKeepsTheStratOfTheSameName()
    {
        foreach (var scenario in Catalog.Scenarios)
            for (var i = 0; i < scenario.AiStrats.Count; i++)
                Assert.That(FightChain.StratFor(scenario, scenario.AiStrats[i]), Is.EqualTo(Index(scenario, scenario.AiStrats[i].Name)));
    }

    [Test]
    public void APickedStratComesBackAfterAPartThatLacksIt()
    {
        var p1 = Of<TopP1ProgramLoopScenario>();
        var picked = FightChain.First(Catalog, Params(p1, Index(p1, "NA (automarkers)")));
        var p = picked;
        while (p is not null && p.Scenario is not TopP3MonitorsScenario) p = FightChain.Next(Catalog, p);
        Assert.That(p!.Scenario.AiStrats[p.SelectedAi!.Value].Name, Is.EqualTo("NA (automarkers)"));
    }

    [Test]
    public void AVariantCarriesOnAsItsPlainStratAndComesBack()
    {
        var intermission = Of<TopP3IntermissionScenario>();
        var helloWorld = Of<TopP3HelloWorldScenario>();
        var monitors = Of<TopP3MonitorsScenario>();
        var am = intermission.AiStrats[Index(intermission, "LPDU (automarkers)")];
        var plain = FightChain.StratFor(helloWorld, am, am.Name)!.Value;
        Assert.That(helloWorld.AiStrats[plain].Name, Is.EqualTo("LPDU"));
        Assert.That(monitors.AiStrats[FightChain.StratFor(monitors, helloWorld.AiStrats[plain], am.Name)!.Value].Name, Is.EqualTo(am.Name));
    }

    // A strat's variant changes with the phase: "OCE (PF)", "OCE (Easthogg)", "Tuufless (Elemental) 1211".
    [TestCase(typeof(AsuMech.Scenarios.Dsr.P1Knights.DsrP1KnightsScenario), "OCE (PF)", "OCE")]
    [TestCase(typeof(AsuMech.Scenarios.Tea.P1LivingLiquid.TeaP1LivingLiquidScenario), "Tuufless (Elemental)", "Tuufless")]
    public void RunToEndStaysInTheStratsFamily(Type first, string strat, string family)
    {
        var opener = Catalog.Scenarios.Single(s => s.GetType() == first);
        var strats = new List<string>();
        for (var p = FightChain.First(Catalog, Params(opener, Index(opener, strat))); p is not null; p = FightChain.Next(Catalog, p))
            strats.Add(p.Scenario.AiStrats[p.SelectedAi!.Value].Name);
        Assert.That(strats, Has.Count.GreaterThan(4).And.All.StartsWith(family), string.Join(", ", strats));
    }

    [Test]
    public void TheDutyCommencesOnceInAWholePhase()
    {
        var started = 0;
        var commenced = 0;
        var run = ScenarioRun.Execute(typeof(TopP1ProgramLoopScenario), 0, 1, new ScenarioRunOptions
        {
            WholePhase = true,
            Started = _ => started++,
            Finished = fake => commenced = fake.Timeline.Rows.Count(r => r["kind"] == "commence"),
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That((started, commenced), Is.EqualTo((2, 1)));
    }

    [Test]
    public void LoopAndRunToEndExcludeEachOther()
    {
        var loop = new PracticeLoop(new AsuMech.Core.Game.Game()) { RunToEnd = true };
        loop.AutoRestart = true;
        Assert.That(loop.RunToEnd, Is.False);
        loop.RunToEnd = true;
        Assert.That(loop.AutoRestart, Is.False);
    }

    [Test]
    public void AutoRestartRollsTheRunAgain()
    {
        var last = new RunScenarioParams(Catalog.Scenarios[0], null!, 0, 0, Seed: 42);
        var next = PracticeLoop.Restart(last);
        Assert.Multiple(() =>
        {
            Assert.That(next.Seed, Is.Null);
            Assert.That(next with { Seed = 42 }, Is.EqualTo(last));
        });
    }

    [Test]
    public void WaymarksChangedMidRunHoldForTheNextRunOfThatFightOnly()
    {
        var run = Params(Of<TopP5OmegaScenario>(), 0);
        var other = Catalog.Zones.First(z => z != run.Scenario.Phase.Zone);
        Assert.Multiple(() =>
        {
            Assert.That(PracticeLoop.WithWaymarks(run, run.Scenario.Phase.Zone, 1), Is.EqualTo(run with { SelectedWaymark = 1 }));
            Assert.That(PracticeLoop.WithWaymarks(run, other, 1), Is.EqualTo(run));
            Assert.That(PracticeLoop.WithWaymarks(null, other, 1), Is.Null);
        });
    }

    [Test]
    public void WholePhaseExcludesLoopAndRunToEnd()
    {
        var loop = new PracticeLoop(new AsuMech.Core.Game.Game()) { RunToEnd = true };
        loop.WholePhase = true;
        Assert.That(loop.RunToEnd, Is.False);
        loop.AutoRestart = true;
        Assert.That(loop.WholePhase, Is.False);
        loop.WholePhase = true;
        loop.RunToEnd = true;
        Assert.That(loop.WholePhase, Is.False);
    }

    [Test]
    public void APartSetToContinueGoesOnToTheNextPartOnly()
    {
        var game = new AsuMech.Core.Game.Game();
        var loop = new PracticeLoop(game);
        var seventh = game.Catalog.Scenarios.OfType<UcobP3SeventhUmbralEraScenario>().Single();
        Assert.That(loop.Following(Params(seventh, 1)), Is.Null);

        ((UcobP3SeventhUmbralEraStateOverrides)seventh.SettingsOverrides).ContinueIntoQuickmarch = true;
        var next = loop.Following(Params(seventh, 1));
        Assert.That(next?.Scenario, Is.InstanceOf<UcobP3QuickmarchScenario>());
        Assert.That(next!.Continued && next.SelectedAi == 1);
        Assert.That(loop.Following(next), Is.Null);
    }

    [TestCaseSource(nameof(SplitPhases))]
    public void AWholePhasePlaysItsPartsAndStops(IScenario picked)
    {
        var parts = Catalog.PartsOf(picked);
        var started = new List<string>();
        var run = ScenarioRun.Execute(picked.GetType(), 0, 1, new ScenarioRunOptions
        {
            WholePhase = true,
            PlayerRole = PartyRole.MainTank,
            Started = s => started.Add(s.Name),
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(started, Is.EqualTo(parts.Where(s => s.AiStrats.Count > 0 && s.InWholeRun).Select(s => s.Name).ToList()));
    }

    private static IEnumerable<IScenario> SplitPhases()
        => Catalog.Zones.SelectMany(Catalog.PhaseGroupsOf).Where(g => g.Count > 1).Select(g => g.Last(s => s.AiStrats.Count > 0 && s.InWholeRun));

    [TestCaseSource(nameof(Fights))]
    public void AWholeFightClearsAsOneRun(IZone zone)
    {
        var fight = Catalog.FightOf(zone);
        var started = new List<string>();
        var run = ScenarioRun.Execute(fight[0].GetType(), 0, 1, new ScenarioRunOptions
        {
            RunToEnd = true,
            PlayerRole = PartyRole.MainTank,
            Started = s => started.Add(s.Name),
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(started, Is.EqualTo(fight.Where(s => s.AiStrats.Count > 0 && s.InWholeRun).Select(s => s.Name).ToList()));
    }

    [Test]
    public void RunToEndPlaysEverySectionedScenarioWhole()
    {
        var started = new List<IScenario>();
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), 0, 1, new ScenarioRunOptions
        {
            RunToEnd = true,
            PlayerRole = PartyRole.MainTank,
            Overrides = o => ((TeaP3AlexanderPrimeStateOverrides)o).Practice = P3Practice.Wormhole,
            Started = started.Add,
            Probe = p => Assert.That(p.Game.ActiveScenario is not ISectionedScenario { SelectedSection: not 0 }, $"{p.Game.ActiveScenario?.Name} not whole"),
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(started.OfType<ISectionedScenario>().Count(), Is.EqualTo(2));
    }

    private static IEnumerable<IZone> Fights() => Catalog.Zones;

    private static int Index(IScenario scenario, string name)
    {
        for (var i = 0; i < scenario.AiStrats.Count; i++)
            if (scenario.AiStrats[i].Name == name) return i;
        return -1;
    }

    [Test]
    public void DsrRunToEndStaysOnLpdu()
    {
        var p1 = Of<AsuMech.Scenarios.Dsr.P1Knights.DsrP1KnightsScenario>();
        var strats = new List<string>();
        for (var p = FightChain.First(Catalog, Params(p1, Index(p1, "LPDU (PF)"))); p is not null; p = FightChain.Next(Catalog, p))
            strats.Add(p.Scenario.AiStrats[p.SelectedAi!.Value].Name);
        Assert.That(strats, Has.Count.GreaterThan(6).And.All.StartsWith("LPDU"), string.Join(", ", strats));
    }
}
