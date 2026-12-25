using System.Globalization;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using AsuMech.Scenarios.Fru.P5Pandora;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

// Whole phase handoffs against retail: from the previous part's last hit to the next part's first
// boss cast, and the music carrying on across them.
public class FruWholePhaseTests
{
    private const float Tolerance = 1f;

    private sealed record Row(int Part, float At, string Kind, uint Id, string Detail);

    private sealed record WholeRun(ScenarioRun Run, List<Row> Rows)
    {
        public float LastHit(int part, uint id) => Rows.Last(r => r.Part == part && r.Kind == "ability" && r.Id == id).At;
        public float FirstCast(int part, uint id) => Rows.First(r => r.Part == part && r.Kind == "cast" && r.Id == id).At;
        public float Gap(int part, uint lastHit, uint firstCast) => FirstCast(part + 1, firstCast) - LastHit(part, lastHit);
    }

    // Rows on one clock across the parts, each tagged with the part it was sent in.
    private static WholeRun PlayWhole(Type scenario, int seed)
    {
        var frames = 0;
        var part = -1;
        var partOfRow = new List<int>();
        List<Dictionary<string, string>> raw = [];
        var run = ScenarioRun.Execute(scenario, 0, seed, new ScenarioRunOptions
        {
            WholePhase = true,
            PlayerRole = PartyRole.MainTank,
            Configure = c => c.SuppressBgm = false,
            Started = _ =>
            {
                var timeline = ((FakeBattleCharas)Natives.BattleCharas).Timeline;
                timeline.Clock = () => frames * ScenarioRun.FrameSeconds;
                while (partOfRow.Count < timeline.Rows.Count - 1) partOfRow.Add(part);
                part++;
            },
            Probe = _ => frames++,
            Finished = fake => raw = fake.Timeline.Rows.ToList(),
        });
        while (partOfRow.Count < raw.Count) partOfRow.Add(part);
        var rows = raw.Select((r, i) => new Row(partOfRow[i], float.Parse(r["t"], CultureInfo.InvariantCulture), r["kind"],
            uint.TryParse(r["id"], out var id) ? id : 0, r["detail"])).ToList();
        return new WholeRun(run, rows);
    }

    // Each part's music against where the previous part's track had got to; parts listed in
    // `jumps` are known to skip.
    private static void AssertMusicCarriesOn(WholeRun whole, params int[] jumps)
    {
        var plays = whole.Rows.Where(r => r.Kind == "bgm" && r.Detail.StartsWith("seconds_in=")).ToList();
        Assert.That(plays.Select(p => p.Part).Distinct().Count(), Is.EqualTo(whole.Rows.Max(r => r.Part) + 1), "a play per part");
        for (var i = 1; i < plays.Count; i++)
        {
            if (jumps.Contains(plays[i].Part)) continue;
            var carried = float.Parse(plays[i - 1].Detail["seconds_in=".Length..], CultureInfo.InvariantCulture) + plays[i].At - plays[i - 1].At;
            var started = float.Parse(plays[i].Detail["seconds_in=".Length..], CultureInfo.InvariantCulture);
            Assert.That(started, Is.EqualTo(carried).Within(Tolerance), $"music at part {plays[i].Part}");
        }
    }

    [TestCase(1)]
    [TestCase(7)]
    public void P3BlackHaloComesBetweenRelativityAndApocalypse(int seed)
    {
        var rows = CastTimelines.SimRows(typeof(FruP3OracleOfDarknessScenario), 0, seed, out var failure);
        float At(string kind, uint id) => float.Parse(rows.First(r => r["kind"] == kind && r["id"] == id.ToString())["t"], CultureInfo.InvariantCulture);
        Assert.Multiple(() =>
        {
            Assert.That(failure, Is.Null);
            Assert.That(At("cast", ActionId.SpellInWaitingRefrain) - At("ability", ActionId.ShockwavePulsar), Is.EqualTo(15.6f).Within(Tolerance));
            Assert.That(At("cast", ActionId.BlackHalo) - At("ability", ActionId.ShockwavePulsar), Is.EqualTo(3.2f).Within(Tolerance));
            Assert.That(rows.Single(r => r["kind"] == "ability" && r["id"] == ActionId.BlackHalo.ToString())["detail"], Does.StartWith("hits=2 "));
        });
    }

    [TestCase(1)]
    [TestCase(7)]
    public void P4MechanicsComeAsLongApartAsInRetail(int seed)
    {
        var whole = PlayWhole(typeof(FruP4UsurperAndOracleScenario), seed);
        Assert.Multiple(() =>
        {
            Assert.That(whole.Run.Passed, whole.Run.ToString);
            Assert.That(whole.FirstCast(0, ActionId.AkhRhaiCast) - whole.FirstCast(0, ActionId.Materialization), Is.EqualTo(14.2f).Within(Tolerance));
            Assert.That(whole.FirstCast(0, ActionId.CrystallizeTimeUsurper) - whole.Rows.First(r => r.Kind == "ability" && r.Id == ActionId.MornAfah).At, Is.EqualTo(4.7f).Within(Tolerance));
        });
    }

    [TestCase(1)]
    [TestCase(7)]
    public void P5MechanicsFollowOneAnotherAsInRetail(int seed)
    {
        var rows = CastTimelines.SimRows(typeof(FruP5PandoraScenario), 0, seed, out var failure);
        float[] Casts(uint id) => [.. rows.Where(r => r["kind"] == "cast" && r["id"] == id.ToString()).Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture))];
        var (blades, paradises) = (Casts(ActionId.FulgentBlade), Casts(ActionId.ParadiseRegained));
        Assert.Multiple(() =>
        {
            Assert.That(failure, Is.Null);
            Assert.That(blades, Has.Length.EqualTo(3));
            Assert.That(paradises, Has.Length.EqualTo(2));
            if (blades.Length != 3 || paradises.Length != 2) return;
            Assert.That(paradises[0] - blades[0], Is.EqualTo(37.2f).Within(Tolerance));
            Assert.That(Casts(ActionId.PandorasBox)[0] - paradises[0], Is.EqualTo(57.9f).Within(Tolerance));
            Assert.That(blades[1] - Casts(ActionId.PandorasBox)[0], Is.EqualTo(18.2f).Within(Tolerance));
            Assert.That(paradises[1] - blades[1], Is.EqualTo(41.3f).Within(Tolerance));
            Assert.That(blades[2] - paradises[1], Is.EqualTo(49.3f).Within(Tolerance));
            Assert.That(Casts(ActionId.ParadiseLost)[0] - blades[2], Is.EqualTo(41.4f).Within(Tolerance));
        });
    }
}
