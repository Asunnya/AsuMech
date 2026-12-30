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

    private const int Kr = 2;

    [Test]
    public void KrOffTankTakesTheFirstThreeIncineratesAndTheMainTankTheLastThree()
    {
        float[] moments = [26.3f, 29.4f, 33.5f, 138.9f, 142.0f, 146.1f];
        var faced = new List<(PartyRole Tank, bool Invulnerable)>();
        var run = ScenarioRun.Execute(typeof(UwuP2IfritScenario), Kr, 1234, new ScenarioRunOptions
        {
            Probe = probe =>
            {
                if (!moments.Any(probe.Crossed)) return;
                var tank = new[] { MainTank, OffTank }.MinBy(role => TurnTowards(Ifrit(probe), probe.Member(role)!));
                faced.Add((tank, DamageSolver.IsInvulnerable(probe.Member(tank)!)));
            },
        });

        Assert.That(run.Deaths, Is.Empty);
        Assert.That(faced, Is.EqualTo(new[] { (OffTank, true), (OffTank, true), (OffTank, true), (MainTank, true), (MainTank, true), (MainTank, true) }));
    }

    [Test]
    public void KrRunsTheLastDashesClockwiseFromTheEasternEndOfTheLastNailsLane([Range(0, 15)] int seed)
    {
        UwuP2IfritState? state = null;
        float before = 0f, after = 0f, healer = 0f, parked = 0f;
        var run = ScenarioRun.Execute(typeof(UwuP2IfritScenario), Kr, seed, new ScenarioRunOptions
        {
            StopAt = 139f,
            Probe = probe =>
            {
                state = ((UwuP2IfritScenario)probe.Game.ActiveScenario!).LastState;
                if (probe.Crossed(125.9f)) before = Bearing(probe.Member(CasterDps)!);
                if (probe.Crossed(133f)) (after, healer) = (Bearing(probe.Member(CasterDps)!), Bearing(probe.Member(state!.HowlThird)!));
                if (probe.Crossed(138.9f)) parked = Bearing(Ifrit(probe));
            },
        });

        Assert.That(run.Deaths, Is.Empty);
        var lastNail = state!.NailKillBearings[3];
        var flamingCloneOnAnIntercardinal = state.NailKillBearings[state.AwakenedDash] % 90f != 0f;
        Assert.That(before, Is.InRange(40f, 140f), "north-east or south-east");
        Assert.That(MathF.Abs(Turn(lastNail, before)) % 180f, Is.EqualTo(0f).Within(8f).Or.EqualTo(180f).Within(8f), "on the last nail's lane");
        Assert.That(Turn(before, after), Is.EqualTo(flamingCloneOnAnIntercardinal ? 90f : 45f).Within(8f));
        Assert.That(MathF.Abs(Turn(after, healer)), Is.EqualTo(180f).Within(8f), "the Searing Wind healer stays opposite");
        Assert.That(Turn(after, parked), Is.EqualTo(0f).Within(8f), "Ifrit is held where the party arrived");
    }

    [Test]
    public void KrRunningTheLastDashesCounterclockwiseDies([Range(0, 3)] int seed)
    {
        var start = 0f;
        var run = ScenarioRun.Execute(typeof(UwuP2IfritScenario), Kr, seed, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            StopAt = 134f,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(126.3f, null)],
            Probe = probe =>
            {
                var player = probe.Member(MeleeDpsA)!;
                if (probe.Crossed(126.2f)) start = Bearing(player);
                if (probe.Time > 126.3f) player.SetPosition(UwuP2IfritState.AtBearing(start - MathF.Min(45f, (probe.Time - 126.3f) * 20f), 17f));
            },
        });
        Assert.That(run.Deaths.Select(d => d.Role), Does.Contain(MeleeDpsA));
    }

    [Test]
    public void KrTakesIfritToTheTrueNorthEastWhateverTheNails([Range(0, 5)] int seed)
    {
        Vector3 ifrit = default;
        var searing = 0f;
        var run = ScenarioRun.Execute(typeof(UwuP2IfritScenario), Kr, seed, new ScenarioRunOptions
        {
            StopAt = 90f,
            Probe = probe =>
            {
                if (!probe.Crossed(88.5f)) return;
                ifrit = Ifrit(probe).Position;
                searing = Bearing(probe.Member(((UwuP2IfritScenario)probe.Game.ActiveScenario!).LastState!.HowlSecond)!);
            },
        });
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(MathF.Atan2(ifrit.X, -ifrit.Z) * 180f / MathF.PI, Is.EqualTo(45f).Within(8f));
        Assert.That(searing, Is.EqualTo(135f).Within(5f));
    }
}
