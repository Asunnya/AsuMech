using AsuMech.Scenarios;

namespace AsuMech.Tests;

public class BattleCharaBudgetTests
{
    // Slots no scenario may take: leftovers of a run still despawning, multiplayer puppets, other plugins.
    private const int Headroom = 15;

    // Prints each strat's busiest moment, the local player included, busiest first.
    [Test]
    public void EveryScenarioLeavesRoomInTheClientsCharacterTable()
    {
        var peaks = new List<(string Run, int Peak)>();
        ScenarioCensus.EveryStrat((_, run, fake) => peaks.Add((run, fake.BattleCharas.Peak + 1)));
        foreach (var (run, peak) in peaks.OrderByDescending(p => p.Peak))
            TestContext.Out.WriteLine($"{peak,3} {run}");
        Assert.That(peaks.Where(p => p.Peak > FakeBattleCharas.SlotCount - Headroom), Is.Empty);
    }
}
