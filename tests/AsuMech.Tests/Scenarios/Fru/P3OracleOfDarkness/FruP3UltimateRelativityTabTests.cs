using System.Globalization;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.FruP3Tab;

namespace AsuMech.Tests;

// The Ultimate Relativity tab picks the phase up at 32, 3s before the cast at 35.03: the Oracle still
// stands where she appeared, 10y south, and jumps to the centre at 33.91.
public class FruP3UltimateRelativityTabTests
{
    private const float CastAt = 35.03f;
    private static readonly float Start = FruP3OracleOfDarknessPractice.Of(FruP3Practice.UltimateRelativity).Start;

    private static List<Dictionary<string, string>> Play(Action<ScenarioProbe>? probe = null, bool wholePhase = false)
    {
        List<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), Na, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MeleeDpsA,
            WriteArtifactsOnFailure = false,
            Overrides = o => { if (!wholePhase) TabUltimateRelativity(o); },
            StopAt = 47f,
            Probe = probe,
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
        return rows;
    }

    private static SimEnemy? Oracle(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.OracleP3);

    private static List<float> Casts(IEnumerable<Dictionary<string, string>> rows, uint actionId)
        => rows.Where(r => r["kind"] == "cast" && r["id"] == actionId.ToString()).Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture)).ToList();

    [Test]
    public void TheTabStartsShortlyBeforeTheCast() => Assert.That(CastAt - Start, Is.InRange(1f, 4f));

    [Test]
    public void TheCastKeepsItsPhaseTimeAndTheOpeningIsLeftOut()
    {
        var rows = Play();
        Assert.Multiple(() =>
        {
            Assert.That(Casts(rows, ActionId.UltimateRelativity), Is.EqualTo(new[] { CastAt }).Within(0.1f));
            Assert.That(Casts(rows, ActionId.HellsJudgment), Is.Empty);
            Assert.That(rows.Where(r => r["kind"] == "spawn" && r["id"] == BNpcBaseId.OracleP3.ToString()).ToList(), Has.Count.EqualTo(1));
            Assert.That(rows.Where(r => r["kind"] == "spawn" && r["id"] == BNpcBaseId.UsurperP2.ToString()), Is.Empty);
        });
    }

    [Test]
    public void SheAndThePartyStandWhereThePhaseHasThem()
    {
        float[] moments = [Start + 0.3f, CastAt - 0.1f];
        var spots = new Dictionary<(bool Whole, float At), List<Vector3>>();
        foreach (var whole in new[] { false, true })
            Play(p =>
            {
                foreach (var at in moments)
                    if (p.Crossed(at))
                        spots[(whole, at)] = [.. PerRole.All.Select(role => p.Member(role)!.Position), Oracle(p)!.Position];
            }, whole);
        Assert.Multiple(() =>
        {
            foreach (var at in moments)
                for (var i = 0; i <= PerRole.All.Length; i++)
                    Assert.That(Vector3.Distance(spots[(false, at)][i], spots[(true, at)][i]), Is.LessThan(1f), $"{(i < PerRole.All.Length ? PerRole.All[i] : "the Oracle")} at {at}");
            Assert.That(spots[(false, moments[0])][^1].Z, Is.EqualTo(10f).Within(0.1f));
            Assert.That(spots[(false, moments[1])][^1].Length(), Is.LessThan(0.1f));
        });
    }

    [Test]
    public void ItOpensOnTheOraclesStageWithHerMusicWhereThePhaseHasIt()
    {
        var scenario = new FruP3OracleOfDarknessScenario();
        var atPhaseStart = scenario.BgmSecondsAtStart;
        scenario.SelectedSection = (int)FruP3Practice.UltimateRelativity;
        Assert.Multiple(() =>
        {
            Assert.That(scenario.Phase, Is.SameAs(FruZone.P3));
            Assert.That(scenario.BgmSecondsAtStart, Is.EqualTo(atPhaseStart + Start).Within(0.001f));
        });
    }
}
