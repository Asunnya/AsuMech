using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Uwu.P1Garuda;

public sealed class UwuP1GarudaAi(bool lpdu = false, bool kr = false) : IScenarioAi<UwuP1GarudaState>
{
    public static UwuP1GarudaAi Lpdu => new(lpdu: true);
    public static UwuP1GarudaAi Kr => new(kr: true);

    public string Name => kr ? "KR" : lpdu ? "EU · LPDU" : "Zeal / The Balance";
    public string Group => kr ? "KR" : lpdu ? "EU" : "NA";

    private const float RingRadius = 9.8f;
    private const float InterceptAheadOfStack = 2.2f;
    private const float MesohighInterceptFromSister = 5.5f;
    private const float FeatherClearance = 3.8f;
    private const float TornadoClearance = 8.8f;
    private const float GigastormClearance = 7.5f;
    private const float ArenaReach = 17.5f;
    private const float SearchStep = 0.5f;

    private static readonly Vector2 SistersStack = new(6.8f, 6.9f);
    private static readonly Vector2 SouthStack = new(0.5f, 4.7f);
    private static readonly Vector2 BubbleCleanseSpot = new(-2.2f, 5.1f);
    private static readonly Vector2 WestTetherHold = new(-8.2f, 1.2f);
    private static readonly Vector2 EastTetherHold = new(7.6f, 0.2f);
    private static readonly Vector3 GarudaHeldSouth = new(0f, 0f, 11f);
    private static readonly Vector3 PlumesGatherBehindHer = new(-3.5f, 0f, 11.2f);

    private static readonly Vector2 PartyByTheCentre = new(-1f, 0f);
    private static readonly Vector2 WestOfTheEastBubble = new(0.9f, 6.5f);
    private static readonly Vector2 EastBubbleCleanseSpot = new(3.3f, 5.1f);

    private UwuP1GarudaState state = null!;
    private SimWorld world = null!;

    public void Run(UwuP1GarudaState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        if (kr)
        {
            SongWestThenSpinyPlumeEast(ai);
            BubbleEastOffTankAfterTheParty(ai);
            GarudaSouthEastForTheSistersSongs(ai);
            MesohighAndTheLastFeathers(ai);
            return;
        }
        if (lpdu) SongSouthThroughThePartyThenGarudaSouthFacingEast(ai);
        else SongEastThenGarudaWest(ai);
        ai.Move(34.3f, () => DodgeFeathers(34.3f, -1f, Keepout.Around(state.GigastormSpot, GigastormClearance)), jitter: 0f);
        ai.Move(38.4f, LeaveGigastormAndTankCentre);
        ai.Move(43.6f, () => AiMove.Create(BubbleGroupSpots()).NaturalOrder());
        ai.Move(46.8f, OffTankAndMeleeStepOutForFirstFriction);
        ai.Move(52.8f, () => StackAt(SouthStack, SouthStack));
        ai.Move(57.3f, () => SingleIntoBubble(PartyRole.MeleeDpsB));
        ai.Move(60.3f, () => SingleIntoBubble(PartyRole.MeleeDpsA));
        ai.Move(63.3f, () => StackAt(SouthStack, new Vector2(0f, -3.2f)));
        ai.Move(69.2f, () => DodgeFeathers(69.2f, 1f), jitter: 0f);
        ai.Move(72.3f, () => StackAt(new Vector2(0f, 2.8f), new Vector2(0f, -3.2f)));
        ai.Move(90.1f, () => DodgeFeathers(90.1f, 1f), jitter: 0f);
        ai.Move(94.3f, TanksInterceptSistersSongsPartyStackSouthEast);
        ai.Move(101.35f, () => DodgeFeathers(101.35f, -ArenaReach, Keepout.Around(state.SuparnaSongIntercept, TornadoClearance), Keepout.Around(state.ChiradaSongIntercept, TornadoClearance)), jitter: 0f);
        MesohighAndTheLastFeathers(ai);
    }

    private void MesohighAndTheLastFeathers(AiManager ai)
    {
        ai.Move(106.0f, () => StackAt(new Vector2(0f, 4.2f), new Vector2(0f, -3.2f)));
        ai.Move(112.4f, () => StackAt(new Vector2(0f, 4.2f), new Vector2(0f, -8.8f)));
        for (var t = 119.7f; t < 123.9f; t += 0.3f)
            ai.Move(t, TakeMesohighTethersAt(t), jitter: 0f);
        ai.Move(125.0f, () => StackAt(new Vector2(0f, 4.2f), new Vector2(0f, -8.8f)));
        ai.Move(127.1f, () => DodgeFeathers(127.1f, -5f), jitter: 0f);
    }

    private void SongWestThenSpinyPlumeEast(AiManager ai)
    {
        state.GarudaFirstPlumesSpot = new Vector3(0f, 0f, -0.7f);
        state.FirstPlumesGather = new Vector3(0.6f, 0f, 3.6f);
        state.SpinyFirstDrag = state.SpinySecondDrag = state.GigastormSpot = new Vector3(7.5f, 0f, 3f);
        ai.Move(0.5f, () => AiMove.Create(WestSongOpenerSpots()).NaturalOrder());
        ai.Move(5.4f, MistralSongTargetWestBehindTheOffTank);
        ai.Move(11.2f, GarudaStaysOffTankWaitsEastForTheSpinyPlume);
        ai.Move(29.5f, PartySouthWestAwayFromTheSpinyPlume);
        ai.Move(34.3f, () => DodgeFeathers(34.3f, -1f, Keepout.Around(state.GigastormSpot, GigastormClearance)), jitter: 0f);
    }

    private void BubbleEastOffTankAfterTheParty(AiManager ai)
    {
        ai.Move(38.4f, WaitWestOfTheEastBubble);
        ai.Move(43.6f, PartyIntoTheEastBubble);
        ai.Move(45.0f, () => AiMove.Create(EastBubbleSpots()).NaturalOrder());
        ai.Move(46.8f, OffTankAndMeleeStepWestOutOfTheBubble);
        ai.Move(52.8f, () => StackAt(WestOfTheEastBubble, WestOfTheEastBubble));
        ai.Move(57.3f, () => SingleIntoTheEastBubble(PartyRole.MeleeDpsA));
        ai.Move(60.3f, () => SingleIntoTheEastBubble(PartyRole.MeleeDpsB));
        ai.Move(63.3f, () => StackAt(new Vector2(0f, 4.2f), new Vector2(0f, -3.2f)));
        ai.Move(69.2f, () => DodgeFeathers(69.2f, 1f), jitter: 0f);
        ai.Move(72.3f, () => StackAt(new Vector2(0f, 2.8f), new Vector2(0f, -3.2f)));
    }

    private void GarudaSouthEastForTheSistersSongs(AiManager ai)
    {
        state.GarudaSistersSongsSpot = new Vector3(9f, 0f, 9f);
        ai.Move(79.9f, () => StackAt(new Vector2(6.4f, 6.4f), new Vector2(11.4f, 11.4f)));
        ai.Move(90.1f, () => DodgeFeathers(90.1f, 1f), jitter: 0f);
        ai.Move(94.3f, () => TanksInterceptSistersSongs(PartyByTheCentre));
        ai.Move(101.35f, () => DodgeFeathers(101.35f, -ArenaReach, Keepout.Around(state.SuparnaSongIntercept, TornadoClearance), Keepout.Around(state.ChiradaSongIntercept, TornadoClearance)), jitter: 0f);
    }

    private static Vector2?[] WestSongOpenerSpots() =>
    [
        new(0.6f, -3.8f),
        new(-8f, 0f),
        new(2.6f, 5.2f),
        new(3.4f, 4.6f),
        new(1.4f, 3.2f),
        new(2.6f, 2.8f),
        new(1.8f, 5.0f),
        new(3.2f, 5.6f),
    ];

    private IAiMove MistralSongTargetWestBehindTheOffTank()
    {
        var spots = WestSongOpenerSpots();
        spots[(int)state.MistralSongTarget] = new Vector2(-12f, 0f);
        return AiMove.Create(spots).NaturalOrder();
    }

    private static IAiMove GarudaStaysOffTankWaitsEastForTheSpinyPlume()
    {
        var spots = WestSongOpenerSpots();
        spots[(int)PartyRole.OffTank] = new Vector2(9.4f, 3.4f);
        return AiMove.Create(spots).NaturalOrder();
    }

    private static IAiMove PartySouthWestAwayFromTheSpinyPlume() => AiMove.Create(
        new(0.6f, -3.8f),
        new(9.4f, 3.4f),
        new(-3.8f, 7.6f),
        new(-3.2f, 8.2f),
        new(-1.8f, 5.0f),
        new(-1.4f, 5.6f),
        new(-3.0f, 7.0f),
        new(-3.8f, 8.4f)
    ).NaturalOrder();

    private static IAiMove WaitWestOfTheEastBubble() => AiMove.Create(
        new(0f, -3.2f),
        new(-2.0f, 2.0f),
        new(-1.4f, 5.6f),
        new(-0.8f, 6.2f),
        new(-1.0f, 4.4f),
        new(-0.8f, 5.0f),
        new(-1.6f, 6.4f),
        new(-0.6f, 6.8f)
    ).NaturalOrder();

    private static Vector2?[] EastBubbleSpots() =>
    [
        new(3.3f, 2.6f),
        new(4.7f, 4.6f),
        new(3.9f, 5.0f),
        new(3.6f, 4.2f),
        new(5.8f, 5.0f),
        new(5.0f, 3.8f),
        new(4.6f, 4.9f),
        new(4.7f, 5.5f),
    ];

    private static IAiMove PartyIntoTheEastBubble()
    {
        var spots = EastBubbleSpots();
        spots[(int)PartyRole.OffTank] = new Vector2(-2.0f, 2.0f);
        return AiMove.Create(spots).NaturalOrder();
    }

    private static IAiMove OffTankAndMeleeStepWestOutOfTheBubble()
    {
        var spots = EastBubbleSpots();
        spots[(int)PartyRole.OffTank] = new Vector2(1.0f, 6.1f);
        spots[(int)PartyRole.MeleeDpsA] = new Vector2(0.6f, 5.7f);
        spots[(int)PartyRole.MeleeDpsB] = new Vector2(1.0f, 6.4f);
        return AiMove.Create(spots).NaturalOrder();
    }

    private static IAiMove SingleIntoTheEastBubble(PartyRole cleanser)
    {
        var spots = StackSpots(WestOfTheEastBubble, WestOfTheEastBubble);
        spots[(int)cleanser] = EastBubbleCleanseSpot;
        return AiMove.Create(spots).NaturalOrder();
    }

    private void SongEastThenGarudaWest(AiManager ai)
    {
        ai.Move(0.5f, () => AiMove.Create(OpenerSpots()).NaturalOrder());
        ai.Move(5.4f, MistralSongTargetJoinsHealersEast);
        ai.Move(11.2f, DragGarudaWestPartyBehind);
    }

    private void SongSouthThroughThePartyThenGarudaSouthFacingEast(AiManager ai)
    {
        state.GarudaFirstPlumesSpot = GarudaHeldSouth;
        state.FirstPlumesGather = PlumesGatherBehindHer;
        ai.Move(0.5f, () => AiMove.Create(SouthOpenerSpots()).NaturalOrder());
        ai.Move(5.4f, MistralSongTargetSouthBehindTheParty);
        ai.Move(11.2f, DragGarudaSouthFacingEastPartyBehind);
    }

    private static Vector2?[] SouthOpenerSpots() =>
    [
        new(-1f, -3.4f),
        new(0f, 2.2f),
        new(-0.8f, 6.8f),
        new(0.8f, 6.8f),
        new(-1.2f, 4.6f),
        new(1.2f, 4.6f),
        new(-1.8f, 5.8f),
        new(1.8f, 5.8f),
    ];

    private IAiMove MistralSongTargetSouthBehindTheParty()
    {
        var spots = SouthOpenerSpots();
        spots[(int)state.MistralSongTarget] = new Vector2(0f, 8f);
        return AiMove.Create(spots).NaturalOrder();
    }

    private static IAiMove DragGarudaSouthFacingEastPartyBehind() => AiMove.Create(
        new(3.4f, 11f),
        new(-6.4f, 9.2f),
        new(-4.4f, 12.2f),
        new(-4.6f, 11.4f),
        new(-2.8f, 11.8f),
        new(-3.0f, 12.6f),
        new(-3.8f, 12.8f),
        new(-3.6f, 12.0f)
    ).NaturalOrder();

    private static Vector2?[] OpenerSpots() =>
    [
        new(-1f, -3.4f),
        new(3.2f, 0.3f),
        new(6.5f, -0.8f),
        new(6.5f, 0.8f),
        new(-1.5f, 3.5f),
        new(1.5f, 3.5f),
        new(-2.5f, 4.5f),
        new(2.5f, 4.5f),
    ];

    private IAiMove MistralSongTargetJoinsHealersEast()
    {
        var spots = OpenerSpots();
        spots[(int)state.MistralSongTarget] = new Vector2(6.5f, 0f);
        return AiMove.Create(spots).NaturalOrder();
    }

    private static IAiMove DragGarudaWestPartyBehind() => AiMove.Create(
        new(-6.3f, -3.3f),
        new(-8.2f, 1.5f),
        new(-6.6f, 3.8f),
        new(-7.4f, 3.3f),
        new(-8.0f, 2.4f),
        new(-8.0f, 3.2f),
        new(-7.1f, 3.0f),
        new(-6.6f, 3.2f)
    ).NaturalOrder();

    private static IAiMove LeaveGigastormAndTankCentre() => AiMove.Create(
        new(0f, -3.2f),
        new(-1.5f, -1.5f),
        new(1.0f, 4.5f),
        new(1.6f, 4.0f),
        new(0.6f, 3.6f),
        new(1.4f, 5.0f),
        new(2.0f, 4.2f),
        new(0.8f, 5.2f)
    ).NaturalOrder();

    private static Vector2?[] BubbleGroupSpots() =>
    [
        new(-3.8f, 3.2f),
        new(-3.6f, 5.6f),
        new(-2.8f, 5.4f),
        new(-3.0f, 4.6f),
        new(-4.2f, 6.6f),
        new(-4.4f, 5.2f),
        new(-3.3f, 5.8f),
        new(-3.0f, 6.3f),
    ];

    private static IAiMove OffTankAndMeleeStepOutForFirstFriction()
    {
        var spots = BubbleGroupSpots();
        spots[(int)PartyRole.OffTank] = new Vector2(0.2f, 4.4f);
        spots[(int)PartyRole.MeleeDpsA] = new Vector2(0.2f, 3.8f);
        spots[(int)PartyRole.MeleeDpsB] = new Vector2(0.4f, 4.6f);
        return AiMove.Create(spots).NaturalOrder();
    }

    private static IAiMove StackAt(Vector2 party, Vector2 mainTank) => AiMove.Create(StackSpots(party, mainTank)).NaturalOrder();

    private static Vector2?[] StackSpots(Vector2 party, Vector2 mainTank)
    {
        var spots = new Vector2?[8];
        spots[0] = mainTank;
        for (var slot = 1; slot < 8; slot++) spots[slot] = party;
        return spots;
    }

    private static IAiMove SingleIntoBubble(PartyRole cleanser)
    {
        var spots = StackSpots(SouthStack, SouthStack);
        spots[(int)cleanser] = BubbleCleanseSpot;
        return AiMove.Create(spots).NaturalOrder();
    }

    private IAiMove TanksInterceptSistersSongsPartyStackSouthEast() => TanksInterceptSistersSongs(SistersStack);

    private IAiMove TanksInterceptSistersSongs(Vector2 partyStack)
    {
        var mainTankTakesSuparna = MainTankPriority(state.SuparnaSongSpot) < MainTankPriority(state.ChiradaSongSpot);
        state.SuparnaSongIntercept = ToWorld(InterceptSpot(state.SuparnaSongSpot, partyStack));
        state.ChiradaSongIntercept = ToWorld(InterceptSpot(state.ChiradaSongSpot, partyStack));
        var spots = new Vector2?[8];
        spots[0] = Flat(mainTankTakesSuparna ? state.SuparnaSongIntercept : state.ChiradaSongIntercept);
        spots[1] = Flat(mainTankTakesSuparna ? state.ChiradaSongIntercept : state.SuparnaSongIntercept);
        for (var slot = 2; slot < 8; slot++) spots[slot] = partyStack;
        return AiMove.Create(spots).NaturalOrder();
    }

    private int MainTankPriority(Vector3 sister)
    {
        int[] clockwiseFromNorth = [0, 1, 2, 3];
        int[] northWestEastSouth = [0, 2, 3, 1];
        int[] eastSouthNorthWest = [2, 0, 1, 3];
        return (kr ? eastSouthNorthWest : lpdu ? northWestEastSouth : clockwiseFromNorth)[UwuP1GarudaState.CardinalOf(sister)];
    }

    private static Vector2 InterceptSpot(Vector3 sister, Vector2 stack)
    {
        var start = Flat(sister);
        var ring = PointOnRingTowards(start, stack);
        if (Vector2.Distance(ring, stack) >= InterceptAheadOfStack && Vector2.Distance(start, ring) < Vector2.Distance(start, stack))
            return ring;
        return stack + Vector2.Normalize(start - stack) * InterceptAheadOfStack;
    }

    private static Vector2 PointOnRingTowards(Vector2 start, Vector2 towards)
    {
        var direction = Vector2.Normalize(towards - start);
        var b = Vector2.Dot(start, direction);
        var c = start.LengthSquared() - RingRadius * RingRadius;
        var along = -b - MathF.Sqrt(MathF.Max(0f, b * b - c));
        return start + direction * along;
    }

    private Func<IAiMove> TakeMesohighTethersAt(float now) => () => state.LivePlan.Decide(now, TakeMesohighTethers);

    private IAiMove TakeMesohighTethers()
    {
        var spots = StackSpots(new Vector2(0f, 4.2f), new Vector2(0f, -8.8f));
        var (west, east) = lpdu || kr ? (PartyRole.CasterDps, PartyRole.OffTank) : (PartyRole.OffTank, PartyRole.CasterDps);
        spots[(int)west] = TetherTakeSpot(state.SuparnaMesohigh, west, WestTetherHold);
        spots[(int)east] = TetherTakeSpot(state.ChiradaMesohigh, east, EastTetherHold);
        return AiMove.Create(spots).NaturalOrder();
    }

    private Vector2 TetherTakeSpot(SimTether? tether, PartyRole taker, Vector2 holdSpot)
    {
        if (tether?.A is not { } sister || tether.B is not { } holder || holder == world.Party.Get(taker)) return holdSpot;
        var anchor = Flat(sister.Position);
        var toHolder = Flat(holder.Position) - anchor;
        return toHolder.Length() < 0.1f ? holdSpot : anchor + Vector2.Normalize(toHolder) * MesohighInterceptFromSister;
    }

    private readonly record struct Keepout(Vector2 Centre, float Radius)
    {
        public static Keepout Around(Vector3 centre, float radius) => new(Flat(centre), radius);
    }

    private IAiMove DodgeFeathers(float now, float nonMainTankMinZ, params Keepout[] hazards) =>
        state.LivePlan.Decide(now, () => EveryoneOffTheFeathers(nonMainTankMinZ, hazards));

    private IAiMove EveryoneOffTheFeathers(float nonMainTankMinZ, Keepout[] hazards)
    {
        var puddles = new List<Vector2>();
        for (var slot = 0; slot < 8; slot++)
            if (world.Party.Get(slot) is { } member && member.IsAlive()) puddles.Add(Flat(member.Position));

        var spots = new Vector2?[8];
        for (var slot = 0; slot < 8; slot++)
        {
            if (world.Party.Get(slot) is not { } member || !member.IsAlive()) continue;
            var minZ = slot == (int)PartyRole.MainTank ? -ArenaReach : nonMainTankMinZ;
            spots[slot] = NearestSafeSpot(Flat(member.Position), puddles, hazards, minZ);
        }
        return AiMove.Create(spots).NaturalOrder();
    }

    private static Vector2 NearestSafeSpot(Vector2 from, IReadOnlyList<Vector2> puddles, IReadOnlyList<Keepout> hazards, float minZ)
    {
        var best = from;
        var bestDistance = float.MaxValue;
        for (var x = -ArenaReach; x <= ArenaReach; x += SearchStep)
            for (var z = -ArenaReach; z <= ArenaReach; z += SearchStep)
            {
                var spot = new Vector2(x, z);
                if (spot.Length() > ArenaReach || z < minZ) continue;
                if (puddles.Any(p => Vector2.Distance(p, spot) < FeatherClearance)) continue;
                if (hazards.Any(h => Vector2.Distance(h.Centre, spot) < h.Radius)) continue;
                var distance = Vector2.Distance(from, spot);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = spot;
            }
        return best;
    }

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);

    private static Vector3 ToWorld(Vector2 p) => new(p.X, 0f, p.Y);
}
