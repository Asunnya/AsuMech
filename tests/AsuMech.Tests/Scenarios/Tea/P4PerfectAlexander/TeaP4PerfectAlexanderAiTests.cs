using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.P4PerfectAlexander;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Tea.TeaConstants;

namespace AsuMech.Tests;

public class TeaP4PerfectAlexanderAiTests
{
    private const int Tuufless = 1;

    private static Dictionary<PartyRole, Vector2> SpotsAt(float time, Action<TeaP4PerfectAlexanderStateOverrides> pin, PartyRole player = CasterDps)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), Tuufless, 3, new ScenarioRunOptions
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
    public void TuuflessMarchesEastToWest()
    {
        var at = SpotsAt(22.5f, o =>
        {
            o.FinalWordMotionFirst = true;
            o.FinalWord[MainTank] = FinalWordDebuff.LightBeacon;
            o.FinalWord[OffTank] = FinalWordDebuff.DarkBeacon;
        });
        Assert.Multiple(() =>
        {
            Assert.That(at[MainTank].X, Is.LessThan(-10f), "light beacon west");
            Assert.That(at[OffTank].X, Is.GreaterThan(10f), "dark beacon east");
            foreach (var role in new[] { RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps })
            {
                Assert.That(at[role].X, Is.GreaterThan(8f).And.LessThan(at[OffTank].X), $"{role} just west of the dark beacon");
                Assert.That(MathF.Abs(at[role].Y), Is.LessThan(2f), role.ToString());
            }
        });
    }

    [Test]
    public void TuuflessSpreadsOnTheGrid()
    {
        var at = SpotsAt(46.5f, o => o.OpticalSpreadFirst = true);
        var grid = new Dictionary<PartyRole, Vector2>
        {
            [PhysRangedDps] = new(-9.5f, -9.5f), [MainTank] = new(0f, -9.5f), [CasterDps] = new(9.5f, -9.5f),
            [RegenHealer] = new(-9.5f, 0f), [ShieldHealer] = new(9.5f, 0f),
            [MeleeDpsA] = new(-9.5f, 9.5f), [OffTank] = new(0f, 9.5f), [MeleeDpsB] = new(9.5f, 9.5f),
        };
        Assert.Multiple(() =>
        {
            foreach (var (role, spot) in grid) Assert.That(Vector2.Distance(at[role], spot), Is.LessThan(2f), role.ToString());
        });
    }

    [TestCase(RegenHealer, MainTank, MainTank)]
    [TestCase(PhysRangedDps, MeleeDpsA, MeleeDpsA)]
    [TestCase(ShieldHealer, CasterDps, CasterDps)]
    [TestCase(RegenHealer, ShieldHealer, null)]
    public void TuuflessStacksSendOnlyTheLowerPriorityMarkOver(PartyRole first, PartyRole second, PartyRole? mover)
    {
        var at = SpotsAt(46.5f, o =>
        {
            o.OpticalSpreadFirst = false;
            o.OpticalStackTargets = [first, second];
        }, player: new[] { CasterDps, PhysRangedDps }.First(r => r != first && r != second));
        var west = new[] { RegenHealer, PhysRangedDps, MeleeDpsA, MainTank };
        Assert.Multiple(() =>
        {
            foreach (var role in Enum.GetValues<PartyRole>())
            {
                var goesWest = west.Contains(role) != (role == mover);
                Assert.That(at[role].X, goesWest ? Is.LessThan(-3f) : Is.GreaterThan(3f), role.ToString());
            }
        });
    }

    [Test]
    public void TuuflessJailsHealersFirstThenTanks()
    {
        var jailed = new List<PartyRole>();
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), Tuufless, 5, new ScenarioRunOptions
        {
            Overrides = o => ((TeaP4PerfectAlexanderStateOverrides)o).Practice = P4Practice.TemporalPrison,
            Probe = p =>
            {
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member && member.HasStatus(StatusId.TemporalPrison) && !jailed.Contains(role)) jailed.Add(role);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(jailed, Is.EqualTo(new[] { ShieldHealer, RegenHealer, OffTank, MainTank, PhysRangedDps, CasterDps }));
    }
}
