using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorLpduAi : IScenarioAi<TopP1PantokratorState>
{
    public string Name => "LPDU";

    private const float StartRadius = 8f;
    private const float GroupRadius = 10f;
    private const float North = 0f;
    private const float South = 180f;
    private const float BesideTheFirstFlameThrower = 90f;
    private const float AheadOfFlameThrower = 45f;
    private const float SweepPerSecond = TopP1PantokratorState.FlameThrowerStep / 2f;
    private const float Step = 0.5f;
    private const float RegroupAfterFlex = 10.7f;
    private const float ReadTheSpin = 12.8f;
    private const float SpreadForWaveCannons = 42.4f;
    private const float FirstFlameThrowerResolves = TopP1PantokratorScenario.FirstFlameThrowerAt + TopP1PantokratorScenario.FlameThrowerResolvesAfter;

    private static readonly (float SinceSet, float AheadOfGroup, float Radius)[] MissileRunThroughTheMiddle =
    [
        (-2.8f, 0f, GroupRadius),
        (-2f, 45f, 5.5f),
        (-1f, 80f, 8.5f),
        (0f, 83f, 12f),
        (0.5f, 80f, 13.5f),
        (1.5f, 55f, 15.5f),
        (2.5f, 30f, 15f),
        (3.2f, 0f, GroupRadius),
    ];

    private static readonly Dictionary<PartyRole, Vector2> WaveCannonSpreads = new()
    {
        [MainTank] = TopCompass.Point(15f, 0f),
        [OffTank] = TopCompass.Point(14.5f, 2f),
        [RegenHealer] = TopCompass.Point(9.5f, 270f),
        [MeleeDpsA] = TopCompass.Point(9.5f, 230f),
        [PhysRangedDps] = TopCompass.Point(9.3f, 197f),
        [CasterDps] = TopCompass.Point(9f, 165f),
        [MeleeDpsB] = TopCompass.Point(9.7f, 130f),
        [ShieldHealer] = TopCompass.Point(10f, 90f),
    };

    private TopP1PantokratorState state = null!;
    private Dictionary<PartyRole, bool> inNorthGroup = null!;
    private float northGroupSide;

    public void Run(TopP1PantokratorState s, SimWorld world)
    {
        state = s;
        var ai = new AiManager(world);
        inNorthGroup = TopLightParties.SplitByLpduInLine(state.WithNumber);
        northGroupSide = NorthGroupTakesThePerpendicularOnTheNorthHalf();

        ai.Move(0.5f, () => Everyone(role => StartSpot(TopLightParties.IsLpduNorth(role))), jitter: 0.5f);
        ai.Move(RegroupAfterFlex, () => Everyone(role => StartSpot(inNorthGroup[role])), jitter: 0.5f);
        for (var time = ReadTheSpin; time < TopP1PantokratorScenario.LastFlameThrowerResolves; time += Step)
        {
            var aim = time + Step;
            ai.Move(time, () => Everyone(role => SpinSpot(role, aim)), jitter: 0f);
        }
        ai.Move(SpreadForWaveCannons, () => Everyone(role => WaveCannonSpreads[role]), jitter: 0f);
    }

    private static IAiMove Everyone(Func<PartyRole, Vector2> spot)
        => AiMove.Create(PerRole.All.OrderBy(role => (int)role).Select(role => (Vector2?)spot(role)).ToArray()).NaturalOrder();

    private static Vector2 StartSpot(bool north) => AroundOmega(StartRadius, north ? North : South);

    private float NorthGroupTakesThePerpendicularOnTheNorthHalf()
    {
        var beside = GroupBearing(0f, FirstFlameThrowerResolves);
        return TopCompass.Turn(North, beside) is > -90f and <= 90f ? 0f : 180f;
    }

    private Vector2 SpinSpot(PartyRole role, float time)
    {
        var side = inNorthGroup[role] ? northGroupSide : northGroupSide + 180f;
        var group = GroupBearing(side, time);
        for (var set = 1; set <= 4; set++)
        {
            var sinceSet = time - TopP1PantokratorScenario.SetTimes[set - 1];
            if (state.NumberOf(role) != TopP1PantokratorState.MissileNumber(set)) continue;
            if (sinceSet < MissileRunThroughTheMiddle[0].SinceSet || sinceSet >= MissileRunThroughTheMiddle[^1].SinceSet) continue;
            var (ahead, radius) = MissileRunAt(sinceSet);
            return AroundOmega(radius, group + (int)state.Spin * ahead);
        }
        return AroundOmega(GroupRadius, group);
    }

    private static (float Ahead, float Radius) MissileRunAt(float sinceSet)
    {
        var run = MissileRunThroughTheMiddle;
        for (var i = 1; i < run.Length; i++)
        {
            if (sinceSet > run[i].SinceSet) continue;
            var t = (sinceSet - run[i - 1].SinceSet) / (run[i].SinceSet - run[i - 1].SinceSet);
            return (float.Lerp(run[i - 1].AheadOfGroup, run[i].AheadOfGroup, t), float.Lerp(run[i - 1].Radius, run[i].Radius, t));
        }
        return (run[^1].AheadOfGroup, run[^1].Radius);
    }

    private float GroupBearing(float side, float time)
        => side + state.FirstFlameThrower + (int)state.Spin * MathF.Max(BesideTheFirstFlameThrower, SweepSince(time) + AheadOfFlameThrower);

    private static float SweepSince(float time) => SweepPerSecond * MathF.Max(0f, time - FirstFlameThrowerResolves);

    private static Vector2 AroundOmega(float radius, float bearing)
        => new Vector2(TopP1PantokratorScenario.OmegaSpot.X, TopP1PantokratorScenario.OmegaSpot.Z) + TopCompass.Point(radius, bearing);
}
