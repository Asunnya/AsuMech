using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.FruP3Tab;

namespace AsuMech.Tests;

// The Ultimate Relativity tab picks the phase up at 34, 1s before the cast at 35.03, with the opening
// already behind it.
public class FruP3UltimateRelativityTabTests
{
    private const float CastAt = 35.03f;

    [Test]
    public void TheTabOpensOnTheOracleReadyToCast()
    {
        var firstSeenAt = 0f;
        SimEnemy? oracle = null;
        var (there, targetable, fromTheCentre, others, full) = (false, false, 0f, -1, false);
        List<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), Na, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MeleeDpsA,
            WriteArtifactsOnFailure = false,
            Overrides = o => TabUltimateRelativity(o),
            StopAt = 40f,
            Probe = p =>
            {
                if (firstSeenAt == 0f) firstSeenAt = p.Time;
                if (!p.Crossed(34.5f)) return;
                var enemies = p.World.Children.OfType<SimEnemy>().Where(e => e.IsActive).ToList();
                oracle = enemies.SingleOrDefault(e => e.BNpcBaseId == BNpcBaseId.OracleP3);
                (there, targetable, fromTheCentre) = (oracle is not null, oracle is { Targetable: true }, oracle?.Position.Length() ?? float.MaxValue);
                others = enemies.Count(e => e.BNpcBaseId is BNpcBaseId.UsurperP2 or BNpcBaseId.GaiaIntermission);
                full = Enum.GetValues<PartyRole>().Select(p.Member).OfType<SimCharacter>().All(m => m.Health == m.MaxHealth);
            },
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
        var casts = rows.Where(r => r["kind"] == "cast").ToList();
        Assert.Multiple(() =>
        {
            Assert.That(firstSeenAt, Is.EqualTo(34f).Within(0.1f));
            Assert.That(there, Is.True);
            Assert.That(targetable, Is.True);
            Assert.That(fromTheCentre, Is.LessThan(0.1f));
            Assert.That(others, Is.Zero, "the Usurper and Gaia are gone");
            Assert.That(full, Is.True);
            Assert.That(casts.Select(r => r["id"]), Has.None.EqualTo(ActionId.HellsJudgment.ToString()));
            Assert.That(casts.Where(r => r["id"] == ActionId.UltimateRelativity.ToString()).Select(r => float.Parse(r["t"], System.Globalization.CultureInfo.InvariantCulture)),
                Is.EqualTo(new[] { CastAt }).Within(0.1f));
        });
    }

    [Test]
    public void TheWholePhaseStillOpensOnTheIceBreaking()
        => Assert.That(FruP3OracleOfDarknessPractice.Of(FruP3Practice.WholePhase).Start, Is.Zero);
}
