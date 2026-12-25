using System.Numerics;
using AsuMech.Core.SimObjects;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.M12s.M12sConstants;
using static AsuMech.Tests.NegativeRun;
using Scenario = AsuMech.Scenarios.M12s.CurtainCall.M12sCurtainCallScenario;
using Overrides = AsuMech.Scenarios.M12s.CurtainCall.M12sCurtainCallStateOverrides;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
public class M12sCurtainCallScenarioTests
{
    private static void DragonEast(Overrides o, bool rotting)
    {
        o.DragonEast = true;
        o.NorthWestSafe = true;
        o.PlayerRotting = rotting;
        o.CardinalPlatforms = false;
    }

    [Test]
    public void RottingFleshLeftOutOfTheCleaveKills()
        => Negative<Scenario>(MainTank)
            .Overrides<Overrides>(o => DragonEast(o, rotting: true))
            .TeleportAt(Scenario.SpotlightAt[^1] + 0.1f, to: new Vector2(19f, -14f))
            .ShouldKill(ActionId.CellDeath, MainTank);

    [Test]
    public void TwoBurstingGrotesqueriesOnTopOfEachOtherKillBoth()
        => Negative<Scenario>(MeleeDpsA)
            .Overrides<Overrides>(o => DragonEast(o, rotting: false))
            .TeleportAt(Scenario.SpotlightAt[^1] + 0.1f, to: new Vector2(14.1f, -9f))
            .ShouldKill(ActionId.DramaticLysis, MeleeDpsA, MeleeDpsB);

    [Test]
    public void AChainNeverPulledApartKillsTheirPair()
        => Negative<Scenario>(OffTank)
            .Overrides<Overrides>(o => DragonEast(o, rotting: true))
            .TeleportAt(Scenario.ChainsAt + 0.1f, to: new Vector2(0f, 0f))
            .ShouldKillSomeone(ActionId.ChainHeld);

    [Test]
    public void StayingInTheMiddleForTheBloodVesselsKills()
        => Negative<Scenario>(RegenHealer)
            .Overrides<Overrides>(o => DragonEast(o, rotting: true))
            .TeleportAt(Scenario.BurstCastAt + 0.5f, to: new Vector2(0f, 0f))
            .ShouldKill(ActionId.Burst, RegenHealer);

    [Test]
    public void StandingOverAHoleActThreeLeftFalls([Values] bool cardinal)
    {
        var hole = cardinal ? new Vector2(15f, -10f) : new Vector2(0f, -10f);
        var run = FallingAt(cardinal, Scenario.BoundaryAt + 0.2f, hole);
        Assert.That(run.Passed, Is.False, run.ToString);
    }

    [Test]
    public void TheHolesCloseAfterTheSpreads([Values] bool cardinal)
    {
        var hole = cardinal ? new Vector2(15f, -10f) : new Vector2(0f, -10f);
        var alive = false;
        ScenarioRun.Execute(typeof(Scenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = MainTank,
            Overrides = o => ((Overrides)o).CardinalPlatforms = cardinal,
            Takeovers = [new Takeover(Scenario.FloorMendsAt + 0.2f, hole)],
            StopAt = Scenario.FloorMendsAt + 2f,
            Probe = p =>
            {
                if (p.Crossed(Scenario.FloorMendsAt + 1.5f)) alive = p.Member(MainTank)!.IsAlive();
            },
        });
        Assert.That(alive, Is.True);
    }

    private static ScenarioRun FallingAt(bool cardinal, float time, Vector2 to)
        => ScenarioRun.Execute(typeof(Scenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = MainTank,
            Overrides = o => ((Overrides)o).CardinalPlatforms = cardinal,
            Takeovers = [new Takeover(time, to)],
        });

    // Its casts come from the zone's helper pool, leaving room in the client's 100 characters.
    [Test]
    public void CurtainCallLeavesRoomInTheClientsCharacterTable()
    {
        var peak = 0;
        var run = ScenarioRun.Execute(typeof(Scenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Finished = fake => peak = fake.BattleCharas.Peak + 1,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(peak, Is.LessThan(75));
    }
}
