using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Uwu.P3Titan;
using static AsuMech.Scenarios.Uwu.UwuConstants;

namespace AsuMech.Tests;

public class UwuP3TitanGaolsScenarioTests
{
    [Test]
    public void TheDrillPlaysTheThreeGaolsAndStopsAtTheAwakening([Values] PartyRole player)
    {
        var firstTime = float.MaxValue;
        var jailed = 0;
        var run = ScenarioRun.Execute(typeof(UwuP3TitanGaolsScenario), 0, (int)player + 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            Probe = p =>
            {
                firstTime = System.Math.Min(firstTime, p.World.Events.Elapsed);
                if (p.Crossed(52f)) jailed = p.World.Party.ActiveMembers().Count(m => m.HasStatus(StatusId.Fetters));
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(firstTime, Is.GreaterThanOrEqualTo(UwuP3TitanScenario.GaolsFrom));
            Assert.That(jailed, Is.EqualTo(3));
            Assert.That(Casts(), Is.Not.Empty);
            Assert.That(Casts().Where(t => t > UwuP3TitanScenario.GaolsTo), Is.Empty);
            Assert.That(Casts().Where(t => t < UwuP3TitanScenario.GaolsFrom), Is.Empty);
        });
    }

    private static IEnumerable<float> Casts()
        => ((FakeBattleCharas)AsuMech.Core.Native.Interfaces.Natives.BattleCharas).Timeline.Rows
            .Where(r => r["kind"] == "cast").Select(r => float.Parse(r["t"], System.Globalization.CultureInfo.InvariantCulture));

    [Test]
    public void TheDrillIsLeftOutOfTheWholePhase()
        => Assert.That(((IScenario)new UwuP3TitanGaolsScenario()).InWholeRun, Is.False);

    // The fight reveals Titan with his landing cast; the drill skips it, so it must spawn him shown.
    [TestCase(typeof(UwuP3TitanGaolsScenario), "Visible")]
    [TestCase(typeof(UwuP3TitanScenario), "HiddenUntilShown")]
    public void TitanSpawnsShownOnlyWhenTheLandingIsSkipped(System.Type scenario, string visibility)
    {
        var rows = CastTimelines.SimRows(scenario, 0, 1, out _);
        var spawn = rows.Single(r => r["kind"] == "spawn" && r["id"] == BNpcBaseId.Titan.ToString());
        Assert.That(spawn["detail"], Does.Contain($"visibility={visibility} "));
    }

    [Test]
    public void TitanIsThereFromTheStartAndCastsUpheaval()
    {
        var rows = CastTimelines.SimRows(typeof(UwuP3TitanGaolsScenario), 0, 1, out _);
        var spawn = rows.Single(r => r["kind"] == "spawn" && r["id"] == BNpcBaseId.Titan.ToString());
        Assert.That(float.Parse(spawn["t"], System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(UwuP3TitanScenario.GaolsFrom).Within(0.05f));
        var upheaval = rows.Single(r => r["kind"] == "ability" && r["id"] == ActionId.Upheaval.ToString());
        Assert.That(float.Parse(upheaval["t"], System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(44.17f).Within(0.05f));
    }

    [Test]
    public void TitanRoarsAsHeWakes()
    {
        var rows = CastTimelines.SimRows(typeof(UwuP3TitanGaolsScenario), 0, 1, out _);
        var talk = rows.Single(r => r["kind"] == "battle_talk" && r["id"] == BattleTalkId.AllMyFury.ToString());
        var woken = rows.First(r => r["kind"] == "status_gain" && r["id"] == StatusId.Woken.ToString());
        Assert.That(talk["detail"], Is.EqualTo($"speaker={BNpcNameId.Titan} duration_ms=4000"));
        Assert.That(float.Parse(talk["t"], System.Globalization.CultureInfo.InvariantCulture),
            Is.EqualTo(float.Parse(woken["t"], System.Globalization.CultureInfo.InvariantCulture)).Within(0.05f));
    }
}
