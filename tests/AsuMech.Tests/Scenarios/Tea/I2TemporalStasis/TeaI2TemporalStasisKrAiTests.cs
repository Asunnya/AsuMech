using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.I2TemporalStasis;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TeaI2TemporalStasisKrAiTests
{
    private const float Frozen = 16.6f;

    private static void Pin(TeaI2TemporalStasisStateOverrides overrides, bool bruteJusticeEast)
    {
        overrides.BruteJusticeEast = bruteJusticeEast;
        StasisDebuff[] deal = [StasisDebuff.RestrainingOrder, StasisDebuff.HouseArrest, StasisDebuff.None, StasisDebuff.AggravatedAssault];
        for (var k = 0; k < 4; k++)
        {
            overrides.Debuff[TeaI2TemporalStasisState.Supports[k]] = deal[k];
            overrides.Debuff[TeaI2TemporalStasisState.Dps[k]] = deal[k];
        }
    }

    [Test]
    public void PurpleAndRedGreenGoToBruteJusticeAndBlueSplitsDpsWest([Values] bool bruteJusticeEast)
    {
        var at = TeaKrStratTests.SpotsAt<TeaI2TemporalStasisScenario, TeaI2TemporalStasisStateOverrides>(Frozen, 1, o => Pin(o, bruteJusticeEast));
        var side = bruteJusticeEast ? 1f : -1f;
        var (supports, dps) = (TeaI2TemporalStasisState.Supports, TeaI2TemporalStasisState.Dps);
        Assert.Multiple(() =>
        {
            Assert.That(at[supports[0]].X, Is.GreaterThan(10f), "blue support");
            Assert.That(at[dps[0]].X, Is.LessThan(-10f), "blue DPS");
            foreach (var role in (PartyRole[])[supports[1], dps[1], supports[3], dps[3]]) Assert.That(at[role].X * side, Is.GreaterThan(4f), role.ToString());
            foreach (var role in (PartyRole[])[supports[2], dps[2]]) Assert.That(at[role].X * side, Is.LessThan(-4f), role.ToString());
            Assert.That(at[supports[1]].Y, Is.LessThan(at[dps[1]].Y), "supports north");
        });
    }

    [Test]
    public void ABlueThatStaysWithItsPartnerDies()
    {
        var blue = TeaI2TemporalStasisState.Dps[0];
        var run = ScenarioRun.Execute(typeof(TeaI2TemporalStasisScenario), TeaKrStratTests.StratOf(typeof(TeaI2TemporalStasisScenario)), 1, new ScenarioRunOptions
        {
            PlayerRole = blue,
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((TeaI2TemporalStasisStateOverrides)o, true),
            Takeovers = [new Takeover(15f, new Vector2(12f, 3f))],
        });
        Assert.That(run.Deaths.Select(d => d.Role), Does.Contain(blue));
    }
}
