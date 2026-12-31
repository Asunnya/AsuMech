using System.Globalization;
using AsuMech.Scenarios.Umad;
using AsuMech.Scenarios.Umad.P3BlackHole;
using AsuMech.Scenarios.Umad.P3LimitCut;
using AsuMech.Scenarios.Umad.P4KefkaSays;
using AsuMech.Scenarios.Umad.P5Forsaken;
using BNpcBaseId = AsuMech.Scenarios.Umad.UmadConstants.BNpcBaseId;

namespace AsuMech.Tests;

// Kefka's lines go out as the director's battle-talk update, which names the speaker by entity id:
// the Kefka this run spawned, whatever id it got.
public class UmadKefkaLineTests
{
    private const string BattleTalkCategory = "0x80000027";

    [TestCase(typeof(UmadP3BlackHoleScenario), BNpcBaseId.KefkaP3, 4, 146f)]
    [TestCase(typeof(UmadP3LimitCutScenario), BNpcBaseId.KefkaP3, 4, 53f)]
    [TestCase(typeof(UmadP4KefkaSaysScenario), BNpcBaseId.Kefka, 4, 120.5f)]
    [TestCase(typeof(UmadP5ForsakenScenario), BNpcBaseId.KefkaP5, 5, 50.5f)]
    public void EachLineNamesTheKefkaThisRunSpawned(Type scenario, uint kefkaBase, int lines, float until)
    {
        List<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(scenario, 0, 1, new ScenarioRunOptions
        {
            StopAt = until,
            WriteArtifactsOnFailure = false,
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });

        var kefka = rows.Where(r => r["kind"] == "spawn" && r["id"] == kefkaBase.ToString()).Select(r => r["actor"]).ToList();
        Assert.That(kefka, Has.Count.EqualTo(1), "one Kefka");
        var speakers = rows.Where(r => r["kind"] == "director" && r["id"] == BattleTalkCategory)
            .Select(r => uint.Parse(r["p"].Split(',')[4][2..], NumberStyles.HexNumber).ToString("X8"))
            .ToList();
        Assert.That(speakers, Has.Count.EqualTo(lines));
        Assert.That(speakers, Is.All.EqualTo(kefka[0]));
    }
}
