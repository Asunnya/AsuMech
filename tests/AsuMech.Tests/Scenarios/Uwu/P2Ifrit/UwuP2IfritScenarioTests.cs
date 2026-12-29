using AsuMech.Scenarios.Legacy;
using System;
using System.Collections.Generic;
using AsuMech.Core.Game.Party;
using System.Linq;
using System.Numerics;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Uwu.P2Ifrit;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Uwu.UwuConstants;

namespace AsuMech.Tests;

public class UwuP2IfritScenarioTests
{
    [Test]
    public void RadiantPlumesShowTheirOmensWhileTheirCastersAreStillArriving()
    {
        var plumesCasting = 0;
        ScenarioRun.Execute(typeof(UwuP2IfritScenario), 0, 1234, new ScenarioRunOptions
        {
            PacketSpawnFrames = (2, 5),
            StopAt = 7f,
            WriteArtifactsOnFailure = false,
            Probe = probe =>
            {
                if (!probe.Crossed(6f)) return;
                plumesCasting = probe.World.Children.OfType<SimEnemy>()
                    .Count(e => e.IsCasting && e.CastActionId == ActionId.RadiantPlumePuddle);
            },
        });

        Assert.That(plumesCasting, Is.GreaterThan(0));
    }

    // The bots take it under knockback immunity; the player, off the AI, takes the push.
    [Test]
    public void VulcanBurstThrowsWhoeverHasNoKnockbackImmunityFifteenYalms()
    {
        Vector3 playerBefore = default, playerAfter = default, botBefore = default, botAfter = default;
        ScenarioRun.Execute(typeof(UwuP2IfritScenario), 0, 1234, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            StopAt = 25.5f,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(22f, Vector2.Zero)],
            Probe = probe =>
            {
                if (probe.Crossed(23.5f)) (playerBefore, botBefore) = (probe.Member(CasterDps)!.Position, probe.Member(PhysRangedDps)!.Position);
                if (probe.Crossed(25.4f)) (playerAfter, botAfter) = (probe.Member(CasterDps)!.Position, probe.Member(PhysRangedDps)!.Position);
            },
        });
        Assert.That(Vector3.Distance(playerAfter, playerBefore), Is.EqualTo(15f).Within(0.5f));
        Assert.That(Vector3.Distance(botAfter, botBefore), Is.LessThan(1f));
    }

    private const int Lpdu = 1;

    [Test]
    public void LpduOffTankHoldsIfritThroughTheFirstThreeIncineratesAndTheTanksTradeTheLastThree()
    {
        float[] moments = [20f, 26.3f, 29.4f, 33.5f, 39f, 138.9f, 142.0f, 146.1f];
        var facedTanks = new List<PartyRole>();
        var offTankInvulns = new List<bool>();
        var run = ScenarioRun.Execute(typeof(UwuP2IfritScenario), Lpdu, 1234, new ScenarioRunOptions
        {
            Probe = probe =>
            {
                if (!moments.Any(probe.Crossed)) return;
                var ifrit = Ifrit(probe);
                facedTanks.Add(new[] { MainTank, OffTank }.MinBy(role => TurnTowards(ifrit, probe.Member(role)!)));
                offTankInvulns.Add(DamageSolver.IsInvulnerable(probe.Member(OffTank)!));
            },
        });

        Assert.That(run.Deaths, Is.Empty);
        Assert.That(facedTanks, Is.EqualTo(new[] { OffTank, OffTank, OffTank, OffTank, MainTank, MainTank, OffTank, MainTank }));
        Assert.That(offTankInvulns, Is.EqualTo(new[] { false, true, true, true, false, false, false, false }));
    }

    [Test]
    public void AProvokeTurnsIfritToTheOtherTankOnAnyStrat()
    {
        var turnedAway = 0f;
        ScenarioRun.Execute(typeof(UwuP2IfritScenario), 0, 1234, new ScenarioRunOptions
        {
            StopAt = 22f,
            WriteArtifactsOnFailure = false,
            Probe = probe =>
            {
                if (probe.Crossed(18f)) Ifrit(probe).Provoke(probe.Member(OffTank)!);
                if (probe.Crossed(21f)) turnedAway = TurnTowards(Ifrit(probe), probe.Member(OffTank)!);
            },
        });
        Assert.That(turnedAway, Is.LessThan(0.1f));
    }

    [Test]
    public void LpduRunsTheLastDashesCounterclockwiseToTheFlamingClonesKindOfDirection([Range(0, 15)] int seed)
    {
        UwuP2IfritState? state = null;
        float before = 0f, after = 0f, healer = 0f;
        var run = ScenarioRun.Execute(typeof(UwuP2IfritScenario), Lpdu, seed, new ScenarioRunOptions
        {
            StopAt = 134f,
            Probe = probe =>
            {
                state = ((UwuP2IfritScenario)probe.Game.ActiveScenario!).LastState;
                if (probe.Crossed(125.9f)) before = Bearing(probe.Member(CasterDps)!);
                if (!probe.Crossed(133f)) return;
                after = Bearing(probe.Member(CasterDps)!);
                healer = Bearing(probe.Member(state!.HowlThird)!);
            },
        });

        Assert.That(run.Deaths, Is.Empty);
        var lastNail = state!.NailKillBearings[3];
        var flamingCloneOnACardinal = state.NailKillBearings[state.AwakenedDash] % 90f == 0f;
        Assert.That(Turn(lastNail, before), Is.EqualTo(0f).Within(8f), "starts in front of the last nail's clone");
        Assert.That(Turn(before, after), Is.EqualTo(flamingCloneOnACardinal ? -90f : -45f).Within(8f));
        Assert.That(MathF.Abs(Turn(after, healer)), Is.EqualTo(180f).Within(8f), "the Searing Wind healer stays opposite");
    }

    private static SimEnemy Ifrit(ScenarioProbe probe) => probe.World.Children.OfType<SimEnemy>()
        .First(e => e is { IsActive: true, Targetable: true } && e.SpawnConfig.BNpcBaseId == BNpcBaseId.Ifrit);

    private static float TurnTowards(SimEnemy from, SimCharacter to) =>
        MathF.Abs(MathF.IEEERemainder(UwuP2IfritState.Facing(from.Position, to.Position) - from.Rotation, MathF.Tau));

    private static float Bearing(SimCharacter member) => MathF.Atan2(member.Position.X, -member.Position.Z) * 180f / MathF.PI;

    private static float Turn(float from, float to) => MathF.IEEERemainder(to - from, 360f);
}
