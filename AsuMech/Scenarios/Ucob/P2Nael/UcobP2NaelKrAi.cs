using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.Legacy;
using static AsuMech.Core.Game.Party.PartyRole;
using Scenario = AsuMech.Scenarios.Ucob.P2Nael.UcobP2NaelScenario;

namespace AsuMech.Scenarios.Ucob.P2Nael;

public sealed class UcobP2NaelKrAi : UcobP2NaelAi, IUcobStrat
{
    public override string Name => "KR";
    public UcobMarkers Markers => UcobMarkers.Korean;

    private const float InvulnBeforeTheDive = 0.8f;
    private const float InvulnThroughTheClaws = 7.5f;
    private const float OneSlice = 22.5f;
    private const float EarBehindHerDegrees = 134f;
    private const float EarBehindHerRadius = 5.4f;
    private static readonly Vector2 South = new(0f, 1f);

    private static readonly Dictionary<PartyRole, (float Degrees, float Radius)> FirstBurstSpread = new()
    {
        [MainTank] = (337.5f, 9.8f), [OffTank] = (22.5f, 10f),
        [RegenHealer] = (202.5f, 19f), [ShieldHealer] = (157.5f, 19f),
        [MeleeDpsA] = (247.5f, 9.5f), [MeleeDpsB] = (112.5f, 9.5f),
        [PhysRangedDps] = (247.5f, 19f), [CasterDps] = (112.5f, 19f),
    };

    private static readonly PartyRole[] LeftEarFirst =
        [RegenHealer, ShieldHealer, MainTank, OffTank, CasterDps, PhysRangedDps, MeleeDpsB, MeleeDpsA];

    private static readonly Dictionary<PartyRole, Vector2> RavenSpreadWithHerHeadSouth = new()
    {
        [MainTank] = new(0f, 4f), [OffTank] = new(0f, -4f),
        [MeleeDpsA] = new(4f, 0f), [MeleeDpsB] = new(-4f, 0f),
        [RegenHealer] = new(6.8f, 8f), [ShieldHealer] = new(-6.9f, 8f),
        [PhysRangedDps] = new(6.3f, -8.8f), [CasterDps] = new(-6.3f, -8.8f),
    };

    private static readonly float[] RightBeside = [20f, 25f, 15f, 30f, 35f];

    protected override bool BaitsOnTheMarkers => false;
    protected override Vector2 NaelHome => Vector2.Zero;
    protected override Vector2 StackForHeavensfall => Markers.Of(WaymarkSlot.Four);
    protected override Vector2 TowardTheStackAfterTheOpeningDive(Vector2 naelAt) => South;

    public override void Run(UcobP2NaelState stateParam, SimWorld worldParam)
    {
        stateParam.OpeningTank = OffTank;
        base.Run(stateParam, worldParam);
        if (state.Push == NaelPush.DivebombsOnly) return;
        world.Events.Add(Scenario.DalamudDive - InvulnBeforeTheDive, InvulnTheOpeningTank);
        ai.UseAction(Scenario.BahamutsFavor, MainTank, Enmity.ProvokeActionId, () => UcobSim.FindEnemy(world, UcobConstants.BNpcBaseId.NaelDeusDarnus));
    }

    private void InvulnTheOpeningTank()
    {
        if (world.Party.Get(OffTank) is { } tank && tank.IsAlive() && world.Party.IsBotDriven(tank))
            DamageSolver.GiveBotInvuln(tank, InvulnThroughTheClaws);
    }

    protected override Vector2 OpenerSpot(PartyRole role, bool secondSet)
    {
        var (degrees, radius) = FirstBurstSpread[role];
        return Compass(degrees + (secondSet ? OneSlice : 0f)) * radius;
    }

    protected override Vector2 FirstThunderEar(Vector2 naelAt, Vector2 inward, IReadOnlyList<PartyRole> holders, int holder)
    {
        var goesLeft = holders[holder] == LeftEarFirst.First(holders.Contains);
        return naelAt + Rotate(inward, goesLeft ? EarBehindHerDegrees : -EarBehindHerDegrees) * EarBehindHerRadius;
    }

    protected override Vector2 RavenSpreadSpot(PartyRole role, Vector2 naelAt, Vector2 inward)
    {
        var head = TowardTheStack;
        var spot = RavenSpreadWithHerHeadSouth[role];
        return naelAt + head * spot.Y + new Vector2(head.Y, -head.X) * spot.X;
    }

    protected override bool TheLastBaitWaitsForTheFirstDive => TheFirstDiveCrosses(baitSpots[2]);

    protected override void ReadTheDragons(Vector2 midwayFirst, Vector2[] besideTheSecond, Vector2[] midwayLast)
    {
        var (first, second, last) = (state.DiveDragons[0], state.DiveDragons[1][0], state.DiveDragons[2]);
        var threeTogether = AreAdjacent(first) && second == first[1] + 1;
        var firsts = AreAdjacent(first)
            ? BesideCounterClockwise(first[0]).Concat(threeTogether ? [] : BesideClockwise(first[1]))
            : [midwayFirst];
        var seconds = threeTogether
            ? BesideClockwise(second).Concat(BesideCounterClockwise(second)).ToArray()
            : EitherSide(second, second);
        var lasts = AreAdjacent(last) ? EitherSide(last[0], last[1]) : [midwayLast[0], .. EitherSide(last[0], last[1])];

        var best = (Score: float.MinValue, First: midwayFirst);
        foreach (var candidate in firsts)
        {
            var score = SettleOn(candidate, seconds, lasts);
            if (!MiddleAndSpreadStaySafe()) score = MathF.Min(score, 0f);
            if (score >= PathClearance) return;
            if (score > best.Score) best = (score, candidate);
        }
        SettleOn(best.First, seconds, lasts);
    }

    private static bool AreAdjacent(IReadOnlyList<int> pair) => pair[1] == pair[0] + 1;

    private static Vector2[] EitherSide(int counterClockwiseMost, int clockwiseMost)
        => [.. BesideClockwise(clockwiseMost).Zip(BesideCounterClockwise(counterClockwiseMost)).SelectMany(pair => new[] { pair.First, pair.Second })];

    private static IEnumerable<Vector2> BesideClockwise(int dragon) => RightBeside.Select(offset => Compass(dragon * 45f + offset) * BaitRadius);

    private static IEnumerable<Vector2> BesideCounterClockwise(int dragon) => RightBeside.Select(offset => Compass(dragon * 45f - offset) * BaitRadius);
}
