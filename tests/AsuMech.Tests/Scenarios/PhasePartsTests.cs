using System.Linq;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P1Fatebreaker;
using NUnit.Framework;

namespace AsuMech.Tests.Scenarios;

public class PhasePartsTests
{
    private static readonly ScenarioCatalog Catalog = ScenarioCatalog.Create();

    [Test]
    public void AnUltimatesSplitPhaseIsOneEntryHoldingItsParts()
    {
        var split = Catalog.Zones.Where(z => z.Category == "Ultimate").SelectMany(Catalog.PhaseGroupsOf).Where(g => g.Count > 1).ToList();
        Assert.That(split, Is.Not.Empty);
        foreach (var parts in split)
            foreach (var part in parts)
                Assert.That(Catalog.PartsOf(part), Is.EqualTo(parts), part.Name);
    }

    [Test]
    public void AFightOfWholePhaseScenariosHasOneEntryPerPhase()
    {
        var fru = Catalog.Scenarios.OfType<FruP1FatebreakerScenario>().Single().Phase.Zone;
        var groups = Catalog.PhaseGroupsOf(fru);
        Assert.That(groups.Select(g => g[0].Phase.Name), Is.EqualTo(new[] { "P1", "P2", "P3", "P4", "P5" }));
        Assert.That(groups.Select(g => g.Count), Is.All.EqualTo(1));
    }

    [Test]
    public void EveryScenarioIsInExactlyOnePartListInFightOrder()
    {
        foreach (var zone in Catalog.Zones)
            Assert.That(Catalog.PhaseGroupsOf(zone).SelectMany(g => g), Is.EqualTo(Catalog.FightOf(zone)), zone.Name);
        foreach (var scenario in Catalog.Scenarios)
            Assert.That(Catalog.PartsOf(scenario), Does.Contain(scenario));
    }

    [Test]
    public void ASavageFightKeepsOneEntryPerScenario()
    {
        foreach (var zone in Catalog.Zones.Where(z => z.Category != "Ultimate"))
            Assert.That(Catalog.PhaseGroupsOf(zone).All(g => g.Count == 1), zone.Name);
    }
}
