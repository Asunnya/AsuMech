using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Tea;
using AsuMech.Scenarios.Tea.I1LimitCut;
using AsuMech.Scenarios.Tea.I2TemporalStasis;
using AsuMech.Scenarios.Tea.P1LivingLiquid;
using AsuMech.Scenarios.Tea.P2BjCc;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using AsuMech.Scenarios.Tea.P4PerfectAlexander;

namespace AsuMech.Tests;

public class TeaKrStratTests
{
    private const string Kr = "KR";

    private static readonly Type[] Phases =
    [
        typeof(TeaP1LivingLiquidScenario), typeof(TeaI1LimitCutScenario), typeof(TeaP2BjCcScenario),
        typeof(TeaI2TemporalStasisScenario), typeof(TeaP3AlexanderPrimeScenario), typeof(TeaP4PerfectAlexanderScenario),
    ];

    private static IReadOnlyList<IScenarioAi> StratsOf(Type phase) => ((IScenario)Activator.CreateInstance(phase)!).AiStrats;

    public static int StratOf(Type phase)
    {
        var strats = StratsOf(phase);
        return Enumerable.Range(0, strats.Count).Single(i => strats[i].Name == Kr);
    }

    public static Dictionary<PartyRole, Vector2> SpotsAt<TScenario, TOverrides>(float time, int seed, Action<TOverrides>? pin = null, PartyRole player = PartyRole.CasterDps)
        where TScenario : IScenario
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(TScenario), StratOf(typeof(TScenario)), seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = time + 0.5f,
            Overrides = o => pin?.Invoke((TOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(time)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return at;
    }

    // Last, so the strat index a saved setting or a peer names keeps its strat.
    [TestCaseSource(nameof(Phases))]
    public void EveryPhaseListsKrLastInItsOwnRegion(Type phase)
    {
        var strats = StratsOf(phase);
        Assert.Multiple(() =>
        {
            Assert.That(StratOf(phase), Is.EqualTo(strats.Count - 1));
            Assert.That(strats[^1].Group, Is.EqualTo(Kr));
        });
    }

    [Test]
    public void KrClearsFromEverySeat([ValueSource(nameof(Phases))] Type phase, [Values] PartyRole player)
    {
        var run = ScenarioRun.Execute(phase, StratOf(phase), 5100 + (int)player, new ScenarioRunOptions { PlayerRole = player });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheZoneOffersTheKrWaymarks()
    {
        var layout = new TeaZone().WaymarkPresets.Single(l => l.Name == Kr);
        Assert.That(layout.Markers.Select(w => w.Slot), Is.Unique);
        Assert.That(layout.Markers, Has.Count.EqualTo(8));
    }
}
