using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P5Pandora;
using static AsuMech.Tests.FruP5Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// On the phase clock: Paradise Lost starts at 250.52 with an 11.7s cast on Pandora's own bar and the
// 21.2s enrage under it. The party's limit break fills to three bars at 262.96, and Pandora falls
// at 271.6 as the enrage runs out, which only goes off when it is asked to play out.
public class FruP5ParadiseLostScenarioTests
{
    private const float CastAt = 250.52f;
    private const float CastOnHerBarEndsAt = CastAt + 11.7f;
    private const float EnrageEndsAt = CastAt + 21.2f;
    private const float LimitBreakAt = 262.96f;

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], System.Globalization.CultureInfo.InvariantCulture);

    [Test]
    public void TheEnrageNeverGoesOff()
    {
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, Random.Shared.Next(), new ScenarioRunOptions { PlayerRole = MeleeDpsA, Overrides = o => TabParadiseLost(o) });
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(Rows().Where(r => r["id"] == ActionId.ParadiseLostEnrage.ToString()), Is.Empty);
        });
    }

    [Test]
    public void PlayedOutTheEnrageWipesTheParty()
        => Negative<FruP5PandoraScenario>(MeleeDpsA)
            .Overrides<FruP5PandoraStateOverrides>(o => TabParadiseLost(o).PlayOutEnrage = true)
            .ShouldKill(ActionId.ParadiseLostEnrage, PerRole.All);

    [Test]
    public void TheEnrageLandsAsItsCastRunsOut()
    {
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA, WriteArtifactsOnFailure = false, Overrides = o => TabParadiseLost(o).PlayOutEnrage = true,
        });
        var lands = Rows().Where(r => r["kind"] == "ability" && r["id"] == ActionId.ParadiseLostEnrage.ToString()).Select(Time).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(lands, Is.EqualTo(new[] { CastAt + 21.4f }).Within(0.25f));
            Assert.That(run.Deaths.Select(d => d.Role), Is.EquivalentTo(PerRole.All));
        });
    }

    [Test]
    public void PlayingOutTheEnrageLeavesTheOtherTabsAlone()
    {
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, 1, new ScenarioRunOptions { PlayerRole = MeleeDpsA, Overrides = o => TabFulgentBlade(o).PlayOutEnrage = true });
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void TheClosingLineComesWhileSheStillStands()
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, 1, new ScenarioRunOptions
        {
            Overrides = o => TabParadiseLost(o),
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
        var line = rows.Single(r => r["kind"] == "director" && r["detail"].StartsWith("values=0x33,"));
        Assert.That(Time(line), Is.EqualTo(267.73f).Within(0.1f));
    }

    [Test]
    public void PandoraLivesThroughTheWholeCast()
    {
        var alive = new Dictionary<float, bool>();
        float[] moments = [CastAt + 6f, CastOnHerBarEndsAt + 0.2f, EnrageEndsAt - 0.5f, EnrageEndsAt + 0.3f];
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            Overrides = o => TabParadiseLost(o),
            Probe = p =>
            {
                foreach (var at in moments)
                    if (p.Crossed(at))
                        alive[at] = p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.Pandora) is { IsActive: true, Dead: false };
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString());
            Assert.That(alive.GetValueOrDefault(CastAt + 6f), Is.True, "mid-cast");
            Assert.That(alive.GetValueOrDefault(CastOnHerBarEndsAt + 0.2f), Is.True, "as the cast on her bar ends");
            Assert.That(alive.GetValueOrDefault(EnrageEndsAt - 0.5f), Is.True, "to the end of the enrage");
            Assert.That(alive.GetValueOrDefault(EnrageEndsAt + 0.3f, true), Is.False, "down before it goes off");
        });
    }

    [Test]
    public void TheCastOnHerBarIsNotCutShort()
    {
        ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, 1, new ScenarioRunOptions { PlayerRole = MeleeDpsA, WriteArtifactsOnFailure = false, Overrides = o => TabParadiseLost(o) });
        var rows = Rows();
        var cast = rows.Where(r => r["kind"] == "cast" && r["id"] == ActionId.ParadiseLost.ToString()).Select(Time).ToList();
        var cancels = rows.Where(r => r["kind"] == "ac" && r["id"] == "0xF" && Time(r) > CastAt && Time(r) < CastOnHerBarEndsAt).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(cast, Is.EqualTo(new[] { CastAt }).Within(0.1f));
            Assert.That(cancels, Is.Empty);
        });
    }

    [TestCase(MeleeDpsA)]
    [TestCase(MainTank)]
    public void ThePartyGainsAFullLimitBreakPartWayThroughTheEnrage(PartyRole seat)
    {
        var bars = new Dictionary<float, int>();
        float[] moments = [CastAt + 1f, LimitBreakAt - 0.2f, LimitBreakAt + 0.2f];
        ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            Overrides = o => TabParadiseLost(o),
            Probe = p =>
            {
                foreach (var at in moments)
                    if (p.Crossed(at)) bars[at] = p.World.Party.LimitBreak.FilledBars;
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(bars.GetValueOrDefault(CastAt + 1f, -1), Is.EqualTo(0));
            Assert.That(bars.GetValueOrDefault(LimitBreakAt - 0.2f, -1), Is.EqualTo(0));
            Assert.That(bars.GetValueOrDefault(LimitBreakAt + 0.2f, -1), Is.EqualTo(3));
            Assert.That(LimitBreakAt, Is.InRange(CastAt + 21.2f * 0.4f, CastAt + 21.2f * 0.7f));
        });
    }

    private static IReadOnlyList<Dictionary<string, string>> Rows() => ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows;
}
