using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.Dsr;
using AsuMech.Scenarios.Dsr.P1Knights;
using AsuMech.Scenarios.Dsr.P4Rewind;
using AsuMech.Scenarios.Dsr.P5Wrath;
using FFXIVClientStructs.FFXIV.Client.Game.Network;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
public class DsrP4RewindScenarioTests
{
    // The last press whose status is on him as the spear's debuff lands.
    private const float LastGoodPress = DsrP4RewindScenario.RecoveryDownLands - DsrP4RewindScenario.LimitBreakReachesHim;

    [Test]
    public void EveryStratSavesHaurchefantInEverySeat([Range(0, 3)] int strat, [Values] PartyRole seat, [Values(1, 2, 3)] int seed)
    {
        var debuff = 0;
        var standing = false;
        var run = ScenarioRun.Execute(typeof(DsrP4RewindScenario), strat, seed, new ScenarioRunOptions
        {
            PlayerRole = seat,
            Probe = p =>
            {
                if (p.Crossed(DsrP4RewindScenario.RecoveryDownLands + 0.1f)) debuff = RecoveryDown(p);
                if (p.Crossed(DsrP4RewindScenario.SpearBreaks + 1f)) standing = Haurchefant(p) is { HpFraction: > 0f };
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString());
            Assert.That(debuff, Is.EqualTo(StatusId.HpRecoveryDownWeak));
            Assert.That(standing, Is.True);
        });
    }

    // The session closes a second after the last event.
    [Test]
    public void TheRunEndsAsDarkThordanWouldAppear()
    {
        var ended = 0f;
        ScenarioRun.Execute(typeof(DsrP4RewindScenario), 0, 1, new ScenarioRunOptions { Probe = p => ended = p.Time });
        Assert.That(ended, Is.EqualTo(64.8f + 1f).Within(0.1f));
    }

    [TestCase(MainTank)]
    [TestCase(OffTank)]
    public void ThePlayerTanksOwnLimitBreakSavesHim(PartyRole tank)
        => Assert.That(PlayedTank(tank, pressAt: 11.6f).Passed, Is.True);

    [Test]
    public void ALimitBreakJustInTimeStillSavesHim()
        => Assert.That(PlayedTank(MainTank, LastGoodPress - 0.1f).Passed, Is.True);

    // Never pressed: the strong shockwave takes him in seven hits.
    [TestCase(MainTank)]
    [TestCase(OffTank)]
    public void ThePlayerTankWhoNeverPressesLosesHim(PartyRole tank)
    {
        var run = PlayedTank(tank, pressAt: null);
        AssertLost(run, "limit break");
        Assert.That(run.MechanicFailures[0].Time, Is.EqualTo(DsrP4RewindScenario.FirstShockwave + 6 * 1.07f).Within(0.1f));
    }

    [Test]
    public void ALimitBreakTooLateLeavesHimBeyondHealing()
    {
        var run = PlayedTank(MainTank, LastGoodPress + 0.1f);
        AssertLost(run, "limit break");
        Assert.That(run.MechanicFailures[0].Time, Is.GreaterThan(25f), "it still wears the spear down");
    }

    [Test]
    public void ALimitBreakBeforeHeRunsInMissesHim()
        => AssertLost(PlayedTank(MainTank, DsrP4RewindScenario.HaurchefantArrives - DsrP4RewindScenario.LimitBreakReachesHim - 0.3f), "limit break");

    // With the sim's actions off the button does nothing, so nothing is asked of the player.
    [Test]
    public void ATankWhoseActionsAreOffIsCoveredFor()
    {
        var run = ScenarioRun.Execute(typeof(DsrP4RewindScenario), 0, 1, PlayedTankOptions(MainTank, null) with { UserActionsEnabled = false });
        Assert.That(run.Passed, run.ToString());
    }

    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    public void AHealerWhoNeverHealsHimLosesHim(PartyRole healer)
        => AssertLost(PlayedHealer(healer), "single-target heals");

    [TestCase(RegenHealer, new[] { 23.4f, 29.0f, 35.2f, 40.6f })]
    [TestCase(ShieldHealer, new[] { 25.9f, 32.0f, 38.6f, 41.9f })]
    public void AHealersOwnHealsKeepHimUp(PartyRole healer, float[] heals)
        => Assert.That(PlayedHealer(healer, heals).MechanicFailures, Is.Empty);

    // Heals land on him only from the healers, and only up to full.
    [Test]
    public void HealsRaiseHimByAFifthUpToFull()
    {
        var hp = new List<float>();
        ScenarioRun.Execute(typeof(DsrP4RewindScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = RegenHealer,
            StopAt = 24f,
            Probe = p =>
            {
                if (!p.Crossed(23f) || Haurchefant(p) is not { } him) return;
                hp.Add(him.HpFraction);
                him.NoteAttack(p.Member(CasterDps)!);
                hp.Add(him.HpFraction);
                him.NoteAttack(p.Member(RegenHealer)!);
                hp.Add(him.HpFraction);
                him.NoteAttack(p.Member(RegenHealer)!);
                hp.Add(him.HpFraction);
            },
        });
        Assert.That(hp, Has.Count.EqualTo(4));
        Assert.Multiple(() =>
        {
            Assert.That(hp[0], Is.LessThan(0.95f));
            Assert.That(hp[1], Is.EqualTo(hp[0]));
            Assert.That(hp[2], Is.EqualTo(MathF.Min(1f, hp[0] + 0.2f)).Within(0.001f));
            Assert.That(hp[3], Is.EqualTo(1f));
        });
    }

    // What is under way plays on for six seconds, then phase 2's Thordan is back and nobody has died.
    [Test]
    public void LosingHimGoesBackToPhaseTwo()
    {
        const float Dies = DsrP4RewindScenario.FirstShockwave + 6 * 1.07f;
        bool prisonHeld = false, thordan = false, darkThordan = false, free = false;
        var run = ScenarioRun.Execute(typeof(DsrP4RewindScenario), 0, 1, PlayedTankOptions(MainTank, null) with
        {
            Probe = p =>
            {
                if (p.Crossed(Dies + 5f)) prisonHeld = p.Member(RegenHealer)!.HasStatus(StatusId.PlanarImprisonment);
                if (!p.Crossed(Dies + 6.5f)) return;
                thordan = Spawned(p, BNpcBaseId.Thordan) is not null;
                darkThordan = Spawned(p, BNpcBaseId.Charibert) is not null;
                free = !p.Member(RegenHealer)!.HasStatus(StatusId.PlanarImprisonment);
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty);
            Assert.That(prisonHeld, Is.True);
            Assert.That(thordan, Is.True);
            Assert.That(darkThordan, Is.False, "the prison is over");
            Assert.That(free, Is.True);
        });
    }

    [Test]
    public void LeavingThePrisonIsLethal()
    {
        var run = ScenarioRun.Execute(typeof(DsrP4RewindScenario), 0, 1, new ScenarioRunOptions { PlayerRole = CasterDps, WriteArtifactsOnFailure = false, Takeovers = [new Takeover(12f, Vector2.Zero)] });
        Assert.That(run.Deaths.Select(d => (d.Role, d.Cause)), Is.EqualTo(new[] { (CasterDps, "Left the Planar Prison") }));
    }

    // The healers take the first pair of cones; one who stays there takes the second as well, and may
    // clip the melee baiting beside them.
    [Test]
    public void ASecondBrightwingIsLethal([Range(1, 20)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(DsrP4RewindScenario), 0, seed, new ScenarioRunOptions { PlayerRole = RegenHealer, WriteArtifactsOnFailure = false, Takeovers = [new Takeover(19f, new Vector2(-9.8f, 7f))] });
        var first = run.Deaths.Where(d => d.Time < DsrP4RewindScenario.BrightwingBaits[1] + 0.5f).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(first.Select(d => d.Role), Does.Contain(RegenHealer).And.SubsetOf(new[] { RegenHealer, MeleeDpsA }));
            Assert.That(first.Select(d => d.ActionId), Is.All.EqualTo(ActionId.Brightwing));
        });
    }

    [Test]
    public void StandingOnASkyblindPuddleIsLethal()
        => Negative<DsrP4RewindScenario>(CasterDps)
            .TeleportAt(26f, to: new Vector2(-5f, 0f))
            .ShouldKill(ActionId.Skyblind, CasterDps);

    [Test]
    public void HaurchefantIsAnAllyAndTheKnightsAreNot()
    {
        FakeGame.Install();
        Assert.Multiple(() =>
        {
            Assert.That(Battalion(BNpcBaseId.Haurchefant), Is.Zero);
            Assert.That(Battalion(BNpcBaseId.Charibert), Is.EqualTo(4));
        });
    }

    private static unsafe byte Battalion(uint baseId)
    {
        var bytes = new DsrP4RewindScenario().BuildSpawnTemplate(baseId, 1, 100)!;
        fixed (byte* p = bytes) return ((SpawnNpcPacket*)p)->Common.Battalion;
    }

    private static void AssertLost(ScenarioRun run, string reason)
    {
        Assert.Multiple(() =>
        {
            Assert.That(run.Failure, Is.Null);
            Assert.That(run.MechanicFailures, Has.Count.EqualTo(1), run.ToString());
            Assert.That(run.MechanicFailures.FirstOrDefault()?.Reason, Does.Contain("Haurchefant died").And.Contain(reason));
        });
    }

    private static ScenarioRun PlayedTank(PartyRole tank, float? pressAt)
        => ScenarioRun.Execute(typeof(DsrP4RewindScenario), 0, 1, PlayedTankOptions(tank, pressAt));

    // The player's bot is dropped before the limit break, so the press is theirs alone.
    private static ScenarioRunOptions PlayedTankOptions(PartyRole tank, float? pressAt) => new()
    {
        PlayerRole = tank,
        UserActionsEnabled = true,
        Overrides = o => ((DsrP4RewindStateOverrides)o).LimitBreakTank = tank,
        Takeovers = [new Takeover(8f, null), new Takeover(31.9f, TankBait(tank)), new Takeover(35.4f, TankDrop(tank)), new Takeover(41f, new Vector2(0f, -2f))],
        Probe = p => { if (pressAt is { } at && p.Crossed(at)) PressLimitBreak(p, tank); },
    };

    private static ScenarioRun PlayedHealer(PartyRole healer, params float[] heals)
        => ScenarioRun.Execute(typeof(DsrP4RewindScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = healer,
            Takeovers = [new Takeover(22.5f, healer == RegenHealer ? new Vector2(-5f, -0.8f) : new Vector2(-5f, 0.8f)), new Takeover(26f, new Vector2(-11f, 1f)), new Takeover(41f, new Vector2(0f, -2f))],
            Probe = p => { if (heals.Any(p.Crossed)) Haurchefant(p)?.NoteAttack(p.Member(healer)!); },
        });

    private static Vector2 TankBait(PartyRole tank) => new(tank == MainTank ? -9.8f : -12.2f, 7f);

    private static Vector2 TankDrop(PartyRole tank) => new(-16.5f, tank == MainTank ? 1.7f : 3.3f);

    private static void PressLimitBreak(ScenarioProbe p, PartyRole role)
    {
        var tank = (SimPlayer)p.Member(role)!;
        var limitBreak = LimitBreakHandler.ActionId(tank.ClassJob, 3);
        JobActions.ApplyEffects(tank, limitBreak, (ulong)tank.GameObjectId, Random.Shared);
        LimitBreakHandler.Resolve(p.World.Party, tank, limitBreak);
    }

    private static SimEnemy? Spawned(ScenarioProbe p, uint baseId) => p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && e.BNpcBaseId == baseId);

    private static SimEnemy? Haurchefant(ScenarioProbe p) => Spawned(p, BNpcBaseId.Haurchefant);

    private static int RecoveryDown(ScenarioProbe p)
        => new[] { StatusId.HpRecoveryDownWeak, StatusId.HpRecoveryDownFull }.FirstOrDefault(s => Haurchefant(p)?.HasStatus(s) == true);
}
