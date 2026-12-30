using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Tea.P4PerfectAlexander;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TeaP4PerfectAlexanderKrAiTests
{
    private static Dictionary<PartyRole, Vector2> SpotsAt(float time, Action<TeaP4PerfectAlexanderStateOverrides> pin)
        => TeaKrStratTests.SpotsAt<TeaP4PerfectAlexanderScenario, TeaP4PerfectAlexanderStateOverrides>(time, 3, pin);

    [TestCase(MainTank, MeleeDpsB, new PartyRole[0])]
    [TestCase(MainTank, OffTank, new[] { OffTank, MeleeDpsA })]
    [TestCase(OffTank, ShieldHealer, new[] { ShieldHealer, MeleeDpsA })]
    [TestCase(MeleeDpsB, CasterDps, new[] { MeleeDpsB, ShieldHealer })]
    public void OpticalStacksPutSupportsNorthAndSwapOneForOne(PartyRole first, PartyRole second, PartyRole[] swapped)
    {
        var at = SpotsAt(46.5f, o =>
        {
            o.OpticalSpreadFirst = false;
            o.OpticalStackTargets = [first, second];
        });
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
                Assert.That(at[role].Y, role.IsDps() != swapped.Contains(role) ? Is.GreaterThan(4f) : Is.LessThan(-4f), role.ToString());
        });
    }

    [Test]
    public void OpticalSpreadKeepsTheShieldHealerInTheMiddleAndEveryoneApart()
    {
        var at = SpotsAt(46.5f, o => o.OpticalSpreadFirst = true);
        Assert.That(at[ShieldHealer].Length(), Is.LessThan(1f));
        Assert.That(at[MainTank].Y, Is.LessThan(-8f));
        var closest = PerRole.All.SelectMany(a => PerRole.All.Where(b => b > a).Select(b => Vector2.Distance(at[a], at[b]))).Min();
        Assert.That(closest, Is.GreaterThan(6f));
    }

    // Off the spread on purpose: standing on the shield healer costs both.
    [Test]
    public void StandingOnTheMiddleOfTheSpreadKills()
    {
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), TeaKrStratTests.StratOf(typeof(TeaP4PerfectAlexanderScenario)), 3, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            WriteArtifactsOnFailure = false,
            StopAt = 55f,
            Overrides = o => ((TeaP4PerfectAlexanderStateOverrides)o).OpticalSpreadFirst = true,
            Takeovers = [new Takeover(45f, new Vector2(0.5f, 0f))],
        });
        Assert.That(run.Deaths.Select(d => d.Role), Does.Contain(MainTank));
    }
}
