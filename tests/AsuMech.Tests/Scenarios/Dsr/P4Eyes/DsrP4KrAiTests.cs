using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr.P4Eyes;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class DsrP4KrAiTests
{
    private static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // The supports pop the yellow orbs with red, pass it to their own partner, and the DPS pop the blue ones.
    [Test]
    public void TheSupportsStartRedAndHandItToTheDps([Values(1, 2, 3, 4)] int seed)
    {
        PartyRole[] atTheYellowOrbs = [], atTheBlueOrbs = [];
        Run(seed, 48f, p =>
        {
            if (p.Crossed(DsrP4EyesScenario.OrbSpawnTime + 4.7f)) atTheYellowOrbs = Red(p);
            if (p.Crossed(46.2f)) atTheBlueOrbs = Red(p);
        });
        Assert.Multiple(() =>
        {
            Assert.That(atTheYellowOrbs, Is.EquivalentTo(new[] { MainTank, OffTank, RegenHealer, ShieldHealer }));
            Assert.That(atTheBlueOrbs, Is.EquivalentTo(Dps));
        });
    }

    [Test]
    public void TanksPopWestAndHealersEast()
    {
        var at = DsrKr.At<DsrP4EyesScenario>(1, DsrP4EyesScenario.OrbSpawnTime + 6.5f);
        Assert.Multiple(() =>
        {
            Assert.That(new[] { MainTank, OffTank }.Select(r => at[r].X), Is.All.LessThan(-10f));
            Assert.That(new[] { RegenHealer, ShieldHealer }.Select(r => at[r].X), Is.All.GreaterThan(10f));
        });
    }

    [Test]
    public void TheHealersTakeTheSecondDivesRedAndTheTanksTheFirst([Values(1, 2, 3)] int seed)
    {
        var red = new List<PartyRole[]>();
        Run(seed, DsrP4EyesScenario.DiveTimes[3], p =>
        {
            foreach (var dive in DsrP4EyesScenario.DiveTimes)
                if (p.Crossed(dive - 0.2f)) red.Add(Red(p));
        });
        Assert.Multiple(() =>
        {
            Assert.That(red[0], Is.EquivalentTo(Dps));
            Assert.That(red[1].Except(red[0]), Is.EquivalentTo(new[] { MainTank, OffTank }));
            Assert.That(red[2].Except(red[1]), Is.EquivalentTo(new[] { RegenHealer, ShieldHealer }));
        });
    }

    [Test]
    public void AHealerKeepingRedLeavesTheRangedsBlueOrbDeadly()
        => Negative<DsrP4EyesScenario>(RegenHealer, DsrKr.Index<DsrP4EyesScenario>())
            .TeleportAt(41.5f, to: new(0f, 12f))
            .ShouldKill(ActionId.FlareStarUnpopped, AllBut());

    private static PartyRole[] Red(ScenarioProbe p) => PerRole.All.Where(r => p.Member(r)!.HasStatus(StatusId.Clawbound)).ToArray();

    private static void Run(int seed, float stopAt, Action<ScenarioProbe> probe)
    {
        var run = ScenarioRun.Execute(typeof(DsrP4EyesScenario), DsrKr.Index<DsrP4EyesScenario>(), seed, new ScenarioRunOptions { StopAt = stopAt, Probe = probe });
        Assert.That(run.Failure, Is.Null, run.ToString);
    }
}
