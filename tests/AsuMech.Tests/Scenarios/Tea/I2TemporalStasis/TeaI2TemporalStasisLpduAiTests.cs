using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.I2TemporalStasis;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TeaI2TemporalStasisLpduAiTests
{
    private const float Frozen = 16.6f;

    private static Dictionary<PartyRole, Vector2> SpotsAtTheFreeze(bool bruteJusticeEast, PartyRole support, PartyRole dps)
    {
        var supports = new[] { support }.Concat(TeaI2TemporalStasisState.Supports.Where(r => r != support)).ToArray();
        var others = new[] { dps }.Concat(TeaI2TemporalStasisState.Dps.Where(r => r != dps)).ToArray();
        StasisDebuff[] deal = [StasisDebuff.RestrainingOrder, StasisDebuff.HouseArrest, StasisDebuff.None, StasisDebuff.AggravatedAssault];
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(TeaI2TemporalStasisScenario), TeaLpduStratTests.StratOf(typeof(TeaI2TemporalStasisScenario)), 1, new ScenarioRunOptions
        {
            PlayerRole = others[2],
            Overrides = o =>
            {
                var overrides = (TeaI2TemporalStasisStateOverrides)o;
                overrides.BruteJusticeEast = bruteJusticeEast;
                for (var k = 0; k < 4; k++)
                {
                    overrides.Debuff[supports[k]] = deal[k];
                    overrides.Debuff[others[k]] = deal[k];
                }
            },
            Probe = p =>
            {
                if (!p.Crossed(Frozen)) return;
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return at;
    }

    // Some of these supports gather west of their DPS partner, where the nearest-side rule would send them west.
    [Test]
    public void BlueSendsTheSupportEastAndTheDpsWest([Values] bool bruteJusticeEast, [Values(MainTank, OffTank, RegenHealer, ShieldHealer)] PartyRole support,
        [Values(MeleeDpsA, CasterDps)] PartyRole dps)
    {
        var at = SpotsAtTheFreeze(bruteJusticeEast, support, dps);
        Assert.Multiple(() =>
        {
            Assert.That(at[support].X, Is.GreaterThan(10f), "support");
            Assert.That(at[dps].X, Is.LessThan(-10f), "DPS");
        });
    }

    [Test]
    public void RedGreenGoesEastAndNothingWestWhicheverRobotIsThere([Values] bool bruteJusticeEast)
    {
        var at = SpotsAtTheFreeze(bruteJusticeEast, MainTank, MeleeDpsA);
        Assert.Multiple(() =>
        {
            foreach (var role in new[] { OffTank, MeleeDpsB }) Assert.That(at[role].X, Is.InRange(3f, 10f), $"{role} red/green");
            foreach (var role in new[] { RegenHealer, PhysRangedDps }) Assert.That(at[role].X, Is.InRange(-10f, -3f), $"{role} nothing");
        });
    }
}
