using System.Numerics;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Ucob.P3Quickmarch;
using AsuMech.Scenarios.Ucob.P3SeventhUmbralEra;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Ucob.UcobConstants;
using static AsuMech.Tests.NegativeRun;
using Scenario = AsuMech.Scenarios.Ucob.P3SeventhUmbralEra.UcobP3SeventhUmbralEraScenario;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; Bahamut Prime sits at the centre and the main tank
// holds him north from Bahamut's targetable on.
public class UcobP3SeventhUmbralEraScenarioTests
{
    private const int Tuufless = 1;

    [Test]
    public void StandingNearTheEdgeForTheKnockbackKills()
        => Negative<Scenario>(PhysRangedDps)
            .TeleportAt(Scenario.SeventhUmbralEra - 0.5f, to: new Vector2(0f, 16f))
            .ShouldKill(TheEnvironment, PhysRangedDps);

    [Test]
    public void StandingInFrontOfBahamutForFlareBreathKills()
        => Negative<Scenario>(RegenHealer)
            .TeleportAt(Scenario.FlareBreath - 1f, to: new Vector2(0f, -8f))
            .ShouldKill(ActionId.FlareBreath, RegenHealer);

    [Test]
    public void TheBotsClear([Values(0, Tuufless)] int strat, [Values(1, 2, 3)] int seed)
        => Negative<Scenario>(OffTank, strat)
            .Seed(seed)
            .ShouldKillNoOneElse();

    [TestCase(false)]
    [TestCase(true)]
    public void ContinuingIntoQuickmarchBringsTheDragons(bool carryOn)
    {
        var started = new List<IScenario>();
        var dragons = new HashSet<uint>();
        var run = ScenarioRun.Execute(typeof(Scenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            Overrides = o => ((UcobP3SeventhUmbralEraStateOverrides)o).ContinueIntoQuickmarch = carryOn,
            Started = started.Add,
            Probe = p =>
            {
                foreach (var enemy in p.World.Children.OfType<SimEnemy>())
                    if (enemy.BNpcBaseId is BNpcBaseId.NaelDeusDarnus or BNpcBaseId.Twintania) dragons.Add(enemy.BNpcBaseId);
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(started.Select(s => s.GetType()),
            Is.EqualTo(carryOn ? new[] { typeof(Scenario), typeof(UcobP3QuickmarchScenario) } : new[] { typeof(Scenario) }));
        Assert.That(dragons, Has.Count.EqualTo(carryOn ? 2 : 0));
    }
}
