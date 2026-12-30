using AsuMech.Scenarios.Legacy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Top.P6AlphaOmega;

public sealed class TopP6AlphaOmegaAi(TopP6AlphaOmegaAi.Layout layout) : IScenarioAi<TopP6AlphaOmegaState>
{
    public string Name => layout.Name;

    public enum ArrowTwoLane { Diagonal, BesideNorthSouthLine, BesideEastWestLine }

    public readonly record struct QuadrantSeat(PartyRole Role, int Sx, int Sz, ArrowTwoLane Lane);

    public sealed record Layout(
        string Name,
        float OpeningCornerBearing,
        Vector2 OffTankOpening,
        Vector2 OffTankBeforeCosmoArrowOne,
        float LeftTankFirstDiveTurn,
        float RightTankFirstDiveTurn,
        bool MainTankReturnsNorthAfterFirstDive,
        float OffTankTurnPastItsFirstDive,
        PartyRole[] WaveCannonOneClockwiseFromNorth,
        bool QuadrantPartnersSplitForWaveCannonTwo,
        QuadrantSeat[] ArrowTwoSeats,
        PartyRole[] MeteorsClockwiseFromNorth,
        QuadrantSeat[]? ArrowOneSeats = null,
        float OffTankBeforeSecondPuddles = 138f)
    {
        public static readonly Layout Naur = new(
            Name: "NAUR",
            OpeningCornerBearing: 225f,
            OffTankOpening: new Vector2(8.5f, 10.5f),
            OffTankBeforeCosmoArrowOne: new Vector2(11.2f, 10.6f),
            LeftTankFirstDiveTurn: 135f,
            RightTankFirstDiveTurn: 235f,
            MainTankReturnsNorthAfterFirstDive: true,
            OffTankTurnPastItsFirstDive: 20f,
            WaveCannonOneClockwiseFromNorth:
            [
                PartyRole.MainTank, PartyRole.PhysRangedDps, PartyRole.ShieldHealer, PartyRole.MeleeDpsB,
                PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.RegenHealer, PartyRole.CasterDps,
            ],
            QuadrantPartnersSplitForWaveCannonTwo: false,
            ArrowTwoSeats:
            [
                new(PartyRole.PhysRangedDps, 1, -1, ArrowTwoLane.Diagonal), new(PartyRole.MainTank, 1, -1, ArrowTwoLane.BesideNorthSouthLine),
                new(PartyRole.MeleeDpsB, 1, 1, ArrowTwoLane.Diagonal), new(PartyRole.ShieldHealer, 1, 1, ArrowTwoLane.BesideEastWestLine),
                new(PartyRole.MeleeDpsA, -1, 1, ArrowTwoLane.Diagonal), new(PartyRole.OffTank, -1, 1, ArrowTwoLane.BesideNorthSouthLine),
                new(PartyRole.CasterDps, -1, -1, ArrowTwoLane.Diagonal), new(PartyRole.RegenHealer, -1, -1, ArrowTwoLane.BesideEastWestLine),
            ],
            MeteorsClockwiseFromNorth:
            [
                PartyRole.PhysRangedDps, PartyRole.MainTank, PartyRole.ShieldHealer, PartyRole.MeleeDpsB,
                PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.RegenHealer, PartyRole.CasterDps,
            ]);

        public static readonly Layout Lpdu = new(
            Name: "LPDU",
            OpeningCornerBearing: 135f,
            OffTankOpening: new Vector2(12.2f, 12.2f),
            OffTankBeforeCosmoArrowOne: new Vector2(12.2f, 12.2f),
            LeftTankFirstDiveTurn: 180f,
            RightTankFirstDiveTurn: 270f,
            MainTankReturnsNorthAfterFirstDive: false,
            OffTankTurnPastItsFirstDive: -20f,
            WaveCannonOneClockwiseFromNorth:
            [
                PartyRole.MainTank, PartyRole.CasterDps, PartyRole.OffTank, PartyRole.MeleeDpsB,
                PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.RegenHealer, PartyRole.PhysRangedDps,
            ],
            QuadrantPartnersSplitForWaveCannonTwo: true,
            ArrowTwoSeats:
            [
                new(PartyRole.MainTank, -1, -1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.PhysRangedDps, -1, -1, ArrowTwoLane.BesideEastWestLine),
                new(PartyRole.OffTank, 1, -1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.CasterDps, 1, -1, ArrowTwoLane.BesideEastWestLine),
                new(PartyRole.RegenHealer, -1, 1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.MeleeDpsA, -1, 1, ArrowTwoLane.BesideEastWestLine),
                new(PartyRole.ShieldHealer, 1, 1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.MeleeDpsB, 1, 1, ArrowTwoLane.BesideEastWestLine),
            ],
            MeteorsClockwiseFromNorth:
            [
                PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer, PartyRole.MeleeDpsB,
                PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.RegenHealer, PartyRole.MainTank,
            ]);

        public static readonly Layout Kr = new(
            Name: TopKr.Name,
            OpeningCornerBearing: 225f,
            OffTankOpening: new Vector2(-15.5f, 0f),
            OffTankBeforeCosmoArrowOne: new Vector2(-15.5f, 0f),
            LeftTankFirstDiveTurn: 95f,
            RightTankFirstDiveTurn: 177f,
            MainTankReturnsNorthAfterFirstDive: true,
            OffTankTurnPastItsFirstDive: 20f,
            WaveCannonOneClockwiseFromNorth: Lpdu.MeteorsClockwiseFromNorth,
            QuadrantPartnersSplitForWaveCannonTwo: true,
            ArrowTwoSeats:
            [
                new(PartyRole.MainTank, -1, -1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.PhysRangedDps, -1, -1, ArrowTwoLane.BesideEastWestLine),
                new(PartyRole.CasterDps, 1, -1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.OffTank, 1, -1, ArrowTwoLane.BesideEastWestLine),
                new(PartyRole.ShieldHealer, 1, 1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.MeleeDpsB, 1, 1, ArrowTwoLane.BesideEastWestLine),
                new(PartyRole.MeleeDpsA, -1, 1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.RegenHealer, -1, 1, ArrowTwoLane.BesideEastWestLine),
            ],
            MeteorsClockwiseFromNorth: Lpdu.MeteorsClockwiseFromNorth,
            ArrowOneSeats:
            [
                new(PartyRole.MainTank, -1, -1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.OffTank, 1, -1, ArrowTwoLane.BesideEastWestLine),
                new(PartyRole.RegenHealer, -1, 1, ArrowTwoLane.BesideEastWestLine), new(PartyRole.ShieldHealer, -1, 1, ArrowTwoLane.BesideEastWestLine),
                new(PartyRole.MeleeDpsA, -1, 1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.MeleeDpsB, -1, 1, ArrowTwoLane.BesideNorthSouthLine),
                new(PartyRole.PhysRangedDps, -1, 1, ArrowTwoLane.BesideNorthSouthLine), new(PartyRole.CasterDps, -1, 1, ArrowTwoLane.BesideNorthSouthLine),
            ],
            OffTankBeforeSecondPuddles: 210f);
    }

    private static readonly float[] PuddleBearings = [0f, 0f, 0f, 23f, 55f, 88f];
    private static readonly float[] PuddleRadii = [0f, 5.5f, 15f, 17f, 16f, 15f];
    private const float ProteanRing = 11.5f;
    private const float ClockApproachRing = 8f;
    private const float DiveTankRing = 7f;
    private const float DivePartyRing = 12f;
    private const float MeteorFlareRing = 18f;
    private const float HealerStepInRing = 8f;
    private const float SecondHealerStepInRing = 7f;
    private const float ClumpRadius = 2.5f;
    private const float OnTheSpot = 0.5f;
    private const float PairGap = 0.6f;
    internal const float SplitBesideLine = 4f;
    internal const float SplitAlongLine = 12f;
    private const float SecondProteanRing = 8.5f;
    private const float SecondProteanOffDiagonal = 22.5f;

    private TopP6AlphaOmegaState state = null!;
    private Rng noise = null!;

    public void Run(TopP6AlphaOmegaState s, SimWorld simWorld)
    {
        state = s;
        noise = new Rng(state.BotSeed);
        Bind(simWorld, state.Practice);
        var firstInvuln = state.WaveCannonInvulns[0];
        var secondInvuln = state.WaveCannonInvulns[1];

        Section(P6Practice.CosmoMemory);
        OpenUnderAlphaOmega();

        Section(P6Practice.CosmoArrowOne);
        BaitAutosBeforeCosmoArrowOne();
        DodgeCosmoArrowOne(21.57f, state.Arrows[0].InFirst);
        BaitAutosAfterCosmoDiveOne();

        Section(P6Practice.UnlimitedWaveCannonOne);
        var afterFirstPuddles = RunPuddlesAlongTheWall(55.70f, state.Exaflares[0], 56.9f, ClockApproach);

        Section(P6Practice.UnlimitedWaveCannonOne, P6Practice.WaveCannonOne);
        LeaveTheLastPuddleForWaveCannonOne(afterFirstPuddles);

        Section(P6Practice.WaveCannonOne);
        TakeWaveCannonOne(afterFirstPuddles);
        BaitAutosAfterWildCharge(91.0f, 138f);

        Section(P6Practice.CosmoArrowTwo);
        DodgeCosmoArrowTwo(98.57f, state.Arrows[1].InFirst);
        Invuln(117.67f, secondInvuln);
        LineUpForWildCharge(118.8f, secondInvuln);
        BaitAutosAfterWildCharge(125.0f, layout.OffTankBeforeSecondPuddles);

        Section(P6Practice.UnlimitedWaveCannonTwo);
        var afterSecondPuddles = RunPuddlesAlongTheWall(132.37f, state.Exaflares[1], 133.4f, SecondDiveSpot);

        Section(P6Practice.UnlimitedWaveCannonTwo, P6Practice.CosmoDiveTwo);
        TakeCosmoDiveTwo(afterSecondPuddles);

        Section(P6Practice.CosmoDiveTwo);
        BaitAutosAfterCosmoDiveTwo(afterSecondPuddles);
        HealersDriftInAfterCosmoDiveTwo();

        Section(P6Practice.CosmoMeteor);
        HealersGatherForCosmoMeteor();
        TakeCosmoMeteor();
        ClumpUnderAlphaOmega(201.5f);

        StartPracticeHere();
    }

    private void OpenUnderAlphaOmega()
    {
        Go(0.5f, PartyRole.MainTank, new Vector2(0.5f, -7.5f));
        Go(0.5f, PartyRole.OffTank, layout.OffTankOpening);
        var (sx, sz) = OpeningCorner();
        var spread = SpreadAcross(NonTanks.Length);
        for (var i = 0; i < NonTanks.Length; i++)
            Go(0.5f, NonTanks[i], Diagonal(sx, sz, 7.5f, spread[i]));
    }

    private (int Sx, int Sz) OpeningCorner()
    {
        var towardsCorner = TopCompass.Point(1f, layout.OpeningCornerBearing);
        return (MathF.Sign(towardsCorner.X), MathF.Sign(towardsCorner.Y));
    }

    private void BaitAutosBeforeCosmoArrowOne() => Go(16.0f, PartyRole.OffTank, layout.OffTankBeforeCosmoArrowOne);

    private void DodgeCosmoArrowOne(float cast, bool inFirst)
    {
        PartyRole[] corner = [state.LeftDiveTank, .. NonTanks, state.RightDiveTank];
        var (sx, sz) = OpeningCorner();
        var spread = SpreadAcross(corner.Length, 0.14f);
        if (layout.ArrowOneSeats is null)
            for (var i = 0; i < corner.Length; i++)
                DodgeExasquaresInCorner(cast, inFirst, corner[i], sx, sz, spread[i]);
        else
            foreach (var seat in layout.ArrowOneSeats)
                DodgeExasquaresOffTheDiagonal(cast, inFirst, seat, stepsInAfterwards: TankSeats.Contains(seat.Role));

        var diveAt = cast + ArrowPulses[inFirst ? 5 : 4] + 1.3f;
        if (layout.ArrowOneSeats is not null)
            foreach (var role in NonTanks)
                Go(cast + ArrowPulses[inFirst ? 5 : 4] + 0.4f, role, Huddle(role, TopCompass.Point(DivePartyRing, layout.OpeningCornerBearing), 0.7f));
        Go(diveAt, state.LeftDiveTank, TopCompass.Point(DiveTankRing, FirstDiveTankBearing(state.LeftDiveTank)));
        Go(diveAt, state.RightDiveTank, TopCompass.Point(DiveTankRing, FirstDiveTankBearing(state.RightDiveTank)));
    }

    private float FirstDiveTankBearing(PartyRole tank)
        => layout.OpeningCornerBearing + (tank == state.LeftDiveTank ? layout.LeftTankFirstDiveTurn : layout.RightTankFirstDiveTurn);

    private void DodgeExasquaresInCorner(float cast, bool inFirst, PartyRole role, int sx, int sz, float spread)
    {
        if (inFirst)
        {
            Go(cast + 1.0f, role, Diagonal(sx, sz, 6.5f, spread));
            Go(cast + ArrowPulses[0] + 0.1f, role, Diagonal(sx, sz, 3.5f, spread));
            Go(cast + ArrowPulses[2] + 0.05f, role, Diagonal(sx, sz, 11.5f, spread));
            Go(cast + ArrowPulses[5] + 0.1f, role, Diagonal(sx, sz, 8.5f, spread));
            return;
        }
        Go(cast + 1.0f, role, Diagonal(sx, sz, 8.5f, spread));
        Go(cast + ArrowPulses[0] + 0.1f, role, Diagonal(sx, sz, 11.5f, spread));
        Go(cast + ArrowPulses[2] + 0.1f, role, Diagonal(sx, sz, 8.5f, spread));
        Go(cast + ArrowPulses[3] + 0.1f, role, Diagonal(sx, sz, 11.5f, spread));
        Go(cast + ArrowPulses[4] + 0.1f, role, Diagonal(sx, sz, 8.5f, spread));
    }

    private void BaitAutosAfterCosmoDiveOne()
    {
        var mainTankBearing = layout.MainTankReturnsNorthAfterFirstDive ? 0f : FirstDiveTankBearing(PartyRole.MainTank);
        Go(45.5f, PartyRole.MainTank, TopCompass.Point(6.5f, mainTankBearing));
        Go(45.5f, PartyRole.OffTank, TopCompass.Point(AutoBaitRing, FirstDiveTankBearing(PartyRole.OffTank) + layout.OffTankTurnPastItsFirstDive));
    }

    private float SecondDiveTankBearing(PartyRole tank, float partyBearing)
        => partyBearing + (tank == state.LeftDiveTank ? 135f : 235f);

    private float RunPuddlesAlongTheWall(float cast, ExaflareSweep sweep, float gatherAt, Func<PartyRole, Vector2> afterwards)
    {
        var free = 45f * (sweep.StartOctant - sweep.Turn);
        var turn = sweep.Turn;
        At(cast, () => SeeTheExaflaresComing(cast, sweep));
        foreach (var role in PerRole.All)
            Go(gatherAt + Stagger(1.8f), role, Huddle(role, Vector2.Zero, 0.6f));
        for (var wave = 1; wave <= PuddleWaves; wave++)
        {
            var dropped = PuddleDrop(cast, wave);
            At(dropped, () => SeeThePuddlesDrop(dropped + PuddleLands));
            if (wave == PuddleWaves) break;
            var spot = TopCompass.Point(PuddleRadii[wave], free + turn * PuddleBearings[wave]);
            var nextWave = wave + 1;
            Func<PartyRole, Vector2> then = nextWave < PuddleWaves
                ? role => Huddle(role, TopCompass.Point(PuddleRadii[nextWave], free + turn * PuddleBearings[nextWave]), 0.6f)
                : afterwards;
            var nextDrop = PuddleDrop(cast, wave + 1);
            var step = LookFirst(dropped + LookAfterDrop, PerRole.All, role => LooseHuddle(role, spot), role => Huddle(role, spot, 0.6f), nextDrop);
            LookAgain(dropped + LookAfterDrop + LookAgainAfter, PerRole.All, nextDrop, nextDrop + LookAfterDrop + MovePrompt, then, step);
        }
        return PuddleDrop(cast, PuddleWaves);
    }

    private static float PuddleDrop(float cast, int wave) => cast + FirstPuddle + PuddleEvery * (wave - 1);

    private Vector2 ClockApproach(PartyRole role) => TopCompass.Point(ClockApproachRing, ClockBearing(role));

    private float ClockBearing(PartyRole role) => 45f * Array.IndexOf(layout.WaveCannonOneClockwiseFromNorth, role);

    private Vector2 SecondDiveSpot(PartyRole role)
    {
        var partyBearing = SecondDivePartyBearing();
        if (TankSeats.Contains(role)) return TopCompass.Point(DiveTankRing, SecondDiveTankBearing(role, partyBearing));
        return Huddle(role, TopCompass.Point(DivePartyRing, partyBearing), 0.7f);
    }

    private void LeaveTheLastPuddleForWaveCannonOne(float lastPuddle)
    {
        var protean = lastPuddle + ProteanLineUp;
        var step = LookFirst(lastPuddle + LookAfterDrop, PerRole.All, ClockApproach, ClockApproach, protean);
        LookAgain(lastPuddle + LookAfterDrop + LookAgainAfter, PerRole.All, protean, protean + MovePrompt,
            role => TopCompass.Point(ProteanRing, ClockBearing(role)), step);
    }

    private void SeeTheExaflaresComing(float cast, ExaflareSweep sweep)
    {
        hazards.Clear();
        plannedWalks.Clear();
        stepGuides.Clear();
        for (var line = 0; line < ExaflareStarts.Length; line++)
            for (var blast = 0; blast < ExaflareBlasts; blast++)
                hazards.Add(new(TopCompass.Point(ExaflareFirstRadius - ExaflareStep * blast, 45f * sweep.Octant(line)), TopP6AlphaOmegaPuddleRun.ExaflareRadius,
                    cast + ExaflareStarts[line] + ExaflareFirstBlast + (blast == 0 ? 0f : ExaflareSecondBlast + ExaflareEvery * (blast - 1))));
    }

    private void SeeThePuddlesDrop(float lands)
    {
        foreach (var role in PerRole.All)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                hazards.Add(new(Live(role), TopP6AlphaOmegaPuddleRun.PuddleRadius, lands));
    }

    // A look-again corrects the walk its look-first started, so it shares that step's key.
    private readonly record struct StepKey(float At, int Line);

    private StepKey LookFirst(float time, IReadOnlyList<PartyRole> roles, Func<PartyRole, Vector2> guide, Func<PartyRole, Vector2> nominal, float arriveBy,
        [CallerLineNumber] int line = 0)
    {
        if (!Covered)
        {
            foreach (var role in roles) Go(time, role, nominal(role), line: line);
            return new StepKey(time, line);
        }
        world.Events.Add(time, () =>
        {
            foreach (var role in roles)
            {
                if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
                var spot = stepGuides[role] = guide(role);
                ChooseAndWalk(role, spot, arriveBy, time + LookAgainAfter + MovePrompt, spot, Hesitation(), time, line);
            }
        });
        return new StepKey(time, line);
    }

    private void LookAgain(float time, IReadOnlyList<PartyRole> roles, float arriveBy, float nextDeparts, Func<PartyRole, Vector2> then, StepKey step)
    {
        At(time, () =>
        {
            var now = world.Events.Elapsed;
            hazards.RemoveAll(h => h.Lands <= now);
            foreach (var role in roles)
            {
                if (world.Party.Get(role) is not { } member || !member.IsAlive() || !stepGuides.TryGetValue(role, out var guide)) continue;
                var planned = PlannedWalk(role, now);
                var current = ActualWalk(role, now);
                var afterwards = then(role);
                var reaction = ReactionTime();
                var plan = TopP6AlphaOmegaPuddleRun.Choose(current, now + reaction + MovePrompt, guide, arriveBy, nextDeparts, afterwards, hazards);
                var clear = TopP6AlphaOmegaPuddleRun.StaysClear(planned, nextDeparts, afterwards, hazards);
                var closer = Vector2.Distance(plan.Spot, guide) < Vector2.Distance(planned.To, guide) - 1f;
                if (clear && (!plan.Safe || !closer)) continue;
                WalkTo(role, plan.Spot, reaction + plan.Delay, current, now, step.At, step.Line);
            }
        });
    }

    private void ChooseAndWalk(PartyRole role, Vector2 guide, float arriveBy, float nextDeparts, Vector2 afterwards, float hesitation, float at, int line)
    {
        var now = world.Events.Elapsed;
        hazards.RemoveAll(h => h.Lands <= now);
        var current = ActualWalk(role, now);
        var plan = TopP6AlphaOmegaPuddleRun.Choose(current, now + MovePrompt, guide, arriveBy, nextDeparts, afterwards, hazards);
        var hesitant = TopP6AlphaOmegaPuddleRun.Choose(current, now + hesitation + MovePrompt, guide, arriveBy, nextDeparts, afterwards, hazards);
        if (hesitant.Safe && Vector2.Distance(hesitant.Spot, plan.Spot) <= 1f)
            plan = hesitant;
        else
            hesitation = 0f;
        WalkTo(role, plan.Spot, hesitation + plan.Delay, current, now, at, line);
    }

    private void WalkTo(PartyRole role, Vector2 spot, float after, TopP6AlphaOmegaPuddleRun.Walk current, float now, float at, int line)
    {
        var order = walkOrders[role] = walkOrders.GetValueOrDefault(role) + 1;
        var departs = now + after + MovePrompt;
        plannedWalks[role] = new TopP6AlphaOmegaPuddleRun.Walk(current.At(departs), departs, spot, AiManager.RunSpeed);
        world.Events.Add(after, () =>
        {
            if (walkOrders[role] == order) ai.Move(MovePrompt, () => AiMove.Single(role, spot), jitter: SpotJitter, at: at + MovePrompt, live: true, line: line);
        });
    }

    private TopP6AlphaOmegaPuddleRun.Walk PlannedWalk(PartyRole role, float now)
        => plannedWalks.TryGetValue(role, out var walk) && walk.Departs > now ? walk : ActualWalk(role, now);

    private TopP6AlphaOmegaPuddleRun.Walk ActualWalk(PartyRole role, float now)
    {
        var here = Live(role);
        if (plannedWalks.TryGetValue(role, out var walk) && walk.Departs <= now && Vector2.Distance(walk.At(now), here) < 1f)
            return new TopP6AlphaOmegaPuddleRun.Walk(here, now, walk.To, walk.Speed);
        return TopP6AlphaOmegaPuddleRun.Walk.Standing(here, AiManager.RunSpeed);
    }

    private float Hesitation()
        => noise.NextFloat(0f, 1f) < LongHesitationChance ? noise.NextFloat(0.25f, 0.6f) : noise.NextFloat(0f, 0.25f);

    private float ReactionTime() => noise.NextFloat(0f, 0.15f);

    private Vector2 LooseHuddle(PartyRole role, Vector2 centre)
        => centre + TopCompass.Point(noise.NextFloat(0.3f, 1.1f), Array.IndexOf(PerRole.All.ToArray(), role) * 45f + noise.NextFloat(-20f, 20f));

    private void TakeWaveCannonOne(float lastPuddle)
    {
        foreach (var role in PerRole.All)
            Go(lastPuddle + ProteanLineUp, role, TopCompass.Point(ProteanRing, ClockBearing(role)));
        Invuln(83.28f, state.WaveCannonInvulns[0]);
        LineUpForWildCharge(84.3f, state.WaveCannonInvulns[0]);
    }

    private float SecondDivePartyBearing()
    {
        var sweep = state.Exaflares[1];
        return 45f * (sweep.StartOctant - sweep.Turn) + sweep.Turn * 133f;
    }

    private void TakeCosmoDiveTwo(float lastPuddle)
    {
        var settled = lastPuddle + DiveSettled;
        var party = LookFirst(lastPuddle + 0.07f, NonTanks, SecondDiveSpot, SecondDiveSpot, settled);
        LookAgain(lastPuddle + 0.07f + LookAgainAfter, NonTanks, settled, settled + MovePrompt, SecondDiveSpot, party);
        var tanks = LookFirst(lastPuddle + 1.0f, TankSeats, SecondDiveSpot, SecondDiveSpot, settled);
        LookAgain(lastPuddle + 1.0f + LookAgainAfter, TankSeats, settled, settled + MovePrompt, SecondDiveSpot, tanks);
        WalkOnToTheSpotOnceTheyLand(settled, NonTanks, SecondDiveSpot, party);
        WalkOnToTheSpotOnceTheyLand(settled, TankSeats, SecondDiveSpot, tanks);
    }

    private void WalkOnToTheSpotOnceTheyLand(float time, IReadOnlyList<PartyRole> roles, Func<PartyRole, Vector2> spot, StepKey step)
        => At(time, () =>
        {
            var now = world.Events.Elapsed;
            foreach (var role in roles)
            {
                if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
                var destination = spot(role);
                if (Vector2.Distance(PlannedWalk(role, now).To, destination) > OnTheSpot)
                    WalkTo(role, destination, 0f, ActualWalk(role, now), now, step.At, step.Line);
            }
        });

    private void BaitAutosAfterCosmoDiveTwo(float lastPuddle)
    {
        var partyBearing = SecondDivePartyBearing();
        Go(159.3f, PartyRole.MainTank, TopCompass.Point(6.5f, partyBearing + 180f));
        Go(159.8f, PartyRole.OffTank, TopCompass.Point(AutoBaitRing, SecondDiveTankBearing(PartyRole.OffTank, partyBearing) + 20f));
    }

    private void HealersDriftInAfterCosmoDiveTwo()
    {
        var partyBearing = SecondDivePartyBearing();
        foreach (var healer in new[] { PartyRole.RegenHealer, PartyRole.ShieldHealer })
            Go(159.7f + Stagger(1.5f), healer, Huddle(healer, TopCompass.Point(HealerStepInRing, partyBearing), 0.7f));
    }

    private void HealersGatherForCosmoMeteor()
    {
        foreach (var healer in new[] { PartyRole.RegenHealer, PartyRole.ShieldHealer })
            Go(171.2f + Stagger(0.8f), healer, Huddle(healer, Vector2.Zero, 0.7f));
    }

    private void TakeCosmoMeteor()
    {
        foreach (var role in PerRole.All.Except([PartyRole.RegenHealer, PartyRole.ShieldHealer]))
            Go(173.0f + Stagger(1.2f), role, Huddle(role, Vector2.Zero, 0.7f));
        foreach (var role in PerRole.All)
            Go(177.8f + (role == PartyRole.CasterDps ? 0f : Stagger(0.5f)), role, MeteorSpot(role));
        Go(184.2f, state.MeteorMiddleHealer, MeteorSpot(state.MeteorMiddleHealer) * (5.6f / MeteorSpot(state.MeteorMiddleHealer).Length()));
        var otherHealer = state.MeteorMiddleHealer == PartyRole.RegenHealer ? PartyRole.ShieldHealer : PartyRole.RegenHealer;
        Go(190.8f, otherHealer, MeteorSpot(otherHealer) * (SecondHealerStepInRing / MeteorSpot(otherHealer).Length()));
        SplitFlaresFromStack(193.5f);
    }

    private static readonly Vector2[] MeteorSpotsClockwiseFromNorth =
    [
        new(0f, -15.5f), new(10f, -10f), new(14f, 0f), new(10f, 10f), new(0f, 14f), new(-10.5f, 10.5f), new(-12f, 0f), new(-10.5f, -10.5f),
    ];

    private Vector2 MeteorSpot(PartyRole role) => MeteorSpotsClockwiseFromNorth[Array.IndexOf(layout.MeteorsClockwiseFromNorth, role)];

    private void SplitFlaresFromStack(float time)
    {
        var flares = state.FlareTargets;
        var stackSouth = flares.Contains(PartyRole.PhysRangedDps);
        var stackBearing = stackSouth ? 180f : 0f;
        var stackSpot = TopCompass.Point(stackSouth ? 14.5f : 15f, stackBearing);
        var freeCardinals = new[] { 0f, 90f, 180f, 270f }.Where(c => c != stackBearing).ToList();
        var movingFlares = flares.Where(f => !(stackSouth && f == PartyRole.PhysRangedDps)).ToList();
        if (stackSouth) freeCardinals.Remove(0f);
        List<(PartyRole Role, float Cardinal)> chosen = [];
        At(time, () =>
        {
            chosen = NearestCardinals(movingFlares, freeCardinals);
            foreach (var (role, cardinal) in chosen)
                Go(0f, role, FlareSpot(cardinal), at: time + MovePrompt);
        });
        for (var look = LookEvery; look <= 3f + 0.01f; look += LookEvery)
            At(time + look, () => chosen = YieldToFlaresNotOurs(chosen, freeCardinals));
        foreach (var role in PerRole.All.Where(r => !flares.Contains(r) && r != PartyRole.PhysRangedDps))
            Go(time, role, Huddle(role, stackSpot, 0.8f));
    }

    private static Vector2 FlareSpot(float cardinal) => TopCompass.Point(MeteorFlareRing, cardinal);

    private List<(PartyRole Role, float Cardinal)> YieldToFlaresNotOurs(List<(PartyRole Role, float Cardinal)> chosen, IReadOnlyList<float> cardinals)
    {
        foreach (var (theirs, theirCardinal) in chosen.Where(flare => !Drives(flare.Role)).ToList())
        {
            var at = Live(theirs);
            var heading = cardinals.MinBy(cardinal => Vector2.Distance(at, FlareSpot(cardinal)));
            if (heading == theirCardinal || Vector2.Distance(at, FlareSpot(heading)) + YieldMargin >= Vector2.Distance(at, FlareSpot(theirCardinal))) continue;
            var ours = chosen.FindIndex(flare => flare.Cardinal == heading && Drives(flare.Role));
            if (ours < 0) continue;
            var bot = chosen[ours].Role;
            chosen[ours] = (bot, theirCardinal);
            chosen[chosen.FindIndex(flare => flare.Role == theirs)] = (theirs, heading);
            Go(0f, bot, FlareSpot(theirCardinal));
        }
        return chosen;
    }

    private List<(PartyRole Role, float Cardinal)> NearestCardinals(IReadOnlyList<PartyRole> flares, IReadOnlyList<float> cardinals)
    {
        var best = new List<(PartyRole, float)>();
        var bestCost = float.MaxValue;
        foreach (var order in Permutations(cardinals.ToList()))
        {
            var cost = 0f;
            var pairs = new List<(PartyRole, float)>();
            for (var i = 0; i < flares.Count && i < order.Count; i++)
            {
                cost += Vector2.Distance(Live(flares[i]), FlareSpot(order[i]));
                pairs.Add((flares[i], order[i]));
            }
            if (cost >= bestCost) continue;
            bestCost = cost;
            best = pairs;
        }
        return best;
    }

    private static IEnumerable<List<float>> Permutations(List<float> items)
    {
        if (items.Count <= 1)
        {
            yield return items;
            yield break;
        }
        for (var i = 0; i < items.Count; i++)
        {
            var rest = items.Where((_, j) => j != i).ToList();
            foreach (var tail in Permutations(rest))
                yield return [items[i], .. tail];
        }
    }

    private void ClumpUnderAlphaOmega(float time)
    {
        foreach (var role in PerRole.All)
            Go(time + Stagger(2.5f), role, Huddle(role, Vector2.Zero, ClumpRadius));
    }

    private static float[] SpreadAcross(int count, float step = 0.4f)
        => Enumerable.Range(0, count).Select(i => (i - (count - 1) / 2f) * step).ToArray();

    private SimWorld world = null!;
    private AiManager ai = null!;

    private P6Practice practice;
    private float practiceStart;
    private P6Practice[] sections = [];
    private readonly Dictionary<PartyRole, (float Time, Vector2 Spot)> startSpots = new();

    private void Bind(SimWorld simWorld, P6Practice practiced = P6Practice.WholePhase)
    {
        world = simWorld;
        ai = new AiManager(world);
        practice = practiced;
        practiceStart = TopP6AlphaOmegaPractice.Of(practiced).Start;
        sections = [practiced];
        startSpots.Clear();
        if (practiceStart > 0f) world.Events.Add(practiceStart, PlaceBotsForPractice);
    }

    private void Section(params P6Practice[] mechanics) => sections = mechanics;

    private bool Covered => practice == P6Practice.WholePhase || sections.Contains(practice);

    private void StartPracticeHere() => sections = [practice];

    private void PlaceBotsForPractice()
    {
        foreach (var (role, (_, spot)) in startSpots)
            if (world.Party.Get(role) is SimPartyNpc bot && bot.IsAlive())
                bot.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), bot.Rotation));
    }

    private void At(float time, Action action)
    {
        if (Covered) world.Events.Add(time, action);
    }

    private void Invuln(float time, PartyRole tank)
    {
        if (Covered) world.Events.Add(time, () => { if (world.Party.Get(tank) is { } member && InvulnsHere(member)) DamageSolver.GiveBotInvuln(member, 10f); });
    }

    private static readonly PartyRole[] TankSeats = [PartyRole.MainTank, PartyRole.OffTank];
    private static readonly PartyRole[] NonTanks =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    internal static readonly float[] ArrowPulses = [7.97f, 10.06f, 12.07f, 14.07f, 16.08f, 18.08f, 20.09f, 22.10f];
    private const int PuddleWaves = 6;
    private const float FirstPuddle = 10.033f;
    private const float PuddleEvery = 2.005f;
    private const float PuddleLands = 2.987f;
    private const float LookAfterDrop = 0.05f;
    private const float LookAgainAfter = 1f;
    private const float MovePrompt = 0.3f;
    private const float SpotJitter = 0.15f;
    private const float LongHesitationChance = 0.15f;
    private const float ProteanLineUp = 3.1f;
    private const float DiveSettled = 3f;
    private static readonly float[] ExaflareStarts = [0f, 1.025f, 2.005f, 3.03f];
    private const int ExaflareBlasts = 7;
    private const float ExaflareFirstRadius = 24f;
    private const float ExaflareStep = 8f;
    private const float ExaflareFirstBlast = 11.995f;
    private const float ExaflareSecondBlast = 1.114f;
    private const float ExaflareEvery = 0.998f;
    private readonly List<TopP6AlphaOmegaPuddleRun.Hazard> hazards = [];
    private readonly Dictionary<PartyRole, TopP6AlphaOmegaPuddleRun.Walk> plannedWalks = new();
    private readonly Dictionary<PartyRole, int> walkOrders = new();
    private readonly Dictionary<PartyRole, Vector2> stepGuides = new();
    private const float AutoBaitRing = 15.5f;
    private const float LookEvery = 0.6f;
    private const float YieldMargin = 1.5f;

    private static PartyRole OtherTank(PartyRole tank) => tank == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;

    private void LineUpForWildCharge(float time, PartyRole invulning)
    {
        Go(time, invulning, new Vector2(0f, 5.4f));
        Go(time, OtherTank(invulning), new Vector2(0f, 7.0f));
        var slots = new[] { new Vector2(0f, 9.3f), new Vector2(0.4f, 9.8f), new Vector2(-0.4f, 10.0f), new Vector2(0f, 10.5f), new Vector2(0.4f, 10.9f), new Vector2(-0.4f, 11.2f) };
        var i = 0;
        foreach (var role in NonTanks)
            Go(time, role, slots[i++]);
    }

    private void BaitAutosAfterWildCharge(float time, float offTankBearing)
    {
        Go(time, PartyRole.MainTank, new Vector2(0f, -6.5f));
        Go(time + 0.5f, PartyRole.OffTank, TopCompass.Point(AutoBaitRing, offTankBearing));
    }

    private void DodgeCosmoArrowTwo(float cast, bool inFirst)
    {
        foreach (var (role, sx, sz, lane) in layout.ArrowTwoSeats)
        {
            var besideNorthSouthLine = lane == ArrowTwoLane.BesideNorthSouthLine;
            if (lane == ArrowTwoLane.Diagonal) DodgeExasquaresAlongTheDiagonal(cast, inFirst, role, sx, sz);
            else if (!layout.QuadrantPartnersSplitForWaveCannonTwo) DodgeExasquaresOutToTheCardinal(cast, inFirst, role, sx, sz, besideNorthSouthLine);
            else DodgeExasquaresOffTheDiagonal(cast, inFirst, new(role, sx, sz, lane));
        }
    }

    private void DodgeExasquaresOffTheDiagonal(float cast, bool inFirst, QuadrantSeat seat, bool stepsInAfterwards = true)
    {
        var besideNorthSouthLine = seat.Lane == ArrowTwoLane.BesideNorthSouthLine;
        if (inFirst) DodgeCrossFirstThenSplitFromPartner(cast, seat.Role, seat.Sx, seat.Sz, besideNorthSouthLine, stepsInAfterwards);
        else DodgePinwheelFirstThenSplitFromPartner(cast, seat.Role, seat.Sx, seat.Sz, besideNorthSouthLine, stepsInAfterwards);
    }

    private void DodgeExasquaresAlongTheDiagonal(float cast, bool inFirst, PartyRole role, int sx, int sz)
    {
        var proteanOne = cast + 17.14f;
        if (inFirst)
        {
            Go(cast + 1.0f, role, Diagonal(sx, sz, 6.5f, 0f));
            Go(cast + ArrowPulses[0] + 0.1f, role, Diagonal(sx, sz, 3.5f, 0f));
            Go(cast + ArrowPulses[2] + 0.05f, role, Diagonal(sx, sz, 11.5f, 0f));
            Go(cast + ArrowPulses[5] + 0.1f, role, Diagonal(sx, sz, 8.5f, 0f));
            return;
        }
        Go(cast + 1.0f, role, Diagonal(sx, sz, 8.5f, 0f));
        Go(cast + ArrowPulses[0] + 0.1f, role, Diagonal(sx, sz, 11.5f, 0f));
        Go(cast + ArrowPulses[2] + 0.1f, role, Diagonal(sx, sz, 8.5f, 0f));
        Go(cast + ArrowPulses[3] + 0.1f, role, Diagonal(sx, sz, 11f, 0f));
        Go(proteanOne + 0.05f, role, Diagonal(sx, sz, 8f, 0f));
    }

    private void DodgeExasquaresOutToTheCardinal(float cast, bool inFirst, PartyRole role, int sx, int sz, bool besideNorthSouthLine)
    {
        var proteanOne = cast + 17.14f;
        var cardinal = besideNorthSouthLine ? (sz < 0 ? 0f : 180f) : (sx > 0 ? 90f : 270f);
        if (inFirst)
        {
            Go(cast + 1.0f, role, SplitSpot(sx, sz, besideNorthSouthLine, 6.5f, 7f));
            Go(cast + ArrowPulses[0] + 0.1f, role, Diagonal(sx, sz, 3.5f, 0f));
            Go(cast + ArrowPulses[2] + 0.05f, role, SplitSpot(sx, sz, besideNorthSouthLine, 6f, 12f));
            Go(cast + ArrowPulses[4] + 0.1f, role, TopCompass.Point(13.5f, cardinal));
            Go(cast + ArrowPulses[5] + 0.1f, role, TopCompass.Point(8.5f, cardinal));
            return;
        }
        Go(cast + 1.0f, role, SplitSpot(sx, sz, besideNorthSouthLine, 7f, 8f));
        Go(cast + ArrowPulses[0] + 0.1f, role, Diagonal(sx, sz, 11.5f, 0f));
        Go(cast + ArrowPulses[2] + 0.1f, role, SplitSpot(sx, sz, besideNorthSouthLine, 5.5f, 9f));
        Go(cast + ArrowPulses[3] + 0.1f, role, TopCompass.Point(12f, cardinal));
        Go(proteanOne + 0.05f, role, TopCompass.Point(8f, cardinal));
    }

    private void DodgeCrossFirstThenSplitFromPartner(float cast, PartyRole role, int sx, int sz, bool besideNorthSouthLine, bool stepsInAfterwards)
    {
        var gap = GapFromPartner(sx, sz, besideNorthSouthLine);
        Go(cast + 1.0f, role, Diagonal(sx, sz, 6.5f, gap));
        Go(cast + ArrowPulses[0] + 0.1f, role, Diagonal(sx, sz, 3.5f, gap * 0.5f));
        Go(cast + ArrowPulses[2] + 0.05f, role, SplitSpot(sx, sz, besideNorthSouthLine, 6.5f, SplitAlongLine));
        Go(cast + ArrowPulses[4] + 0.1f, role, SplitSpot(sx, sz, besideNorthSouthLine, SplitBesideLine, SplitAlongLine));
        if (stepsInAfterwards)
            Go(cast + ArrowPulses[5] + 0.1f, role, SecondProteanSpot(sx, sz, besideNorthSouthLine));
    }

    private void DodgePinwheelFirstThenSplitFromPartner(float cast, PartyRole role, int sx, int sz, bool besideNorthSouthLine, bool stepsInAfterwards)
    {
        var proteanOne = cast + 17.14f;
        var gap = GapFromPartner(sx, sz, besideNorthSouthLine);
        Go(cast + 1.0f, role, Diagonal(sx, sz, 8.5f, gap));
        Go(cast + ArrowPulses[0] + 0.1f, role, Diagonal(sx, sz, 11.5f, gap));
        Go(cast + ArrowPulses[2] + 0.1f, role, SplitSpot(sx, sz, besideNorthSouthLine, 6f, 9f));
        Go(cast + ArrowPulses[3] + 0.1f, role, SplitSpot(sx, sz, besideNorthSouthLine, SplitBesideLine, SplitAlongLine));
        if (stepsInAfterwards)
            Go(proteanOne + 0.05f, role, SecondProteanSpot(sx, sz, besideNorthSouthLine));
    }

    internal static float GapFromPartner(int sx, int sz, bool besideNorthSouthLine)
        => (besideNorthSouthLine ? -1 : 1) * sx * sz * PairGap;

    internal static Vector2 SplitSpot(int sx, int sz, bool besideNorthSouthLine, float besideLine, float alongLine)
        => besideNorthSouthLine ? new Vector2(sx * besideLine, sz * alongLine) : new Vector2(sx * alongLine, sz * besideLine);

    internal static Vector2 SecondProteanSpot(int sx, int sz, bool besideNorthSouthLine)
    {
        var diagonal = TopCompass.Bearing(new Vector2(sx, sz));
        var towardsNorthSouthLine = sx * sz * SecondProteanOffDiagonal;
        return TopCompass.Point(SecondProteanRing, diagonal + (besideNorthSouthLine ? towardsNorthSouthLine : -towardsNorthSouthLine));
    }

    internal static Vector2 Diagonal(int sx, int sz, float a, float spread)
        => new(sx * a + spread * sz / MathF.Sqrt(2f), sz * a - spread * sx / MathF.Sqrt(2f));

    private static Vector2 Huddle(PartyRole role, Vector2 centre, float radius)
    {
        var index = Array.IndexOf(PerRole.All.ToArray(), role);
        return centre + TopCompass.Point(radius, index * 45f);
    }

    private void Go(float time, PartyRole role, Vector2 spot, float jitter = 0.15f, float? at = null, [CallerLineNumber] int line = 0)
    {
        if (Covered) ai.Move(time + MovePrompt, () => AiMove.Single(role, spot), jitter: jitter, at: at, live: at != null, line: line);
        else if (time < practiceStart && (!startSpots.TryGetValue(role, out var known) || time >= known.Time)) startSpots[role] = (time, spot);
    }

    private float Stagger(float spread) => noise.NextFloat(0f, spread);

    private bool Drives(PartyRole role)
        => world.Party.Get(role) is { } member && world.Party.IsBotDriven(member);

    private Vector2 Live(PartyRole role)
        => world.Party.Get(role) is { } member ? new Vector2(member.Position.X, member.Position.Z) : Vector2.Zero;

    private bool InvulnsHere(SimCharacter tank)
        => tank is not SimNetworkPuppet && (world.Party.IsBotDriven(tank) || !PerRole.SeatsActive);
}
