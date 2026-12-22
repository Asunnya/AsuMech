using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top;
using AsuMech.Scenarios.Top.P1Pantokrator;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P1Pantokrator;

// The first Flame Thrower pair points N-S and the pair turns clockwise, 30 degrees every 2 s from
// 16.3: a spot due south of Omega is clear from 16.3 until 28.3. Groups keep 45 degrees ahead of
// the sweep, 10 out; at the first set (22.29) they stand SE and NW, well clear of that spot.
public class TopP1PantokratorScenarioTests
{
    private static readonly Vector2 DueSouth = new(0.1f, 7.2f);
    private const float FirstSet = 22.29f;

    private static NegativeRun<TopP1PantokratorScenario> Pantokrator(PartyRole player, Action<TopP1PantokratorStateOverrides>? tweak = null)
        => Negative<TopP1PantokratorScenario>(player)
            .Overrides<TopP1PantokratorStateOverrides>(o =>
            {
                o.FirstFlameThrower = 0f;
                o.Spin = PantokratorSpin.Clockwise;
                tweak?.Invoke(o);
            });

    private static TopP1PantokratorState? StateOf(ScenarioProbe p) => (p.Game.ActiveScenario as TopP1PantokratorScenario)?.LastState;

    private static PartyRole[] PartyOf(TopP1PantokratorState state, PartyRole player, params int[] numbers)
    {
        var left = TopLightParties.SplitByInLine(state.WithNumber);
        return PerRole.All.Where(role => left[role] == left[player] && numbers.Contains(state.NumberOf(role))).ToArray();
    }

    // As NA groups stand: H1's party south-west and H2's north-east, then H1 west and H2 east for the lasers.
    [Test]
    public void NaPartiesStartSouthWestAndNorthEastAndSpreadOnTheirOwnSides()
    {
        var start = new Dictionary<PartyRole, Vector3>();
        var spread = new Dictionary<PartyRole, Vector3>();
        var run = ScenarioRun.Execute(typeof(TopP1PantokratorScenario), 0, 3, new ScenarioRunOptions
        {
            Probe = p =>
            {
                var into = p.Time is > 6f and < 10f ? start : p.Time is > 47f and < 48.9f ? spread : null;
                if (into is not null) foreach (var role in PerRole.All) into[role] = p.Member(role)!.Position;
            },
        });
        Assert.That(run.Passed, run.ToString());
        foreach (var role in new[] { MainTank, RegenHealer, MeleeDpsA, CasterDps })
            Assert.That((start[role].X < 0, start[role].Z > 0), Is.EqualTo((true, true)), $"{role} starts south-west");
        foreach (var role in new[] { OffTank, ShieldHealer, MeleeDpsB, PhysRangedDps })
            Assert.That((start[role].X > 0, start[role].Z < 0), Is.EqualTo((true, true)), $"{role} starts north-east");
        Assert.That(new[] { RegenHealer, MeleeDpsA, CasterDps }.All(role => spread[role].X < 0), "H1, M1, R2 spread west");
        Assert.That(new[] { ShieldHealer, MeleeDpsB, PhysRangedDps }.All(role => spread[role].X > 0), "H2, M2, R1 spread east");
    }

    // Short of helpers, one was moved for a puddle mid-cast and its Flame Thrower went off from there.
    [Test]
    public void NoHelperIsMovedMidCastWhenTheClientDroppedSome([Values(0, 1)] int strat)
    {
        var dropped = false;
        var run = ScenarioRun.Execute(typeof(TopP1PantokratorScenario), strat, 1785928956, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                var fake = (FakeBattleCharas)Natives.BattleCharas;
                fake.DropsPacketSpawnsFromSlot = p.Time < 0.5f ? 28 : int.MaxValue;
                dropped |= p.Time < 0.1f;
            },
        });
        Assert.That(dropped);
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void StandingInTheFirstFlameThrowerKills()
        => Pantokrator(MeleeDpsA)
            .TeleportAt(15.5f, to: new(0f, -8f))
            .ShouldKill(ActionId.FlameThrower_7B0D, MeleeDpsA);

    [Test]
    public void StandingStillUnderABallisticImpactKills()
        => Pantokrator(PhysRangedDps, o => o.Number[PhysRangedDps] = 1)
            .TeleportAt(19.6f, to: DueSouth)
            .ShouldKill(ActionId.BallisticImpact, PhysRangedDps);

    [Test]
    public void LeavingTheLineStackKillsTheTwoLeftInIt()
    {
        PartyRole[] stack = [];
        Pantokrator(CasterDps, o => o.Number[CasterDps] = 2)
            .At(11f, p => stack = PartyOf(StateOf(p)!, CasterDps, 3, 4))
            .TeleportAt(21f, to: DueSouth)
            .Play()
            .ShouldKill(ActionId.CondensedWaveCannonKyrios, stack);
    }

    [Test]
    public void AMissileKeptInTheStackKillsEveryoneItCatches()
    {
        PartyRole[] stack = [];
        var lineHolder = ShieldHealer;
        Pantokrator(ShieldHealer, o => o.Number[ShieldHealer] = 1)
            .At(11f, p =>
            {
                stack = PartyOf(StateOf(p)!, ShieldHealer, 1, 2, 3, 4);
                lineHolder = PartyOf(StateOf(p)!, ShieldHealer, 3).Single();
            })
            .At(FirstSet - 0.05f, p => p.Member(ShieldHealer)!.SetPosition(p.Member(lineHolder)!.Position))
            .Play()
            .ShouldKill(ActionId.GuidedMissileKyrios, stack);
    }

    [Test]
    public void ANonTankUnderTheTankConesDies()
        => Pantokrator(RegenHealer, o => o.WaveCannon[RegenHealer] = 2)
            .TeleportAt(48f, to: new(0f, -12f))
            .ShouldKill(ActionId.DiffuseWaveCannonKyrios, RegenHealer);

    [Test]
    public void ATankLeavingTheNorthHandsItsConeToTheParty()
        => Pantokrator(OffTank)
            .TeleportAt(48f, to: new(0f, 0f))
            .ShouldKillSomeone(ActionId.DiffuseWaveCannonKyrios);

    [Test]
    public void TwoWaveCannonTargetsSharingALineKillEachOther()
    {
        var other = RegenHealer;
        Pantokrator(RegenHealer, o => o.WaveCannon[RegenHealer] = 1)
            .At(11f, p => other = StateOf(p)!.FirstWaveCannons.First(role => role != RegenHealer))
            .At(48.9f, p => p.Member(RegenHealer)!.SetPosition(p.Member(other)!.Position * 0.6f))
            .Play()
            .ShouldKill(ActionId.WaveCannonKyrios, RegenHealer, other);
    }
}
