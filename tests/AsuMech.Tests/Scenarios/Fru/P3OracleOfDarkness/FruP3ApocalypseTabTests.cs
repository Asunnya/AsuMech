using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.FruP3Tab;

namespace AsuMech.Tests;

// The Apocalypse tab picks the phase up at 99.5, 4.9s before Black Halo's cast at 104.42. The tanks
// are north of the Oracle and everyone else south before that cast starts.
public class FruP3ApocalypseTabTests
{
    private const float BlackHaloCastAt = 104.42f;

    [Test]
    public void TheTabStartsBeforeBlackHalo()
        => Assert.That(FruP3OracleOfDarknessPractice.Of(FruP3Practice.Apocalypse).Start, Is.EqualTo(99.5f).And.LessThanOrEqualTo(BlackHaloCastAt - 3f));

    [Test]
    public void UltimateRelativityStopsShortOfBlackHalo()
        => Assert.That(FruP3OracleOfDarknessPractice.RunEnd(FruP3Practice.UltimateRelativity), Is.LessThan(BlackHaloCastAt));

    [Test]
    public void BlackHaloIsCastInTheTabAtItsPhaseTime()
    {
        List<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), Na, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MeleeDpsA,
            WriteArtifactsOnFailure = false,
            Overrides = o => TabApocalypse(o),
            StopAt = 112f,
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
        var casts = rows.Where(r => r["kind"] == "cast" && r["id"] == ActionId.BlackHalo.ToString())
            .Select(r => float.Parse(r["t"], System.Globalization.CultureInfo.InvariantCulture)).ToList();
        Assert.That(casts, Is.EqualTo(new[] { BlackHaloCastAt }).Within(0.1f));
    }

    [TestCase(Na, PartyRole.MainTank)]
    [TestCase(JpMana, PartyRole.MainTank)]
    [TestCase(EuLpdu, PartyRole.MainTank)]
    [TestCase(Na, PartyRole.OffTank)]
    [TestCase(Na, PartyRole.CasterDps)]
    [TestCase(EuLpdu, PartyRole.RegenHealer)]
    public void NobodyDiesToBlackHaloInTheTab(int strat, PartyRole seat)
    {
        var run = ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), strat, 1, new ScenarioRunOptions
        {
            PlayerRole = seat,
            Overrides = o => TabApocalypse(o),
            StopAt = 114f,
        });
        Assert.That(run.Passed, run.ToString());
    }

    [TestCase(Na)]
    [TestCase(JpMana)]
    [TestCase(EuLpdu)]
    public void TheTanksAreNorthAndTheRestSouthBeforeTheCastStarts(int strat)
    {
        var at = new Dictionary<PartyRole, Vector3>();
        ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), strat, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MainTank,
            WriteArtifactsOnFailure = false,
            Overrides = o => TabApocalypse(o),
            StopAt = 106f,
            Probe = p =>
            {
                if (!p.Crossed(BlackHaloCastAt - 0.05f)) return;
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member) at[role] = member.Position;
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(at, Has.Count.EqualTo(8));
            foreach (var (role, position) in at)
            {
                if (role is PartyRole.MainTank or PartyRole.OffTank) Assert.That(position.Z, Is.LessThan(-3f), role.ToString());
                else Assert.That(position.Z, Is.GreaterThan(4f), role.ToString());
            }
        });
    }

    [Test]
    public void TheOracleHoldsTheCentreUntilBlackHaloIsOut()
    {
        var she = new List<Vector3>();
        ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), Na, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MainTank,
            WriteArtifactsOnFailure = false,
            Overrides = o => TabApocalypse(o),
            StopAt = 110f,
            Probe = p =>
            {
                if (p.Time > 109f) return;
                if (p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.OracleP3) is { } oracle) she.Add(oracle.Position);
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(she, Is.Not.Empty);
            Assert.That(she.Max(position => new Vector2(position.X, position.Z).Length()), Is.LessThan(0.1f));
        });
    }
}
