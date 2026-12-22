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

    private static readonly TopP1PantokratorMissileRun MissileRunThroughTheMiddle = new(Rejoins: 2.45f,
        (-3.35f, 92f, 11.4f),
        (0.27f, 70f, 17.2f));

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
        var set = TopP1PantokratorScenario.SetTimes[TopP1PantokratorState.MissileSet(state.NumberOf(role)) - 1];
        if (!MissileRunThroughTheMiddle.IsOut(time - set)) return AroundOmega(GroupRadius, GroupBearing(side, time));
        var stop = MissileRunThroughTheMiddle.StopAt(time - set);
        return AroundOmega(stop.Radius, GroupBearing(side, set) + (int)state.Spin * stop.Lead);
    }

    private float GroupBearing(float side, float time)
        => side + state.FirstFlameThrower + (int)state.Spin * MathF.Max(BesideTheFirstFlameThrower, SweepSince(time) + AheadOfFlameThrower);

    private static float SweepSince(float time) => SweepPerSecond * MathF.Max(0f, time - FirstFlameThrowerResolves);

    private static Vector2 AroundOmega(float radius, float bearing)
        => new Vector2(TopP1PantokratorScenario.OmegaSpot.X, TopP1PantokratorScenario.OmegaSpot.Z) + TopCompass.Point(radius, bearing);
}
