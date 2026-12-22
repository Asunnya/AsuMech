using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Tea.I1LimitCut;
using AsuMech.Scenarios.Tea.I2TemporalStasis;
using AsuMech.Scenarios.Tea.P1LivingLiquid;
using AsuMech.Scenarios.Tea.P2BjCc;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using AsuMech.Scenarios.Tea.P4PerfectAlexander;

namespace AsuMech.Tests;

public class TeaLpduStratTests
{
    private const string Lpdu = "EU · LPDU";

    private static readonly Type[] Phases =
    [
        typeof(TeaP1LivingLiquidScenario), typeof(TeaI1LimitCutScenario), typeof(TeaP2BjCcScenario),
        typeof(TeaI2TemporalStasisScenario), typeof(TeaP3AlexanderPrimeScenario), typeof(TeaP4PerfectAlexanderScenario),
    ];

    public static int StratOf(Type phase)
    {
        var strats = ((IScenario)Activator.CreateInstance(phase)!).AiStrats;
        return Enumerable.Range(0, strats.Count).Single(i => strats[i].Name == Lpdu);
    }

    [TestCaseSource(nameof(Phases))]
    public void EveryPhaseListsLpduUnderEuAndLeavesNoStratWithoutARegion(Type phase)
    {
        var strats = ((IScenario)Activator.CreateInstance(phase)!).AiStrats;
        Assert.Multiple(() =>
        {
            Assert.That(strats[StratOf(phase)].Group, Is.EqualTo("EU"));
            Assert.That(strats[0].Group, Is.EqualTo("NA"), "the default stays the NA strat");
            Assert.That(strats.Where(s => s.Group is null).Select(s => s.Name), Is.Empty);
            Assert.That(strats.Where(s => s.Name.StartsWith("Tuufless")).Select(s => s.Group), Is.All.EqualTo("JP"));
        });
    }

    [Test]
    public void LpduClearsFromEverySeat([ValueSource(nameof(Phases))] Type phase, [Values] PartyRole player)
    {
        var run = ScenarioRun.Execute(phase, StratOf(phase), 4100 + (int)player, new ScenarioRunOptions { PlayerRole = player });
        Assert.That(run.Passed, run.ToString);
    }
}
