using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Core.Game.Party.PartyRole;
using State = AsuMech.Scenarios.Ucob.P2Nael.UcobP2NaelState;
using Scenario = AsuMech.Scenarios.Ucob.P2Nael.UcobP2NaelScenario;

namespace AsuMech.Scenarios.Ucob.P2Nael;

public class UcobP2NaelAi : IScenarioAi<UcobP2NaelState>
{
    public virtual string Name => "Stack north of Nael, rotate clockwise, fire in-out-in-in";

    private static readonly Dictionary<PartyRole, float> SpreadDegrees = new()
    {
        [MainTank] = 0f, [OffTank] = 180f, [RegenHealer] = 135f, [ShieldHealer] = 225f,
        [MeleeDpsA] = 90f, [MeleeDpsB] = 270f, [PhysRangedDps] = 45f, [CasterDps] = 315f,
    };
    private static readonly Vector2 PreHeavensfallStack = new(0f, 4.5f);
    private const float SpreadRadius = 12f;
    private const float DiveRadius = 9f;
    private const float StackRadius = 4.8f;
    private static readonly float[] DanceDegrees = [0f, 90f, 180f, 270f];
    private const float CloseEarRadius = 5.2f;
    private const float FarEarRadius = 11f;
    private static readonly float[] FarEarDegrees = [-35f, 35f];
    private const float FireOutRadius = 11f;
    private const float ChariotRadius = 11f;
    private const float ClockRadius = 5f;
    private const float RavenDynamoDistance = 2f;
    private const float RavenChariotDistance = 11.5f;
    private const float PuddleClearance = 6f;
    private const float DodgeTrigger = 5.2f;
    private const float EarClearance = 6.5f;
    private const float DoomWalk = 4f;
    private const float CleanseSearchRadius = 3f;
    private const float WalkRecheck = 0.4f;
    private const float StackLead = 2.6f;
    private const float After = 0.05f;

    protected State state = null!;
    protected SimWorld world = null!;
    private Vector2 nael = new(0f, 9f);
    private Vector2 inward = new(0f, -1f);
    private int danceStep;
    private float danceRadius = StackRadius;
    private Vector2? ravenSpot;
    private readonly Dictionary<PartyRole, (Vector2 Spot, float From, float Until)> dodges = [];
    private readonly List<CleanseWalk> doomWalks = [];

    public virtual void Run(UcobP2NaelState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        nael = new Vector2(0f, 9f);
        inward = new Vector2(0f, -1f);
        ResetDance();
        ravenSpot = null;
        dodges.Clear();
        doomWalks.Clear();
        fixedEars.Clear();
        livePuddles.Clear();
        Array.Clear(sentTo);
        Array.Clear(arrivesAt);
        ai = new AiManager(world);
        if (state.Push == NaelPush.DivebombsOnly)
        {
            nael = Scenario.DivebombsNaelSpot;
            FaceTheMiddle();
            ai.Move(Scenario.DivebombsStart + After, () => Formation(), jitter: 0f, sprint: true, live: true);
            BaitTheDivebombs(ai);
            return;
        }
        var times = new SortedSet<float> { 0.3f, Scenario.Heavensfall + 0.2f, Scenario.ThermionicBurstCasts[0] + Scenario.ThermionicBurstCastSeconds + After };
        ai.Move(Scenario.DalamudDive + After, () =>
        {
            nael = WhereItStands(state.OpeningTank) ?? nael;
            inward = TowardTheStackAfterTheOpeningDive(nael);
            return Formation(look: false);
        }, jitter: 0f, sprint: true);
        times.Add(Scenario.DalamudDive + 0.15f);

        for (var i = 0; i < Scenario.ThunderMarks.Length; i++)
        {
            times.Add(ThunderEarsFrom(i));
            times.Add(ThunderSplash(i) + After);
        }
        foreach (var fire in new[] { 0, 2, 3 })
        {
            times.Add(Fireball(fire) - StackLead);
            times.Add(Fireball(fire) + After);
        }
        times.Add(Scenario.FireTethers[State.FireTakenAlone] + After);
        times.Add(Fireball(State.FireTakenAlone) + After);
        times.Add(FireballAloneAgainFrom);
        for (var q = 0; q < Scenario.Quotes.Length; q++)
        {
            times.Add(Scenario.Quotes[q] + 0.2f);
            foreach (var at in Scenario.QuoteMoves[q])
            {
                times.Add(at - StackLead);
                times.Add(at + After);
            }
        }
        times.Add(DanceStarts[1]);
        times.Add(DanceStarts[2]);
        foreach (var (from, to) in TimeToDrag)
        {
            times.Add(from);
            times.Add(from + SheIsDraggedBy);
            times.Add(to);
        }
        ai.Move(Scenario.QuoteMoves[2][0] + After, () =>
        {
            var home = nael;
            nael = WhereItStands(state.RavenDiveTarget) ?? nael;
            FaceTheMiddle();
            ravenSpot = nael + Vector2.Normalize(home - nael + new Vector2(0.001f, 0f)) * (state.Quotes[2].Second == NaelMove.LunarDynamo ? RavenDynamoDistance : RavenChariotDistance);
            return Formation(look: false);
        }, jitter: 0f, sprint: true, live: true);
        ai.Move(DanceStarts[2], StartTheLastDanceWhereTheStackStands, jitter: 0f, sprint: true, live: true);
        ai.Move(DanceStarts[1], () => { ResetDance(); return Formation(DanceStarts[1]); }, jitter: 0f, sprint: true, live: true);
        ai.Move(StackRegroupsAfterFirstDance, () => { ResetDance(); return Formation(StackRegroupsAfterFirstDance); }, jitter: 0f, sprint: true, live: true);

        for (var set = 0; set < Scenario.WingsCasts.Length; set++)
        {
            for (var i = 0; i < Scenario.WingsCasts[set].Length; i++)
            {
                var (s, n) = (set, i);
                var cast = Scenario.WingsCasts[set][i];
                ai.Move(cast + 0.08f, () => DodgeWings(s, n, cast), jitter: 0f, sprint: true, live: true);
                times.Add(cast + Scenario.WingsCastSeconds + After);
                var go = CleanseWalkFrom(cast);
                for (var t = go; t <= go + DoomWalk + 0.01f; t += WalkRecheck) times.Add(t);
            }
        }

        foreach (var at in times)
            ai.Move(at, () => Formation(at), jitter: 0f, sprint: true, live: at > Scenario.DalamudDive + After);

        for (var at = Scenario.DalamudDive + FollowNaelEvery; at < Scenario.RavensbeakCast; at += FollowNaelEvery)
            ai.Move(at, GoWithNael, jitter: 0f, sprint: true, live: true);

        if (state.HasDivebombs) BaitTheDivebombs(ai);
    }

    protected virtual Vector2 NaelHome => new(0f, 9f);
    protected virtual bool MainTankHoldsHerFromTheNorth => false;

    private const float FollowNaelEvery = 0.5f;
    private const float NaelMoved = 0.6f;
    private const float HoldReach = 2.9f;
    private const float PullReach = 3.1f;
    private const float DraggedPastTheMiddle = 4f;
    private const float SheIsDraggedBy = 2.5f;
    private const float BesideNaelClearance = State.WingsRadius + 0.4f;
    private const int EarsPastTheLoneFire = 1;
    private const float AboutToLand = 0.3f;
    private static readonly (float From, float To)[] TimeToDrag = [(Scenario.DalamudDive + 0.5f, 36.5f), (57.85f, 62.5f), (91.6f, 98f)];

    private void FaceTheMiddle()
    {
        if (nael.LengthSquared() > 0.01f) inward = Vector2.Normalize(-nael);
    }

    protected virtual Vector2 TowardTheStackAfterTheOpeningDive(Vector2 naelAt) => naelAt.LengthSquared() > 0.01f ? Vector2.Normalize(-naelAt) : inward;

    private PartyRole TankHoldingHer(float now) => now < Scenario.BahamutsFavor ? state.OpeningTank : MainTank;

    private Vector2? NaelStands()
        => world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && e.BNpcBaseId == UcobConstants.BNpcBaseId.NaelDeusDarnus) is { } boss
            ? UcobSim.Flat(boss.Position)
            : null;

    private void LookForNael()
    {
        if (world.Events.Elapsed <= Scenario.DalamudDive + After) return;
        nael = NaelStands() ?? nael;
        if (danceStep == 0 && ravenSpot is null && Vector2.Dot(inward, nael) > DraggedPastTheMiddle) FaceTheMiddle();
    }

    private ISwapStep GoWithNael()
        => NaelStands() is { } at && Vector2.Distance(at, nael) > NaelMoved ? Formation() : AiMove.Create(new Vector2?[8]).NaturalOrder();

    private Vector2 HoldingSpot(PartyRole holder, float now)
    {
        if (TimeToDrag.Any(w => now >= w.From && now < w.To))
        {
            if (Vector2.Distance(nael, NaelHome) > NaelMoved) return NaelHome + Vector2.Normalize(NaelHome - nael) * PullReach;
            if (MainTankHoldsHerFromTheNorth) return nael + new Vector2(0f, -HoldReach);
        }
        var towardTheStack = nael + Vector2.Normalize(Cluster() - nael) * HoldReach;
        var spot = livePuddles.Any(p => p.Until > now && Vector2.Distance(p.At, towardTheStack) < BesideNaelClearance) ? Cluster() : towardTheStack;
        return WhereItStands(holder) is { } here && WalksIntoALivePuddle(here, spot, now, float.MaxValue) ? here : spot;
    }

    private bool WalksIntoALivePuddle(Vector2 here, Vector2 spot, float now, float landsWithin)
        => livePuddles.Any(p => p.Until > now && p.Until - now < landsWithin && Vector2.Distance(p.At, here) > State.WingsRadius
                                && DistanceToSegment(p.At, here, spot) < BesideNaelClearance);

    private static readonly float[] AcrossOffsets = [0f, 20f, -20f, 40f, -40f, 60f, -60f, 75f, -75f];

    private Vector2 MainTankAcrossFromTheStack
    {
        get
        {
            var across = Vector2.Normalize(nael - Cluster()) * HoldReach;
            return AcrossOffsets.Select(degrees => nael + Rotate(across, degrees))
                .OrderByDescending(spot => livePuddles.Where(p => p.Until > world.Events.Elapsed)
                    .Select(p => MathF.Min(BesideNaelClearance, Vector2.Distance(p.At, spot))).DefaultIfEmpty(BesideNaelClearance).Min())
                .First();
        }
    }

    private Vector2? WingsPuddleShown()
        => world.Children.OfType<SimEnemy>()
            .Where(e => e.IsActive && e.IsCasting && e.CastActionId == UcobConstants.ActionId.WingsOfSalvation)
            .Select(e => Flat(e.CastTargetLocation))
            .FirstOrDefault();

    protected const float BaitRadius = 21f;
    private const float StagingRadius = 14f;
    private const float StepOffThePuddle = 7f;
    private const float LongestDashToTheBaitSpot = 10f;
    private const float FirstStagingSwing = 25f;
    private const float CentreClusterRadius = 1.5f;
    private const float RegroupBeforeTheQuote = 1.5f;
    private const float WaitingShare = 0.6f;
    private const float SpreadOutRadius = 7f;
    private const float TankDiveRadius = 12f;
    protected const float PathClearance = 1.5f;
    private const float SpreadClearance = 0.5f;
    private const float LongestDashBetweenTheQuoteMoves = 20.5f;
    private const float HalfSlot = 22.5f;
    private const float MeetTheLastBaitRadius = 6f;
    private static readonly float[] SingleDragonOffsets = [35f, -35f, 25f, -25f, 50f, -50f, 15f, -15f, 60f, -60f, 70f, -70f, 80f, -80f];
    private static readonly float[] StagingSwings = [30f, -30f, 40f, -40f, 20f, -20f, 50f, -50f, 60f, -60f];

    protected readonly Vector2[] baitSpots = new Vector2[State.Divebombs];
    private readonly Vector2[] stagingSpots = new Vector2[State.Divebombs];
    private readonly Vector2[] sideSteps = new Vector2[State.Divebombs];

    private void BaitTheDivebombs(AiManager ai)
    {
        PlanTheBaitRoutes();
        var everyone = Enum.GetValues<PartyRole>();
        ai.Move(Scenario.DivebombQuoteAt, () => AiMove.Create(Cluster(Vector2.Zero, everyone)).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(Scenario.DivebombMarkers[0] + After, () => Send(Bait(0), stagingSpots[0]), jitter: 0f, sprint: true);
        ai.Move(Scenario.Hypernovas[0] + After, () => Send(Bait(0), baitSpots[0]), jitter: 0f, sprint: true);
        ai.Move(Scenario.DivebombMarkers[1] + After, () => Send(Bait(1), stagingSpots[1] * WaitingShare), jitter: 0f, sprint: true);
        ai.Move(Scenario.DivebombLocks[0] + After, () => Send(Bait(0), Vector2.Zero), jitter: 0f, sprint: true);
        ai.Move(Scenario.Hypernovas[1] + After, () => Send(Bait(1), stagingSpots[1]), jitter: 0f, sprint: true);
        ai.Move(Scenario.Hypernovas[2] + After, () => Send(Bait(1), sideSteps[1]), jitter: 0f, sprint: true);
        ai.Move(Scenario.Hypernovas[3] + After, () => Send(Bait(1), baitSpots[1]), jitter: 0f, sprint: true);
        ai.Move((TheLastBaitWaitsForTheFirstDive ? Scenario.DivebombLocks[0] + Scenario.CauterizeCastSeconds : Scenario.Hypernovas[3]) + After, () => Send(Bait(2), baitSpots[2]), jitter: 0f, sprint: true);
        ai.Move(Scenario.DivebombLocks[1] + After, () => Send(Bait(1), Vector2.Zero), jitter: 0f, sprint: true);
        ai.Move(Scenario.DivebombLocks[1] + RegroupBeforeTheQuote, OutForTheFirstQuoteMove, jitter: 0f, sprint: true);
        ai.Move(Scenario.DivebombLocks[1] + Scenario.CauterizeCastSeconds + After, InForTheSecondQuoteMove, jitter: 0f, sprint: true);
        ai.Move(Scenario.DivebombQuoteSecondMove(state.DivebombQuote) + After, () => AiMove.Create(Cluster(Vector2.Zero, everyone.Where(r => r != OffTank))).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(OffTankWalksBack, () => AiMove.Create(Cluster(Vector2.Zero, everyone)).NaturalOrder(), jitter: 0f, sprint: true);
    }

    private float OffTankWalksBack
        => After + (Bait(2) == OffTank || state.DivebombQuote.Second != NaelMove.DalamudDive
            ? Scenario.DivebombQuoteSecondMove(state.DivebombQuote)
            : NaelAndTheLastDragonHaveDived);

    private float NaelAndTheLastDragonHaveDived
        => MathF.Max(Scenario.DivebombQuoteSecondMove(state.DivebombQuote), Scenario.DivebombLocks[^1] + Scenario.CauterizeCastSeconds);

    private PartyRole Bait(int dive) => state.DivebombTargets[dive];

    private static ISwapStep Send(PartyRole role, Vector2 spot)
    {
        var spots = new Vector2?[8];
        spots[(int)role] = spot;
        return AiMove.Create(spots).NaturalOrder();
    }

    protected virtual bool BaitsOnTheMarkers => true;

    protected virtual bool TheLastBaitWaitsForTheFirstDive => false;

    private static readonly Vector2[] MarkerBaits = new[] { WaymarkSlot.A, WaymarkSlot.B, WaymarkSlot.C }
        .Select(slot => UcobConstants.AetherWaymarks.First(w => w.Slot == slot).Offset)
        .Select(at => Vector2.Normalize(new Vector2(at.X, at.Z)) * BaitRadius)
        .ToArray();

    private void PlanTheBaitRoutes()
    {
        var dives = state.DiveDragons;
        var nextToTheFirst = Compass(MidwayClockwise(dives[0][0], dives[0][1])) * BaitRadius;
        var nextToTheSecond = SingleDragonOffsets.Select(offset => Compass(dives[1][0] * 45f + offset) * BaitRadius).ToArray();
        Vector2[] nextToTheLast = [Compass(MidwayClockwise(dives[2][0], dives[2][1])) * BaitRadius, Compass(dives[2][1] * 45f + HalfSlot) * BaitRadius];
        var onTheMarkers = state.DivebombBaits == DivebombBaits.StratsOwn ? BaitsOnTheMarkers : state.DivebombBaits == DivebombBaits.FixedMarkers;
        if (onTheMarkers)
        {
            var (a, b, c) = (MarkerBaits[0], MarkerBaits[1], MarkerBaits[2]);
            (Vector2 First, Vector2[] Seconds, Vector2[] Thirds)[] fewestMovedFirst =
            [
                (a, [b], [c]),
                (a, [b], nextToTheLast), (a, nextToTheSecond, [c]), (nextToTheFirst, [b], [c]),
                (a, nextToTheSecond, nextToTheLast), (nextToTheFirst, [b], nextToTheLast), (nextToTheFirst, nextToTheSecond, [c]),
            ];
            if (fewestMovedFirst.Any(plan => SettleOn(plan.First, plan.Seconds, plan.Thirds) >= PathClearance && MiddleAndSpreadStaySafe())) return;
        }
        ReadTheDragons(nextToTheFirst, nextToTheSecond, nextToTheLast);
    }

    protected virtual void ReadTheDragons(Vector2 midwayFirst, Vector2[] besideTheSecond, Vector2[] midwayLast) => SettleOn(midwayFirst, besideTheSecond, midwayLast);

    protected bool TheFirstDiveCrosses(Vector2 walkTo) => OutsideLines(LinesOf(state.DiveDragons[0], baitSpots[0]), Vector2.Zero, walkTo) < PathClearance;

    protected bool MiddleAndSpreadStaySafe()
        => new[] { 0, 2 }.All(dive => OutsideLines(LinesOf(state.DiveDragons[dive], baitSpots[dive]), Vector2.Zero, Vector2.Zero) - CentreClusterRadius >= PathClearance)
           && SpreadAndTankDiveBearings().Score >= SpreadClearance;

    protected float SettleOn(Vector2 first, IReadOnlyList<Vector2> seconds, IReadOnlyList<Vector2> thirds)
    {
        baitSpots[0] = first;
        stagingSpots[0] = Compass(CompassDegrees(first) + FirstStagingSwing) * StagingRadius;
        sideSteps[0] = first;
        var best = SecondBaitRoute(seconds, thirds[0]);
        foreach (var third in thirds.Skip(1))
            if (best.Score < PathClearance && SecondBaitRoute(seconds, third) is var other && other.Score > best.Score) best = other;
        (baitSpots[1], stagingSpots[1], sideSteps[1], baitSpots[2]) = (best.Second.Bait, best.Second.Staging, best.Second.SideStep, best.ThirdBait);
        return best.Score;
    }

    private (float Score, BaitRoute Second, Vector2 ThirdBait) SecondBaitRoute(IReadOnlyList<Vector2> secondBaits, Vector2 thirdBait)
    {
        var dives = state.DiveDragons;
        var firstLines = LinesOf(dives[0], baitSpots[0]);
        var best = (Score: float.MinValue, Second: default(BaitRoute), ThirdBait: thirdBait);
        foreach (var secondBait in secondBaits)
        {
            var second = BestRoute(secondBait, firstLines, [stagingSpots[0], baitSpots[0]]);
            var secondLines = LinesOf(dives[1], secondBait);
            var hard = MathF.Min(OutsideLines(firstLines, secondBait, secondBait), OutsideLines(secondLines, Vector2.Zero, Vector2.Zero) - CentreClusterRadius);
            var score = hard < PathClearance ? hard - 100f : MathF.Min(second.Clearance, MathF.Min(
                OutsideLines(secondLines, Vector2.Zero, thirdBait),
                AwayFromPuddles([stagingSpots[0], baitSpots[0], second.Staging, second.SideStep], Vector2.Zero, thirdBait)));
            if (score > best.Score) best = (score, second, thirdBait);
            if (score >= PathClearance) break;
        }
        return best;
    }

    private readonly record struct BaitRoute(Vector2 Bait, Vector2 Staging, Vector2 SideStep, float Clearance);

    private static BaitRoute BestRoute(Vector2 bait, IReadOnlyList<(Vector2 From, Vector2 Aim)> earlierLines, IReadOnlyList<Vector2> earlierPuddles)
    {
        var best = new BaitRoute(bait, bait, bait, float.MinValue);
        foreach (var swing in StagingSwings)
        {
            var staging = Compass(CompassDegrees(bait) + swing) * StagingRadius;
            for (var degrees = 0f; degrees < 360f; degrees += 30f)
            {
                var sideStep = staging + Compass(degrees) * StepOffThePuddle;
                var withStaging = earlierPuddles.Append(staging).ToList();
                var clearance = new[]
                {
                    OutsideLines(earlierLines, sideStep, bait),
                    LongestDashToTheBaitSpot - Vector2.Distance(sideStep, bait),
                    BaitRadius + 0.5f - sideStep.Length(),
                    sideStep.Length() - (SpreadOutRadius + State.HypernovaPuddleRadius + 1f),
                    AwayFromPuddles(earlierPuddles, Vector2.Zero, staging),
                    AwayFromPuddles(earlierPuddles, staging, sideStep),
                    AwayFromPuddles(withStaging, sideStep, bait),
                    AwayFromPuddles(withStaging.Append(sideStep).ToList(), bait, Vector2.Zero),
                }.Min();
                if (clearance > best.Clearance) best = new BaitRoute(bait, staging, sideStep, clearance);
            }
        }
        return best;
    }

    private static List<(Vector2 From, Vector2 Aim)> LinesOf(IEnumerable<int> slots, Vector2 aim)
        => slots.Select(slot => (State.DragonPosition(slot), aim)).ToList();

    private static float OutsideLines(IEnumerable<(Vector2 From, Vector2 Aim)> lines, Vector2 start, Vector2 end)
        => !lines.Any() ? float.MaxValue : lines.Min(line => Walk(start, end).Min(at => OutsideLine(line.From, line.Aim, at)));

    private static float OutsideLine(Vector2 from, Vector2 aim, Vector2 at)
    {
        var along = Vector2.Normalize(aim - from);
        var offset = at - from;
        var ahead = Vector2.Dot(offset, along);
        var aside = MathF.Abs(along.X * offset.Y - along.Y * offset.X);
        return MathF.Max(aside - State.CauterizeHalfWidth, MathF.Max(-ahead, ahead - State.CauterizeLength));
    }

    private static float AwayFromPuddles(IReadOnlyList<Vector2> puddles, Vector2 start, Vector2 end)
        => puddles.Count == 0 ? float.MaxValue : puddles.Min(p => Walk(start, end).Min(at => Vector2.Distance(at, p))) - State.HypernovaPuddleRadius;

    private static IEnumerable<Vector2> Walk(Vector2 start, Vector2 end)
    {
        var steps = Math.Max(1, (int)(Vector2.Distance(start, end) / 0.5f));
        for (var i = 0; i <= steps; i++) yield return Vector2.Lerp(start, end, i / (float)steps);
    }

    private ISwapStep OutForTheFirstQuoteMove()
    {
        var (_, spread, tank) = SpreadAndTankDiveBearings();
        var spots = Cluster(Vector2.Zero, Enum.GetValues<PartyRole>().Where(r => r != OffTank));
        spots[(int)OffTank] = Compass(tank) * TankDiveRadius;
        if (state.DivebombQuote.First == NaelMove.MeteorStream)
            for (var i = 0; i < state.DivebombSpreads.Count; i++)
                spots[(int)state.DivebombSpreads[i]] = Compass(spread + 90f * i) * SpreadOutRadius;
        spots[(int)Bait(2)] = null;
        return AiMove.Create(spots).NaturalOrder();
    }

    private ISwapStep InForTheSecondQuoteMove()
    {
        var stackOnTheLastBait = state.DivebombQuote.Second == NaelMove.ThermionicBeam && state.DivebombStackTarget == Bait(2);
        var meet = stackOnTheLastBait ? Vector2.Normalize(baitSpots[2]) * MeetTheLastBaitRadius : Vector2.Zero;
        var spots = Cluster(meet, Enum.GetValues<PartyRole>());
        if (state.DivebombQuote.Second == NaelMove.DalamudDive) spots[(int)OffTank] = Compass(SpreadAndTankDiveBearings().Tank) * TankDiveRadius;
        return AiMove.Create(spots).NaturalOrder();
    }

    private (float Score, float Spread, float Tank) SpreadAndTankDiveBearings()
    {
        var puddles = new[] { stagingSpots[0], baitSpots[0], stagingSpots[1], sideSteps[1] };
        var secondLines = LinesOf(state.DiveDragons[1], baitSpots[1]);
        var thirdLines = LinesOf(state.DiveDragons[2], baitSpots[2]);
        var best = (Score: float.MinValue, Spread: 0f, Tank: 0f);
        foreach (var spread in new[] { 0f, 45f, 22.5f, 67.5f })
            foreach (var tank in TankDiveBearings(spread))
            {
                var tankSpot = Compass(tank) * TankDiveRadius;
                var spreads = Enumerable.Range(0, 4).Select(i => Compass(spread + 90f * i) * SpreadOutRadius).ToList();
                var score = new[]
                {
                    AwayFromPuddles(puddles, Bait(2) == OffTank ? baitSpots[2] : Vector2.Zero, tankSpot),
                    OutsideLines(secondLines, tankSpot, tankSpot),
                    OutsideLines(thirdLines, tankSpot, tankSpot),
                    Bait(2) == OffTank
                        ? LongestDashBetweenTheQuoteMoves - Vector2.Distance(baitSpots[2], tankSpot)
                        : Walk(baitSpots[2], Vector2.Zero).Min(at => Vector2.Distance(at, tankSpot)) - State.DalamudDiveRadius,
                    spreads.Min(at => MathF.Min(AwayFromPuddles(puddles, Vector2.Zero, at), OutsideLines(secondLines, at, at))),
                }.Min();
                if (score > best.Score) best = (score, spread, tank);
            }
        return best;
    }

    private IEnumerable<float> TankDiveBearings(float spread)
        => Bait(2) == OffTank && state.DivebombQuote.Second == NaelMove.DalamudDive
            ? Enumerable.Range(0, 24).Select(i => 15f * i)
            : Enumerable.Range(0, 4).Select(k => spread + 45f + 90f * k);

    protected static float MidwayClockwise(int firstSlot, int secondSlot) => (firstSlot + secondSlot) * 45f / 2f;

    protected static Vector2 Compass(float degrees)
    {
        var r = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(r), -MathF.Cos(r));
    }

    private static float CompassDegrees(Vector2 at) => MathF.Atan2(at.X, -at.Y) * 180f / MathF.PI;

    private static readonly float[] DanceStarts = [Scenario.QuoteMoves[0][1] + After, Scenario.QuoteMoves[1][1] + After, Fireball(3) + After];
    private const float FireballAloneAgainFrom = 89.0f;
    private const float StackRegroupsAfterFirstDance = 57.8f;

    private static float Fireball(int i) => Scenario.FireTethers[i] + Scenario.FireballAfterTether;
    private static float ThunderSplash(int i) => Scenario.ThunderMarks[i] + Scenario.ThunderstruckAfterMark + Scenario.ThunderstruckSeconds;
    private static float ThunderEarsFrom(int i) => i == 3 ? Fireball(3) + After : Scenario.ThunderMarks[i] + Scenario.ThunderstruckAfterMark + After;

    private static float CleanseWalkFrom(float cast)
    {
        var go = cast + Scenario.WingsCastSeconds + 0.08f;
        for (var i = 0; i < Scenario.ThunderMarks.Length; i++)
            if (ThunderSplash(i) is var splash && splash >= go - 1f && splash <= go + 1.2f) go = MathF.Max(go, splash + 0.15f);
        return go;
    }

    private ISwapStep StartTheLastDanceWhereTheStackStands()
    {
        LookForNael();
        var here = ravenSpot is { } afterTheDive ? StackForTheFourthFire(afterTheDive) : Cluster();
        ravenSpot = null;
        ResetDance();
        danceStep = Enumerable.Range(0, DanceDegrees.Length).MinBy(step => Vector2.Distance(DanceSpot(step), here));
        return Formation();
    }

    private void ResetDance()
    {
        danceStep = 0;
        danceRadius = StackRadius;
    }

    private ISwapStep Formation(float? at = null, bool look = true, [CallerLineNumber] int step = 0)
    {
        if (look) LookForNael();
        return SendTo(Spots(world.Events.Elapsed), at, step);
    }

    private ISwapStep DodgeWings(int set, int index, float cast, [CallerLineNumber] int step = 0)
    {
        LookForNael();
        var now = world.Events.Elapsed;
        if (world.Party.Get(state.WingsTargets[set][index]) is { } target && target.IsAlive())
        {
            var puddle = WingsPuddleShown() ?? WhereItStands(state.WingsTargets[set][index])!.Value;
            var until = cast + Scenario.WingsCastSeconds + After;
            livePuddles.Add((puddle, until));
            TurnTheStackAQuarterClockwise();
            var later = Spots(until - 0.3f);
            foreach (var role in Enum.GetValues<PartyRole>())
            {
                if (later[(int)role] is not { } walking) continue;
                var spot = Spot(role, until - 0.3f, afterWalk: true);
                if (IsInCluster(spot) || (role == MainTank && Vector2.Distance(walking, puddle) > State.WingsRadius + 0.1f)) continue;
                var at = WhereItStands(role) ?? spot;
                if (new[] { walking, spot, at }.All(p => Vector2.Distance(p, puddle) > DodgeTrigger)) continue;
                var from = now;
                while (from < until && IsInCluster(Spot(role, from)))
                    from += 0.1f;
                dodges[role] = (StepClockwise(spot, puddle), from, until);
            }
            var circle = Array.IndexOf(Scenario.WingsCasts[set], cast);
            if (circle < state.DoomTargets[set].Count)
            {
                var go = CleanseWalkFrom(cast);
                doomWalks.Add(new CleanseWalk(state.DoomTargets[set][circle], puddle, go, go + DoomWalk));
            }
        }
        return SendTo(Spots(now), cast + 0.08f, step, reactingToAPuddle: true);
    }

    private void TurnTheStackAQuarterClockwise()
    {
        danceStep = (danceStep + 1) % DanceDegrees.Length;
        danceRadius = StackRadius;
    }

    private PartyRole Walker(CleanseWalk walk, float now)
    {
        if (walk.Settled || now < walk.From || now > world.Events.Elapsed + 0.05f) return walk.Role;
        var walking = doomWalks.Where(w => w != walk && w.Settled && w.Until > now).Select(w => w.Role).ToHashSet();
        var closestToZero = Enum.GetValues<PartyRole>()
            .Where(r => !walking.Contains(r))
            .Select(r => (Role: r, Doom: world.Party.Get(r) is { } member && member.IsAlive() ? member.FindStatus(UcobConstants.StatusId.Doom) : null))
            .Where(d => d.Doom != null)
            .OrderBy(d => d.Doom!.Remaining)
            .Select(d => (PartyRole?)d.Role)
            .FirstOrDefault();
        if (closestToZero is { } role) walk.Role = role;
        walk.Settled = true;
        return walk.Role;
    }

    private Vector2 CleanseLaidAt(Vector2 expected)
        => world.Children.OfType<SimEventObject>()
            .Where(e => e.IsActive && e.SpawnConfig.EObjId == UcobConstants.EObjId.WingsOfSalvationCleanse)
            .Select(e => new Vector2(e.Position.X, e.Position.Z))
            .Where(at => Vector2.Distance(at, expected) <= CleanseSearchRadius)
            .OrderBy(at => Vector2.Distance(at, expected))
            .Cast<Vector2?>()
            .FirstOrDefault() ?? expected;

    private bool StillDoomed(PartyRole role, float at)
        => at > world.Events.Elapsed + 0.05f || world.Party.Get(role) is not { } member || member.HasStatus(UcobConstants.StatusId.Doom);

    private bool IsInCluster(Vector2 spot) => Vector2.Distance(spot, Cluster()) <= 1f;

    private Vector2 StepClockwise(Vector2 spot, Vector2 puddle)
    {
        var from = Vector2.Normalize(spot - nael + new Vector2(0.001f, 0f));
        for (var radius = MathF.Max(Vector2.Distance(spot, nael), StackRadius); radius < 20f; radius += 2.5f)
            for (var degrees = 20f; degrees <= 180f; degrees += 10f)
            {
                var candidate = nael + Rotate(from, degrees) * radius;
                if (Vector2.Distance(candidate, puddle) >= PuddleClearance) return candidate;
            }
        return spot;
    }

    private Vector2?[] Spots(float now)
    {
        if (now < Scenario.Heavensfall + 0.1f) return Cluster(StackForHeavensfall, Enum.GetValues<PartyRole>());
        if (now < Scenario.DalamudDive)
        {
            var secondSet = now >= Scenario.ThermionicBurstCasts[0] + Scenario.ThermionicBurstCastSeconds;
            var spots = new Vector2?[8];
            foreach (var role in Enum.GetValues<PartyRole>())
                spots[(int)role] = OpenerSpot(role, secondSet);
            return spots;
        }

        var result = new Vector2?[8];
        foreach (var group in Enum.GetValues<PartyRole>().GroupBy(role => OffOthersCircles(role, Spot(role, now), now)))
            Place(result, Cluster(group.Key, group));
        var holder = TankHoldingHer(now);
        if (ravenSpot is null && IsInCluster(OffOthersCircles(holder, Spot(holder, now), now)))
            result[(int)holder] = OffOthersCircles(holder, HoldingSpot(holder, now), now);
        return result;
    }

    private Vector2 Spot(PartyRole role, float now, bool afterWalk = false)
    {
        foreach (var walk in doomWalks)
            if (!afterWalk && Walker(walk, now) == role && now >= walk.From && now < walk.Until && StillDoomed(role, now)) return CleanseLaidAt(walk.Circle);
        if (dodges.TryGetValue(role, out var dodge) && now >= dodge.From && now < dodge.Until) return dodge.Spot;
        var alone = state.FireTargets[State.FireTakenAlone];
        if (role == alone && ((now >= Scenario.FireTethers[State.FireTakenAlone] && now < Fireball(State.FireTakenAlone) + After)
                              || (now >= FireballAloneAgainFrom && now < Fireball(2) + After)))
        {
            if (role == MainTank) return MainTankAcrossFromTheStack;
            foreach (var walk in doomWalks)
                if (Walker(walk, now) == role && walk.From >= FireballAloneAgainFrom - 3f && walk.From <= Fireball(2))
                    return nael + Vector2.Normalize(walk.Circle - nael + new Vector2(0.001f, 0f)) * FireOutRadius;
            return nael + Vector2.Normalize(nael - Cluster() + new Vector2(0.001f, 0f)) * FireOutRadius;
        }

        for (var i = 0; i < Scenario.ThunderMarks.Length; i++)
        {
            var holders = state.ThunderTargets[i];
            var index = holders.ToList().IndexOf(role);
            if (index < 0 || now < ThunderEarsFrom(i) || (i == EarsPastTheLoneFire && alone == MainTank && now < Fireball(State.FireTakenAlone) + After)) continue;
            if (now < ThunderSplash(i) + After) return Ear(i, index, now);
        }
        var q = Array.FindIndex(Scenario.QuoteMoves, moves => now >= moves[0] - 10f && now < moves[1] + After);
        if (q == 2)
        {
            if (now < Scenario.QuoteMoves[2][0] + After)
                return role == MainTank ? WithinReach(RavenSpreadSpot(role, nael, inward)) : RavenSpreadSpot(role, nael, inward);
            if (ravenSpot is { } raven) return raven;
        }
        if (ravenSpot is { } afterTheDive) return role == MainTank ? WithinReach(StackForTheFourthFire(afterTheDive)) : StackForTheFourthFire(afterTheDive);
        if (q >= 0)
        {
            var moves = Scenario.QuoteMoves[q];
            var next = now < moves[0] + After ? 0 : 1;
            var move = next == 0 ? state.Quotes[q].First : state.Quotes[q].Second;
            var at = moves[next];
            if (now >= at - StackLead)
            {
                if (move == NaelMove.IronChariot) return nael + inward * ChariotRadius;
                if (move == NaelMove.ThermionicBeam) return Cluster();
            }
        }
        foreach (var fire in new[] { 0, 2, 3 })
            if (now >= Fireball(fire) - StackLead && now < Fireball(fire) + After) return Cluster();
        return Cluster();
    }

    private Vector2 OffOthersCircles(PartyRole role, Vector2 spot, float now)
    {
        if (now > world.Events.Elapsed + 0.05f || world.Party.Get(role) is not { } member || !member.HasStatus(UcobConstants.StatusId.Doom)) return spot;
        var from = WhereItStands(role) ?? spot;
        foreach (var walk in doomWalks)
        {
            if (Walker(walk, now) == role || now < walk.From - 0.7f || now > walk.Until) continue;
            if (Vector2.Distance(spot, walk.Circle) <= State.CleanseRadius + 1f)
                return walk.Circle + Vector2.Normalize(spot - walk.Circle + new Vector2(0.001f, 0f)) * (State.CleanseRadius + 1.5f);
            if (DistanceToSegment(walk.Circle, from, spot) <= State.CleanseRadius + 1f)
                return walk.Circle + Vector2.Normalize(from - walk.Circle + new Vector2(0.001f, 0f)) * (State.CleanseRadius + 1.5f);
        }
        return spot;
    }

    private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var t = ab.LengthSquared() < 1e-6f ? 0f : Math.Clamp(Vector2.Dot(point - a, ab) / ab.LengthSquared(), 0f, 1f);
        return Vector2.Distance(point, a + ab * t);
    }

    private Vector2 Ear(int set, int holder, float now)
    {
        if (set == 0) return FirstThunderEar(nael, inward, state.ThunderTargets[0], holder);
        if (state.ThunderTargets[set][holder] == MainTank) return MainTankAcrossFromTheStack;
        var ear = FarEar(set, holder, now);
        if (WhereItStands(state.ThunderTargets[set][holder]) is not { } here) return ear;
        if (WalksIntoALivePuddle(here, ear, world.Events.Elapsed, AboutToLand)) return here;
        if (!state.ThunderTargets[set].Contains(MainTank)) return ear;
        var stillReached = MathF.Max(0f, ThunderSplash(set) - world.Events.Elapsed) * AiManager.SprintSpeed;
        return stillReached >= Vector2.Distance(here, ear) ? ear : FarthestFromEveryone(here, stillReached);
    }

    private Vector2 FarthestFromEveryone(Vector2 here, float reached)
    {
        var (mainTank, stack, now) = (MainTankAcrossFromTheStack, Cluster(), world.Events.Elapsed);
        return Enumerable.Range(0, 24).Select(i => here + Compass(15f * i) * reached).Append(here)
            .Where(spot => spot == here || livePuddles.All(p => p.Until <= now || DistanceToSegment(p.At, here, spot) > BesideNaelClearance))
            .MaxBy(spot => MathF.Min(Vector2.Distance(spot, mainTank), Vector2.Distance(spot, stack)));
    }

    private Vector2 FarEar(int set, int holder, float now)
    {
        var withTheMainTank = state.ThunderTargets[set].Contains(MainTank);
        if (fixedEars.TryGetValue((set, holder), out var known)
            && (!withTheMainTank || Vector2.Distance(known.Spot, MainTankAcrossFromTheStack) >= EarClearance)) return known.Spot;
        var away = Vector2.Normalize(nael - Cluster() + new Vector2(0.001f, 0f));
        var sign = FarEarDegrees[holder] < 0f ? -1f : 1f;
        var taken = fixedEars.Where(e => e.Key.Set == set).Select(e => e.Value.Spot).ToList();
        var avoid = new List<Vector2> { Cluster() };
        if (withTheMainTank) avoid.Add(MainTankAcrossFromTheStack);
        avoid.AddRange(livePuddles.Where(p => p.Until > now).Select(p => p.At));
        var ear = nael + Rotate(away, FarEarDegrees[holder]) * FarEarRadius;
        for (var degrees = MathF.Abs(FarEarDegrees[holder]); degrees <= 180f; degrees += 15f)
        {
            var candidate = nael + Rotate(away, sign * degrees) * FarEarRadius;
            if (avoid.All(a => Vector2.Distance(candidate, a) >= EarClearance) && taken.All(t => Vector2.Distance(candidate, t) >= 3f))
            {
                ear = candidate;
                break;
            }
        }
        fixedEars[(set, holder)] = (ear, ThunderSplash(set) + After);
        return ear;
    }

    private readonly Dictionary<(int Set, int Holder), (Vector2 Spot, float Until)> fixedEars = [];
    private readonly List<(Vector2 At, float Until)> livePuddles = [];

    protected virtual Vector2 StackForHeavensfall => PreHeavensfallStack;

    protected virtual Vector2 OpenerSpot(PartyRole role, bool secondSet)
    {
        var radius = secondSet && role == MainTank ? DiveRadius : SpreadRadius;
        return Bearing(SpreadDegrees[role] + (secondSet ? 0f : 22.5f)) * radius;
    }

    protected virtual Vector2 FirstThunderEar(Vector2 naelAt, Vector2 inward, IReadOnlyList<PartyRole> holders, int holder)
        => naelAt + Rotate(inward, holder == 0 ? -90f : 90f) * CloseEarRadius;

    protected virtual Vector2 RavenSpreadSpot(PartyRole role, Vector2 naelAt, Vector2 inward)
        => naelAt + Rotate(inward, ClockDegrees(role)) * ClockRadius;

    private static float ClockDegrees(PartyRole role) => role switch
    {
        MainTank => 180f, OffTank => 0f, RegenHealer => 45f, ShieldHealer => 315f,
        MeleeDpsA => 90f, MeleeDpsB => 270f, PhysRangedDps => 135f, _ => 225f,
    };

    protected Vector2 TowardTheStack => Vector2.Normalize(Cluster() - nael);

    private Vector2 Cluster() => DanceSpot(danceStep);

    private Vector2 DanceSpot(int step) => nael + Rotate(inward, DanceDegrees[step]) * danceRadius;

    private Vector2 StackForTheFourthFire(Vector2 raven) => nael + Vector2.Normalize(raven - nael) * StackRadius;

    private Vector2 WithinReach(Vector2 spot) => nael + Vector2.Normalize(spot - nael) * MathF.Min(HoldReach, Vector2.Distance(spot, nael));

    protected static Vector2 Rotate(Vector2 v, float degrees)
    {
        var r = degrees * MathF.PI / 180f;
        return new Vector2(v.X * MathF.Cos(r) - v.Y * MathF.Sin(r), v.X * MathF.Sin(r) + v.Y * MathF.Cos(r));
    }

    private static Vector2 Bearing(float degrees)
    {
        var r = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(r), MathF.Cos(r));
    }

    private static Vector2? Flat(System.Numerics.Vector3? at) => at is { } p ? new Vector2(p.X, p.Z) : null;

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

    protected AiManager ai = null!;
    private const float ArrivedWithin = 0.4f;
    private readonly Vector2?[] sentTo = new Vector2?[8];
    private readonly float[] arrivesAt = new float[8];

    private ISwapStep SendTo(Vector2?[] spots, float? at, int step, bool reactingToAPuddle = false)
    {
        Place(sentTo, spots);
        foreach (var role in Enum.GetValues<PartyRole>())
            if (spots[(int)role] is { } spot && world.Party.Get(role) is { } member)
                arrivesAt[(int)role] = world.Events.Elapsed + Vector2.Distance(Flat(member.Position)!.Value, spot) / AiManager.SprintSpeed;
        if (!reactingToAPuddle && !SomeoneIsWalkingToCleanse(world.Events.Elapsed)) return AiMove.Create(spots).NaturalOrder();
        ReactAtOnce(spots, at, step);
        return AiMove.Create(new Vector2?[8]).NaturalOrder();
    }

    private bool SomeoneIsWalkingToCleanse(float now) => doomWalks.Any(walk => now >= walk.From - 0.7f && now <= walk.Until);

    private void ReactAtOnce(Vector2?[] spots, float? at, int step)
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (spots[(int)role] is not { } spot || world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            var target = new Vector3(spot.X, 0f, spot.Y);
            (member as ISimPartyMember)?.UseSprint(Vector3.Distance(member.Position, target) / AiManager.SprintSpeed + 1f);
            ai.MoveNow(member, target, AiManager.SprintSpeed, at, line: step);
        }
    }

    private Vector2? WhereItStands(PartyRole role)
    {
        if (world.Party.Get(role) is not { } member) return null;
        var at = Flat(member.Position)!.Value;
        var botAtRest = world.Party.IsBotDriven(member) && member.IsAlive() && world.Events.Elapsed > arrivesAt[(int)role];
        return botAtRest && sentTo[(int)role] is { } spot && Vector2.Distance(at, spot) <= ArrivedWithin ? spot : at;
    }

    private sealed class CleanseWalk(PartyRole planned, Vector2 circle, float from, float until)
    {
        public PartyRole Role { get; set; } = planned;
        public bool Settled { get; set; }
        public Vector2 Circle => circle;
        public float From => from;
        public float Until => until;
    }
}
