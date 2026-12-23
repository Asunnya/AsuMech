using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr.P6DoubleDragons;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;

namespace AsuMech.Tests;

// LPDU: only the DPS spread for the first Mortal Vow, and the last pass stays at the north wall while
// the rest of the party runs back to the middle.
public class DsrP6LpduVowTests
{
    [Test]
    public void OnlyTheDpsSpreadForTheFirstVow([Values(1, 2, 3)] int seed)
    {
        var at = Positions(typeof(DsrP6DoubleDragonsScenario), DsrP6DoubleDragonsScenario.VowApplied - 0.2f, seed);
        Assert.Multiple(() =>
        {
            foreach (var support in PerRole.All.Where(r => !r.IsDps())) Assert.That(at[support].Length(), Is.LessThan(5f), $"{support}");
            foreach (var dps in PerRole.All.Where(r => r.IsDps()))
                foreach (var other in PerRole.All.Where(r => r != dps))
                    Assert.That(Vector3.Distance(at[dps], at[other]), Is.GreaterThan(6f), $"{dps} and {other}");
        });
    }

    [Test]
    public void TheLastPassStaysNorthAndTheRestRunToTheMiddle([Values(1, 2, 3)] int seed)
    {
        var at = Positions(typeof(DsrP6CauterizeScenario), DsrP6DoubleDragonsScenario.VowPasses[3] - 0.2f, seed);
        var north = PerRole.All.Where(r => at[r].Z < -16f).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(north, Has.Count.EqualTo(2));
            Assert.That(north, Does.Contain(CasterDps));
            foreach (var role in PerRole.All.Except(north)) Assert.That(at[role].Length(), Is.LessThan(7f), $"{role}");
        });
    }

    private static Dictionary<PartyRole, Vector3> Positions(System.Type scenario, float time, int seed)
    {
        Dictionary<PartyRole, Vector3> at = [];
        var lpdu = ((IScenario)System.Activator.CreateInstance(scenario)!).AiStrats
            .Select((ai, index) => (ai, index)).First(s => s.ai.Name == "LPDU (Light vs Dark)").index;
        var run = ScenarioRun.Execute(scenario, lpdu, seed, new ScenarioRunOptions
        {
            Probe = p => { if (p.Crossed(time)) at = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position); },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return at;
    }
}
