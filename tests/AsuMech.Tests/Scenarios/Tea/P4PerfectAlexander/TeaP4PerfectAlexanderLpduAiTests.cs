using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.P4PerfectAlexander;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Tea.TeaConstants;

namespace AsuMech.Tests;

public class TeaP4PerfectAlexanderLpduAiTests
{
    private static readonly int Lpdu = TeaLpduStratTests.StratOf(typeof(TeaP4PerfectAlexanderScenario));

    private static Dictionary<PartyRole, Vector2> SpotsAt(float time, Action<TeaP4PerfectAlexanderStateOverrides> pin, PartyRole player = CasterDps)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), Lpdu, 3, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = time + 0.5f,
            Overrides = o => pin((TeaP4PerfectAlexanderStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(time)) return;
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return at;
    }

    [Test]
    public void OpticalSightSpreadsOnTheNisiClock()
    {
        var at = SpotsAt(46.5f, o => o.OpticalSpreadFirst = true);
        PartyRole[] clockwiseFromNorth = [MainTank, MeleeDpsA, ShieldHealer, CasterDps, OffTank, PhysRangedDps, RegenHealer, MeleeDpsB];
        Assert.Multiple(() =>
        {
            for (var k = 0; k < 8; k++)
            {
                var (x, y) = (MathF.Sin(MathF.PI / 4f * k), -MathF.Cos(MathF.PI / 4f * k));
                Assert.That(Vector2.Dot(Vector2.Normalize(at[clockwiseFromNorth[k]]), new Vector2(x, y)), Is.GreaterThan(0.95f), clockwiseFromNorth[k].ToString());
            }
        });
    }

    [TestCase(MeleeDpsB, PhysRangedDps, new[] { PhysRangedDps, MeleeDpsA })]
    [TestCase(MeleeDpsA, ShieldHealer, new[] { PhysRangedDps, MeleeDpsA })]
    [TestCase(PhysRangedDps, MeleeDpsA, new PartyRole[0])]
    [TestCase(RegenHealer, MainTank, new PartyRole[0])]
    [TestCase(RegenHealer, OffTank, new[] { RegenHealer, ShieldHealer })]
    public void OpticalSightStacksFlexThePhysRangedAndTheFirstMelee(PartyRole first, PartyRole second, PartyRole[] swapped)
    {
        var at = SpotsAt(46.5f, o =>
        {
            o.OpticalSpreadFirst = false;
            o.OpticalStackTargets = [first, second];
        });
        var west = new[] { OffTank, RegenHealer, MeleeDpsB, PhysRangedDps };
        Assert.Multiple(() =>
        {
            foreach (var role in Enum.GetValues<PartyRole>())
                Assert.That(at[role].X, west.Contains(role) != swapped.Contains(role) ? Is.LessThan(-3f) : Is.GreaterThan(3f), role.ToString());
        });
    }

    [Test]
    public void BetaPushesTheUntetheredDarkWestAndTheBlueTetherSouth()
    {
        var at = SpotsAt(192f, o =>
        {
            o.Practice = P4Practice.FateCalibrationBeta;
            o.Beta[MainTank] = BetaRole.DarkUntethered;
            o.Beta[OffTank] = BetaRole.DarkFar;
            o.Beta[RegenHealer] = BetaRole.DarkBeacon;
            o.Beta[ShieldHealer] = BetaRole.DarkNear;
        });
        Assert.Multiple(() =>
        {
            Assert.That(at[MainTank].X, Is.LessThan(-15f), "dark without a tether");
            Assert.That(at[OffTank].Y, Is.GreaterThan(15f), "dark with the blue tether");
            Assert.That(at[RegenHealer].X, Is.GreaterThan(15f), "dark beacon");
            Assert.That(at[ShieldHealer].Y, Is.LessThan(-10f), "dark with the green tether");
        });
    }

    [Test]
    public void TemporalPrisonTakesTheDrawnOrder()
    {
        var jailed = new List<PartyRole>();
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), Lpdu, 5, new ScenarioRunOptions
        {
            Overrides = o => ((TeaP4PerfectAlexanderStateOverrides)o).Practice = P4Practice.TemporalPrison,
            Probe = p =>
            {
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member && member.HasStatus(StatusId.TemporalPrison) && !jailed.Contains(role)) jailed.Add(role);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(jailed, Is.EqualTo(new[] { ShieldHealer, RegenHealer, MainTank, OffTank, PhysRangedDps, MeleeDpsB }));
    }
}
