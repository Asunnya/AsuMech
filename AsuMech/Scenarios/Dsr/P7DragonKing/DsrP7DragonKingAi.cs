using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Legacy;
using static AsuMech.Core.Game.Party.PartyRole;
using State = AsuMech.Scenarios.Dsr.P7DragonKing.DsrP7DragonKingState;
using Scenario = AsuMech.Scenarios.Dsr.P7DragonKing.DsrP7DragonKingScenario;

namespace AsuMech.Scenarios.Dsr.P7DragonKing;

public sealed class DsrP7DragonKingAi(DsrStrat strat = DsrStrat.Naur) : IScenarioAi<DsrP7DragonKingState>, IDsrStrat
{
    public string Name => strat switch
    {
        DsrStrat.Oce => "OCE (3/3/2 every Akh Morn)",
        DsrStrat.Lpdu => "LPDU (3/3/2 every Akh Morn)",
        DsrStrat.Kr => "KR · 09STOP",
        _ => "Static south exaflare, 3/3/2 then 6/1/1",
    };

    public DsrWaymarks Waymarks => DsrWaymarks.For(strat);

    private bool Kr => strat == DsrStrat.Kr;
    private bool AlwaysThreeThreeTwo => strat != DsrStrat.Naur;

    private static readonly PartyRole[][] TrinityPairs = [[MeleeDpsA, MeleeDpsB], [PhysRangedDps, CasterDps], [RegenHealer, ShieldHealer]];
    private static readonly PartyRole[] GroupOne = [RegenHealer, MeleeDpsA, PhysRangedDps];
    private static readonly PartyRole[] GroupTwo = [ShieldHealer, MeleeDpsB, CasterDps];
    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly PartyRole[] Everyone = Enum.GetValues<PartyRole>();
    public static readonly Vector2 BehindOutsideTheDragonKing = new(0f, 10.5f);
    public static readonly Vector2 MiddleOfTheDragonKing = Vector2.Zero;
    public static readonly Vector2 MainTankFrontLeft = new(-7.8f, -7.8f);
    public static readonly Vector2 OffTankFrontRight = new(7.8f, -7.8f);
    public static readonly Vector2 MainTankRearLeft = new(-9.5f, 4.5f);
    public static readonly Vector2 OffTankRearRight = new(9.5f, 4.5f);
    public static readonly Vector2 IceExaflareStartInsideRearLeft = new(-6.08f, 3.47f);
    public static readonly Vector2 FlamesExaflareStartOutsideRearLeft = new(-8.07f, 4.61f);
    public static readonly Vector2 StepBackFromTheRearExaflare = new(0f, 13.5f);
    public static readonly float StepForwardDelay = State.ExaflareDelays[3] + 0.1f;
    private static readonly Vector2 OutOfEveryTower = new(0f, 1f);
    public static readonly Vector2 NorthOfTheDragonKing = new(0f, -6f);
    public static readonly Vector2 SouthOfTheDragonKing = new(0f, 6f);
    private const float AfterTheCastLocks = 0.2f;
    public const float GigaflareReadTime = 2f * Scenario.GigaflareOmenStagger + 0.5f;
    private const float IceAkhMornRadius = 7.2f;
    private const float FlamesAkhMornRadius = 9f;
    private const float IceGigaflareRadius = 6.5f;
    private const float GigaflareRadius = 10f;
    private const float StepAfterHit = 0.25f;
    private const float AfterTrinity = 0.3f;

    private DsrP7DragonKingState state = null!;
    private SimWorld world = null!;

    public void Run(DsrP7DragonKingState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(Scenario.StartAt + 0.5f, () => AiMove.Create(TopEnmityTankFacesHimNorth(Cluster(BehindOutsideTheDragonKing, Everyone), ExaflarePair(0))).NaturalOrder(), jitter: 0f);
        for (var cycle = 0; cycle < State.Cycles; cycle++)
        {
            var c = cycle;
            var exaflarePair = ExaflarePair(c);
            var akhMornPair = exaflarePair + 1;
            var gigaflarePair = exaflarePair + 2;
            var firstHit = Scenario.ExaflareFirstHits[c];

            var waitAtTheRearLeft = c == 0 ? Scenario.ExaflareCasts[0] + 1.3f : Scenario.TrinityHits[2 * (gigaflarePair - 3)] + StepAfterHit;
            if (c > 0 && !Kr)
                ai.Move(waitAtTheRearLeft, () => AiMove.Create(TopEnmityTankFacesHimNorth(new Vector2?[8], exaflarePair - 1)).NaturalOrder(), jitter: 0f, sprint: true);
            MoveLive(ai, c == 0 ? waitAtTheRearLeft : Scenario.ExaflareCasts[c] + AfterTheCastLocks, () => Cluster(ExaflareStart(c), Everyone), sprint: true);
            ai.Move(firstHit + StepAfterHit, () => AiMove.Create(Cluster(state.TurnedSpot(EdgeSpot.Tanks), Everyone)).NaturalOrder(), jitter: 0f, sprint: true);
            ai.Move(firstHit + State.ExaflareDelays[1] + 0.1f, () => AiMove.Create(Cluster(state.Turned(StepBackFromTheRearExaflare), Everyone)).NaturalOrder(), jitter: 0f, sprint: true);
            ai.Move(firstHit + StepForwardDelay, () => AiMove.Create(TrinitySpots(exaflarePair, 0)).NaturalOrder(), jitter: 0f, sprint: true);
            ai.Move(firstHit + State.ExaflareDelays[^1] + 0.2f, () => AiMove.Create(TrinitySpots(exaflarePair, 1)).NaturalOrder(), jitter: 0f);

            if (!Kr) ai.Move(Scenario.TrinityHits[2 * exaflarePair] + StepAfterHit, () => AiMove.Create(TopEnmityTankFacesHimNorth(new Vector2?[8], exaflarePair)).NaturalOrder(), jitter: 0f, sprint: true);
            MoveLive(ai, Scenario.AkhMornCasts[c] + AfterTheCastLocks, () => AkhMornSpots(c), sprint: true);
            world.Events.Add(Scenario.AkhMornFirstHits[c] + 0.3f, () => InvulnTheRearTowerTank(c));
            ai.Move(Scenario.AkhMornLastHit(c) + AfterTrinity, () => AiMove.Create(TrinitySpots(akhMornPair, 0)).NaturalOrder(), jitter: 0f);
            ai.Move(Scenario.TrinityHits[2 * akhMornPair] + AfterTrinity, () => AiMove.Create(TrinitySpots(akhMornPair, 1)).NaturalOrder(), jitter: 0f);

            if (c >= State.GigaflareCycles) continue;
            if (!Kr) ai.Move(Scenario.TrinityHits[2 * akhMornPair] + StepAfterHit, () => AiMove.Create(TopEnmityTankFacesHimSouth(new Vector2?[8], akhMornPair)).NaturalOrder(), jitter: 0f, sprint: true);
            ai.Move(Scenario.GigaflareCasts[c] + GigaflareReadTime, () => AiMove.Create(Cluster(OppositeGigaflare(c, 0), Everyone)).NaturalOrder(), jitter: 0f, sprint: true);
            ai.Move(Scenario.GigaflareHits[c][0] + StepAfterHit, () => AiMove.Create(Cluster(OppositeGigaflare(c, 1), Everyone)).NaturalOrder(), jitter: 0f, sprint: true);
            ai.Move(Scenario.GigaflareHits[c][1] + StepAfterHit, () => AiMove.Create(Cluster(OppositeGigaflare(c, 2), Everyone)).NaturalOrder(), jitter: 0f, sprint: true);
            ai.Move(Scenario.GigaflareHits[c][2] + AfterTrinity, () => AiMove.Create(TrinitySpots(gigaflarePair, 0)).NaturalOrder(), jitter: 0f);
            ai.Move(Scenario.TrinityHits[2 * gigaflarePair] + AfterTrinity, () => AiMove.Create(TrinitySpots(gigaflarePair, 1)).NaturalOrder(), jitter: 0f);
        }
        var lastPair = Scenario.TrinityHits.Length / 2 - 1;
        if (!Kr) ai.Move(Scenario.TrinityHits[^2] + StepAfterHit, () => AiMove.Create(TopEnmityTankFacesHimNorth(new Vector2?[8], lastPair)).NaturalOrder(), jitter: 0f, sprint: true);
        MoveLive(ai, Scenario.MornAfahsEdgeCast + 0.5f, () => Kr ? HealersInFrontOffTankRearTakeTheFirstTowers() : AlwaysThreeThreeTwo ? HealersNorthMainTankRearTakeTheFirstTowers() : HealersAndMainTankTakeTheFirstTowers());
    }

    private void MoveLive(AiManager ai, float at, Func<Vector2?[]> spots, bool sprint = false, [System.Runtime.CompilerServices.CallerFilePath] string file = "", [System.Runtime.CompilerServices.CallerLineNumber] int line = 0) =>
        ai.Move(at, () => state.LivePlan.Decide(at, () => AiMove.Create(spots()).NaturalOrder(), sprint), jitter: 0f, sprint: sprint, file: file, line: line);

    private static int ExaflarePair(int cycle) => 3 * cycle;

    private static bool FollowsAnExaflare(int trinityPair) => trinityPair % 3 == 0;

    private static Vector2?[] TopEnmityTankFacesHimNorth(Vector2?[] spots, int trinityPair)
    {
        spots[(int)State.TopEnmityTank(trinityPair)] = NorthOfTheDragonKing;
        return spots;
    }

    private static Vector2?[] TopEnmityTankFacesHimSouth(Vector2?[] spots, int trinityPair)
    {
        spots[(int)State.TopEnmityTank(trinityPair)] = SouthOfTheDragonKing;
        return spots;
    }

    private Vector2 ExaflareStart(int cycle)
        => state.Turned(state.ExaflareElement(cycle) == AscalonElement.Ice ? IceExaflareStartInsideRearLeft : FlamesExaflareStartOutsideRearLeft);

    private Vector2 OppositeGigaflare(int cycle, int blast)
    {
        var radius = blast == 0 && state.GigaflareElement(cycle) == AscalonElement.Ice ? IceGigaflareRadius : GigaflareRadius;
        return -Vector2.Normalize(state.GigaflareSpot(cycle, blast)) * radius;
    }

    private static readonly Vector2 KrTopEnmityWest = new(-7.7f, 0.5f);
    private static readonly Vector2 KrSecondEnmityEast = new(7.7f, 0.5f);
    private static readonly Vector2 KrTopEnmityBehind = new(0f, 9.2f);
    private static readonly Vector2 KrSecondEnmityBehindRight = new(6.1f, 7.7f);
    private const float KrGroupsStayRadius = 9f;
    private const float KrAfterGigaflareRadius = 9f;
    private const float KrTanksApartDegrees = 60f;
    private const float KrTankClearOfThePartyDegrees = 60f;

    private Vector2?[] KrTrinitySpots(int pair, int trinity) => (pair % 3) switch
    {
        0 => KrTrinityAfterExaflares(pair, trinity),
        1 => KrTrinityAfterAkhMorn(pair, trinity),
        _ => KrTrinityAfterGigaflares(pair, trinity),
    };

    private Vector2?[] KrTrinityAfterExaflares(int pair, int trinity) =>
        WithTrinityTargets(Cluster(state.Turned(StepBackFromTheRearExaflare), NonTanks), pair, trinity, KrTopEnmityWest, KrSecondEnmityEast);

    private Vector2?[] KrTrinityAfterAkhMorn(int pair, int trinity)
    {
        var spots = Cluster(state.TurnedSpot(EdgeSpot.Party) * (KrGroupsStayRadius / State.SpotRadius), GroupOne);
        Place(spots, Cluster(state.TurnedSpot(EdgeSpot.SecondParty) * (KrGroupsStayRadius / State.SpotRadius), GroupTwo));
        return WithTrinityTargets(spots, pair, trinity, state.Turned(KrTopEnmityBehind), state.Turned(KrSecondEnmityBehindRight));
    }

    private Vector2?[] KrTrinityAfterGigaflares(int pair, int trinity)
    {
        var cycle = pair / 3;
        var party = Bearing(OppositeGigaflare(cycle, 2));
        var cameFrom = Bearing(OppositeGigaflare(cycle, 1));
        var walk = Normalize(party - cameFrom) < 180f ? 1f : -1f;
        var top = new[] { 0f, 180f }.MinBy(northOrSouth =>
        {
            var ahead = Normalize(walk * (northOrSouth - party));
            return ahead < KrTankClearOfThePartyDegrees ? ahead + 360f : ahead;
        });
        var behindHim = At(top + 180f, BehindOutsideTheDragonKing.Y);
        return WithTrinityTargets(Cluster(behindHim, NonTanks), pair, trinity, At(top, KrAfterGigaflareRadius), At(top + walk * KrTanksApartDegrees, KrAfterGigaflareRadius));
    }

    private static Vector2?[] WithTrinityTargets(Vector2?[] spots, int pair, int trinity, Vector2 topEnmity, Vector2 secondEnmity)
    {
        spots[(int)Bait(pair, trinity)] = MiddleOfTheDragonKing;
        var top = State.TopEnmityTank(pair);
        spots[(int)top] = topEnmity;
        spots[(int)State.OtherTank(top)] = secondEnmity;
        return spots;
    }

    private static float Bearing(Vector2 at) => Normalize(MathF.Atan2(at.X, -at.Y) * 180f / MathF.PI);

    private static float Normalize(float degrees) => (degrees % 360f + 360f) % 360f;

    private static Vector2 At(float bearing, float radius)
    {
        var (sin, cos) = MathF.SinCos(bearing * MathF.PI / 180f);
        return new Vector2(sin * radius, -cos * radius);
    }

    private Vector2?[] TrinitySpots(int pair, int trinity)
    {
        if (Kr) return KrTrinitySpots(pair, trinity);
        var bait = Bait(pair, trinity);
        var spots = Cluster(state.Turned(BehindOutsideTheDragonKing), NonTanks.Where(r => r != bait));
        spots[(int)bait] = MiddleOfTheDragonKing;
        var shortWalk = strat == DsrStrat.Lpdu && FollowsAnExaflare(pair);
        spots[(int)MainTank] = state.Turned(shortWalk ? MainTankRearLeft : MainTankFrontLeft);
        spots[(int)OffTank] = state.Turned(shortWalk ? OffTankRearRight : OffTankFrontRight);
        if (trinity == 1) spots[(int)State.TopEnmityTank(pair)] = null;
        return spots;
    }

    private static PartyRole Bait(int pair, int trinity) => TrinityPairs[pair % TrinityPairs.Length][trinity];

    private Vector2 AkhMornSpot(int cycle, EdgeSpot spot)
        => state.TurnedSpot(spot) * ((state.AkhMornElement(cycle) == AscalonElement.Ice ? IceAkhMornRadius : FlamesAkhMornRadius) / State.SpotRadius);

    private Vector2?[] AkhMornSpots(int cycle)
    {
        if (cycle == 0 || AlwaysThreeThreeTwo)
        {
            var spots = Cluster(AkhMornSpot(cycle, EdgeSpot.Party), GroupOne);
            Place(spots, Cluster(AkhMornSpot(cycle, EdgeSpot.SecondParty), GroupTwo));
            Place(spots, Cluster(AkhMornSpot(cycle, EdgeSpot.Tanks), [MainTank, OffTank]));
            return spots;
        }
        var six = Cluster(AkhMornSpot(cycle, EdgeSpot.Party), NonTanks);
        six[(int)state.InvulnTank(cycle)] = AkhMornSpot(cycle, EdgeSpot.Tanks);
        six[(int)state.KitchenSinkTank(cycle)] = AkhMornSpot(cycle, EdgeSpot.SecondParty);
        return six;
    }

    private void InvulnTheRearTowerTank(int cycle)
    {
        if (cycle == 0 || AlwaysThreeThreeTwo || world.Party.Get(state.InvulnTank(cycle)) is not { } tank || !tank.IsAlive() || !world.Party.IsBotDriven(tank)) return;
        DamageSolver.GiveBotInvuln(tank, Scenario.AkhMornLastHit(cycle) - Scenario.AkhMornFirstHits[cycle] + 1f);
    }

    private Vector2?[] HealersAndMainTankTakeTheFirstTowers()
    {
        var spots = Cluster(state.Turned(OutOfEveryTower), Everyone);
        spots[(int)MainTank] = state.TurnedSpot(EdgeSpot.Party);
        spots[(int)ShieldHealer] = state.TurnedSpot(EdgeSpot.SecondParty);
        spots[(int)RegenHealer] = state.TurnedSpot(EdgeSpot.Tanks);
        return spots;
    }

    private Vector2?[] HealersNorthMainTankRearTakeTheFirstTowers()
    {
        var spots = Cluster(state.Turned(OutOfEveryTower), Everyone);
        spots[(int)RegenHealer] = state.TurnedSpot(EdgeSpot.Party);
        spots[(int)ShieldHealer] = state.TurnedSpot(EdgeSpot.SecondParty);
        spots[(int)MainTank] = state.TurnedSpot(EdgeSpot.Tanks);
        return spots;
    }

    private Vector2?[] HealersInFrontOffTankRearTakeTheFirstTowers()
    {
        var spots = Cluster(state.Turned(OutOfEveryTower), Everyone);
        spots[(int)RegenHealer] = state.TurnedSpot(EdgeSpot.Party);
        spots[(int)ShieldHealer] = state.TurnedSpot(EdgeSpot.SecondParty);
        spots[(int)OffTank] = state.TurnedSpot(EdgeSpot.Tanks);
        return spots;
    }

    private static void Place(Vector2?[] into, Vector2?[] from)
    {
        for (var i = 0; i < into.Length; i++)
            if (from[i] is { } spot) into[i] = spot;
    }

    private static Vector2?[] Cluster(Vector2 centre, IEnumerable<PartyRole> roles)
    {
        var spots = new Vector2?[8];
        var i = 0;
        foreach (var role in roles)
        {
            spots[(int)role] = centre + new Vector2(0.5f * (i % 3 - 1), 0.5f * (i / 3 - 1));
            i++;
        }
        return spots;
    }
}
