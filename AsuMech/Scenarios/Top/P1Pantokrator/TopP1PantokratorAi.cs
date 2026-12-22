using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorAi : IScenarioAi<TopP1PantokratorState>
{
    public string Name => "NA";

    private const float StartRadius = 12f;
    private const float GroupRadius = 10f;
    private const float LeftStartBearing = 45f;
    private const float RightStartBearing = 225f;
    private const float AheadOfFlameThrower = 45f;
    private const float SweepPerSecond = TopP1PantokratorState.FlameThrowerStep / 2f;
    private const float Step = 0.5f;
    private const float RegroupAfterFlex = 10.7f;
    private const float ReadTheSpin = 12.8f;
    private const float SpreadForWaveCannons = 42.4f;
    private const float FirstFlameThrowerResolves = TopP1PantokratorScenario.FirstFlameThrowerAt + TopP1PantokratorScenario.FlameThrowerResolvesAfter;

    private static readonly TopP1PantokratorMissileRun MissileRunAlongTheWall = new(Rejoins: 1.9f,
        (-5.2f, 61.6f, 17.4f),
        (0.7f, 40f, 15f));

    private static readonly Dictionary<PartyRole, Vector2> StaticSpreads = new()
    {
        [MainTank] = new(1.8f, -15.9f),
        [OffTank] = new(0.3f, -15.2f),
        [RegenHealer] = new(11.9f, -1.0f),
        [MeleeDpsA] = new(9.7f, 6.2f),
        [CasterDps] = new(3.6f, 10.2f),
        [PhysRangedDps] = new(-4.0f, 10.0f),
        [MeleeDpsB] = new(-9.6f, 6.5f),
        [ShieldHealer] = new(-11.7f, -0.6f),
    };

    private TopP1PantokratorState state = null!;
    private Dictionary<PartyRole, bool> inLeftParty = null!;
    private float leftSide;

    public void Run(TopP1PantokratorState s, SimWorld world)
    {
        state = s;
        var ai = new AiManager(world);
        inLeftParty = TopLightParties.SplitByInLine(state.WithNumber);
        leftSide = SideNearer(LeftStartBearing);

        ai.Move(0.5f, () => Everyone(role => StartSpot(TopLightParties.IsLeft(role))), jitter: 0.5f);
        ai.Move(RegroupAfterFlex, () => Everyone(role => StartSpot(inLeftParty[role])), jitter: 0.5f);
        for (var time = ReadTheSpin; time < TopP1PantokratorScenario.LastFlameThrowerResolves; time += Step)
        {
            var aim = time + Step;
            ai.Move(time, () => Everyone(role => SpinSpot(role, aim)), jitter: 0f);
        }
        ai.Move(SpreadForWaveCannons, () => Everyone(role => StaticSpreads[role]), jitter: 0f);
    }

    private static IAiMove Everyone(Func<PartyRole, Vector2> spot)
        => AiMove.Create(PerRole.All.OrderBy(role => (int)role).Select(role => (Vector2?)spot(role)).ToArray()).NaturalOrder();

    private static Vector2 StartSpot(bool left) => TopCompass.Point(StartRadius, left ? LeftStartBearing : RightStartBearing);

    private float SideNearer(float bearing)
    {
        var ahead = GroupBearing(0f, FirstFlameThrowerResolves);
        return MathF.Abs(TopCompass.Turn(ahead, bearing)) <= 90f ? 0f : 180f;
    }

    private Vector2 SpinSpot(PartyRole role, float time)
    {
        var side = inLeftParty[role] ? leftSide : leftSide + 180f;
        var set = TopP1PantokratorScenario.SetTimes[TopP1PantokratorState.MissileSet(state.NumberOf(role)) - 1];
        if (!MissileRunAlongTheWall.IsOut(time - set)) return AroundOmega(GroupRadius, GroupBearing(side, time));
        var stop = MissileRunAlongTheWall.StopAt(time - set);
        return AroundOmega(stop.Radius, GroupBearing(side, set) + (int)state.Spin * stop.Lead);
    }

    private float GroupBearing(float side, float time)
        => side + SweepAt(MathF.Max(time, FirstFlameThrowerResolves)) + (int)state.Spin * AheadOfFlameThrower;

    private float SweepAt(float time)
        => state.FirstFlameThrower + (int)state.Spin * SweepPerSecond * (time - FirstFlameThrowerResolves);

    private static Vector2 AroundOmega(float radius, float bearing)
        => new Vector2(TopP1PantokratorScenario.OmegaSpot.X, TopP1PantokratorScenario.OmegaSpot.Z) + TopCompass.Point(radius, bearing);
}
