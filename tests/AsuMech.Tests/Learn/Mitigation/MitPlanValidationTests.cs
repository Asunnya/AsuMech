using System.Linq;
using AsuMech.Learn.Mitigation;
using NUnit.Framework;

namespace AsuMech.Tests.Learn.Mitigation;

// Every embedded plan stays importable: anchors resolve on the embedded timelines, every accepted
// action is in the catalog, and only the rows known to have no cast stay unresolved.
public class MitPlanValidationTests
{
    [Test]
    public void EmbeddedPlansExist()
        => Assert.That(MitTimelines.PlanNames(), Does.Contain("uwu-ethel-master"));

    [Test]
    public void AnchorsResolveAndAcceptedActionsAreKnown()
    {
        foreach (var name in MitTimelines.PlanNames())
        {
            var plan = MitTimelines.LoadPlan(name)!;
            foreach (var (scenarioType, scenario) in plan.Scenarios)
            {
                var timeline = MitTimelines.Load(scenarioType);
                Assert.That(timeline, Is.Not.Null, $"{name}: no timeline for {scenarioType}");
                foreach (var mech in scenario.Mechanics)
                {
                    if (mech.Anchor is { } a) Assert.That(timeline!.Find(a.Cast, a.Occurrence), Is.Not.Null, $"{name}/{scenarioType}: {mech.Label}");
                    foreach (var item in mech.Columns.Values.SelectMany(i => i))
                    foreach (var accept in item.Accept ?? [])
                        Assert.That(MitCatalog.Find(accept), Is.Not.Null, $"{name}/{scenarioType}: {mech.Label} accepts unknown {accept}");
                }
            }
        }
    }

    [Test]
    public void OnlyTheKnownRowsStayUnresolved()
    {
        foreach (var name in MitTimelines.PlanNames())
        {
            var plan = MitTimelines.LoadPlan(name)!;
            Assert.That(plan.UnknownUnresolved(), Is.Empty, name);
            Assert.That(plan.KnownUnresolved ?? [], Is.SubsetOf(plan.UnresolvedTexts()), $"{name}: a known row got resolved; drop it from knownUnresolved");
            foreach (var (scenarioType, scenario) in plan.Scenarios)
                Assert.That(scenario.Mechanics.Any(m => m.Anchor != null), $"{name}/{scenarioType} anchors nothing");
        }
    }

    // The sheet lists a fight's hits in order, so a row that lands before the one above it sits on the wrong cast.
    [Test]
    public void DancingMadRowsFollowTheFight()
    {
        foreach (var (scenarioType, scenario) in MitTimelines.LoadPlan("umad-ikuya")!.Scenarios)
        {
            var timeline = MitTimelines.Load(scenarioType)!;
            Assert.That(scenario.Mechanics.Where(m => m.Anchor != null).Select(m => timeline.Find(m.Anchor!.Cast, m.Anchor.Occurrence)!.Resolve), Is.Ordered, scenarioType);
        }
    }

    [TestCase("UmadP1OpeningScenario", 12)]
    [TestCase("UmadP1TeleTrouncingScenario", 3)]
    [TestCase("UmadP2TrinesScenario", 2)]
    [TestCase("UmadP3DecisiveBattleScenario", 4)]
    [TestCase("UmadP3LimitCutScenario", 6)]
    [TestCase("UmadP3BlackHoleScenario", 11)]
    public void EachDancingMadPartHoldsOnlyItsOwnRows(string scenarioType, int rows)
    {
        var mechanics = MitTimelines.LoadPlan("umad-ikuya")!.Scenarios[scenarioType].Mechanics;
        Assert.That(mechanics, Has.Count.EqualTo(rows));
        Assert.That(mechanics.Select(m => m.Anchor), Has.None.Null);
    }

    [TestCase("Seraphism", new[] { "Seraphism" })]
    [TestCase("Seraph", new[] { "Summon Seraph", "Consolation" })]
    public void SeraphAndSeraphismAreDifferentPresses(string written, string[] accepted)
        => Assert.That(MitAliases.Default.Resolve(written), Is.EqualTo(accepted));

    [Test]
    public void EveryColumnResolvesToSomethingForItsJobs()
    {
        var plan = MitTimelines.LoadPlan("uwu-ethel-master")!;
        var timeline = MitTimelines.Load("UwuP1GarudaScenario")!;
        foreach (var (column, job) in new[] { ("MT", "WAR"), ("OT", "PLD"), ("Scholar", "SCH"), ("Sage", "SGE"), ("White Mage", "WHM"), ("Astrologian", "AST"), ("Melee 1", "NIN"), ("Caster", "RDM") })
            Assert.That(MitPlanResolver.Resolve(plan.Scenarios["UwuP1GarudaScenario"], timeline, column, job), Is.Not.Empty, column);
    }
}
