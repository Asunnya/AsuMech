using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorLpduAi(TopP1PantokratorLpduAi.Layout layout) : IScenarioAi<TopP1PantokratorState>
{
    public sealed record Layout(
        string Name, Func<PartyRole, bool> StartsNorth,
        Func<Func<int, IEnumerable<PartyRole>>, Dictionary<PartyRole, bool>> NorthGroup,
        bool NorthGroupTakesEastOnATie, float FirstMissilesStepAhead,
        Dictionary<PartyRole, Vector2> WaveCannonSpreads);

    public string Name => layout.Name;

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

    private TopP1PantokratorState state = null!;
    private Dictionary<PartyRole, bool> inNorthGroup = null!;
    private float northGroupSide;

    public void Run(TopP1PantokratorState s, SimWorld world)
    {
        state = s;
        var ai = new AiManager(world);
        inNorthGroup = layout.NorthGroup(state.WithNumber);
        northGroupSide = NorthGroupTakesThePerpendicularOnTheNorthHalf();

        ai.Move(0.5f, () => Everyone(role => StartSpot(layout.StartsNorth(role))), jitter: 0.5f);
        ai.Move(RegroupAfterFlex, () => Everyone(role => StartSpot(inNorthGroup[role])), jitter: 0.5f);
        for (var time = ReadTheSpin; time < TopP1PantokratorScenario.LastFlameThrowerResolves; time += Step)
        {
            var aim = time + Step;
            ai.Move(time, () => Everyone(role => SpinSpot(role, aim)), jitter: 0f);
        }
        ai.Move(SpreadForWaveCannons, () => Everyone(role => layout.WaveCannonSpreads[role]), jitter: 0f);
    }

    private static IAiMove Everyone(Func<PartyRole, Vector2> spot)
        => AiMove.Create(PerRole.All.OrderBy(role => (int)role).Select(role => (Vector2?)spot(role)).ToArray()).NaturalOrder();

    private static Vector2 StartSpot(bool north) => AroundOmega(StartRadius, north ? North : South);

    private float NorthGroupTakesThePerpendicularOnTheNorthHalf()
    {
        var beside = GroupBearing(0f, FirstFlameThrowerResolves);
        var turn = TopCompass.Turn(North, beside);
        var onTheNorthHalf = layout.NorthGroupTakesEastOnATie ? turn is > -90f and <= 90f : turn is >= -90f and < 90f;
        return onTheNorthHalf ? 0f : 180f;
    }

    private Vector2 SpinSpot(PartyRole role, float time)
    {
        var side = inNorthGroup[role] ? northGroupSide : northGroupSide + 180f;
        var set = TopP1PantokratorScenario.SetTimes[TopP1PantokratorState.MissileSet(state.NumberOf(role)) - 1];
        if (WalksAheadOfTheGroup(role, time - set)) return AroundOmega(GroupRadius, AheadOfTheGroup(side, time));
        if (!MissileRunThroughTheMiddle.IsOut(time - set)) return AroundOmega(GroupRadius, GroupBearing(side, time));
        var stop = MissileRunThroughTheMiddle.StopAt(time - set);
        return AroundOmega(stop.Radius, GroupBearing(side, set) + (int)state.Spin * stop.Lead);
    }

    private float GroupBearing(float side, float time)
        => side + state.FirstFlameThrower + (int)state.Spin * MathF.Max(BesideTheFirstFlameThrower, SweepSince(time) + AheadOfFlameThrower);

    private const float FirstMissilesRunOut = -1.9f;

    private bool WalksAheadOfTheGroup(PartyRole role, float sinceSet)
        => layout.FirstMissilesStepAhead > 0f && state.NumberOf(role) == 1 && sinceSet < FirstMissilesRunOut;

    private float AheadOfTheGroup(float side, float time)
        => side + state.FirstFlameThrower + (int)state.Spin * (BesideTheFirstFlameThrower + layout.FirstMissilesStepAhead + SweepSince(time));

    private static float SweepSince(float time) => SweepPerSecond * MathF.Max(0f, time - FirstFlameThrowerResolves);

    private static Vector2 AroundOmega(float radius, float bearing)
        => new Vector2(TopP1PantokratorScenario.OmegaSpot.X, TopP1PantokratorScenario.OmegaSpot.Z) + TopCompass.Point(radius, bearing);

    public static readonly Layout Lpdu = new("LPDU", TopLightParties.IsLpduNorth, TopLightParties.SplitByLpduInLine,
        NorthGroupTakesEastOnATie: true, FirstMissilesStepAhead: 0f,
        new()
        {
            [MainTank] = TopCompass.Point(15f, 0f),
            [OffTank] = TopCompass.Point(14.5f, 2f),
            [RegenHealer] = TopCompass.Point(9.5f, 270f),
            [MeleeDpsA] = TopCompass.Point(9.5f, 230f),
            [PhysRangedDps] = TopCompass.Point(9.3f, 197f),
            [CasterDps] = TopCompass.Point(9f, 165f),
            [MeleeDpsB] = TopCompass.Point(9.7f, 130f),
            [ShieldHealer] = TopCompass.Point(10f, 90f),
        });

    public static readonly Layout Kr = new(TopKr.Name, TopKr.IsEarlyHalf, EarlierOfEachNumberNorth,
        NorthGroupTakesEastOnATie: false, FirstMissilesStepAhead: 48f,
        new()
        {
            [MainTank] = new(-1f, -14.5f),
            [OffTank] = new(1f, -14.5f),
            [PhysRangedDps] = new(-10.4f, -2.4f),
            [CasterDps] = new(10.2f, -2.3f),
            [MeleeDpsA] = new(-10f, 5.5f),
            [MeleeDpsB] = new(10.2f, 4.3f),
            [RegenHealer] = new(-4.2f, 9.6f),
            [ShieldHealer] = new(3.8f, 9.6f),
        });

    private static Dictionary<PartyRole, bool> EarlierOfEachNumberNorth(Func<int, IEnumerable<PartyRole>> withNumber)
        => TopKr.SplitByInLine(withNumber).ToDictionary(split => split.Key, split => !split.Value);
}
