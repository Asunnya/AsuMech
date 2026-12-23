using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Dsr.DsrConstants;

namespace AsuMech.Scenarios.Dsr.P2Thordan;

public sealed class DsrP2ThordanAi(DsrStrat strat = DsrStrat.Naur) : IScenarioAi<DsrP2ThordanState>, IDsrStrat
{
    public string Name => strat switch
    {
        DsrStrat.Oce => "OCE (PF)",
        DsrStrat.Lpdu => "LPDU (PF)",
        _ => "NAUR (PF)",
    };

    public DsrWaymarks Waymarks => DsrWaymarks.For(strat);

    private bool Lpdu => strat == DsrStrat.Lpdu;

    private const float WardMercyDodgeDegrees = 55f;
    private const float OuterRingDodgeDegrees = 32f;
    private const float HeavyImpactRingWidth = 6f;
    private const float MinSpreadDistanceFromGuerrique = 6.5f;
    private const float TankSpreadRadius = 11.8f;
    private const float HealerInsideTankRadius = 13f;
    private const float FarSupportRadius = 14.4f;
    private const float MercyBaitRadius = 3f;
    private const float MercyBaitSpacing = 0.4f;
    private const float AfterMercyRadius = 5f;
    private const float DpsSpreadRadius = 19.5f;
    private const float DpsSpreadDegrees = 16f;
    private const float WallRadius = 20f;
    private const float StackRadius = 19.5f;
    private const float TankTetherStartRadius = 11.5f;
    private const float TankBesideThordanDegrees = 17f;
    private const float AfterLightningStorm = 45.60f;
    private static readonly float[] HeavyImpactWaves = [45.36f, 47.28f, 49.14f, 51.02f, 52.89f];
    private static readonly float[] StackerOffsetDegrees = [-1.5f, 0f, 1.5f];
    private const float PlungeGroupRadius = 20f;
    private const float PlungeGroupOffsetDegrees = 12f;
    private const float BrightsphereDodgeDegrees = 32f;
    private const float MeteorPairOffset = 0.7f;
    private const float MeteorSweepRadius = 19f;
    private const float MeteorSweepDegrees = 130f;
    private const float EvenPaceToTheOppositeCardinal = 0.68f;
    private const float OneMoreSweepStep = 7f / 6f;
    private const float KnockbackRideRadius = 2.3f;
    private const float InnerTowerStandRadius = 4.5f;
    private const float OuterSecondTowerStandRadius = 19.5f;
    private static readonly float[] HolyCometDrops = [136.97f, 138.40f, 139.83f, 141.25f, 142.67f, 144.10f, 145.53f];
    private static readonly Vector2 BroadSwingThordan = new(0f, -9f);
    private const float BroadSwingDodgeDistance = 4f;
    private const float BehindThordanDistance = 2.5f;
    private const float TetherGrabDistance = 1.5f;
    private const float LpduTetherGrabDistance = 4.5f;
    private const float LpduTankWaitBearing = 95f;
    private const float LpduTankWaitRadius = 6.3f;

    private DsrP2ThordanState state = null!;
    private SimWorld world = null!;

    public void Run(DsrP2ThordanState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => AiMove.Create(MainTankNorthPartyStacksSouth()).NaturalOrder());
        ai.Move(14.0f, () => AiMove.Create(SplitEastAndWestOutOfTheMercyCones()).NaturalOrder(), jitter: 0.05f);
        ai.Move(16.2f, () => AiMove.Create(Only(PartyRole.MainTank, MainTankNorthPartySouth[0])).NaturalOrder());

        ai.Move(37.4f, () => AiMove.Create(LightPartiesSpreadOnSafeLine()).NaturalOrder(), jitter: 0f);
        if (Lpdu) LightPartiesWalkInOnTheSafeLineThenRotate(ai);
        else StepThroughTheRingsFromTheSpread(ai);

        ai.Move(53.0f, () => AiMove.Create(TanksUnderKnightsDefamationsOutStackUnderThordan()).NaturalOrder(), sprint: true);
        ai.Move(56.95f, () => AiMove.Create(TanksStepIntoTheirTethers()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(Lpdu ? 57.3f : 57.7f, () => AiMove.Create(TanksCrossTethersToThordan()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(62.0f, () => AiMove.Create(SoakTowers()).NaturalOrder(), jitter: 0.1f);
        ai.Move(68.05f, () => AiMove.Create(TanksSouthPartyNorthOfThordan()).NaturalOrder());

        ai.Move(106.47f, () => AiMove.Create(PlungeGroupsOnTheWall(PlungeGroupOffsetDegrees)).NaturalOrder(), jitter: 0f);
        world.Events.Add(114.07f, FaceAwayFromBothGazes);
        ai.Move(state.LateBrightsphereDodge ? 118.64f : 117.39f, () => AiMove.Create(PlungeGroupsOnTheWall(BrightsphereDodgeDegrees)).NaturalOrder(), jitter: 0f);

        ai.Move(120.77f, () => AiMove.Create(MeteorPairsOnCardinals()).NaturalOrder(), jitter: 0f);
        ai.Move(132.57f, () => AiMove.Create(SoakFirstSanctityTowers()).NaturalOrder(), jitter: 0f);
        ai.Move(136.67f, () => AiMove.Create(WaitForSecondSanctityTowers()).NaturalOrder(), jitter: 0f);
        ai.Move(138.87f, () => AiMove.Create(WalkInPastTheFadedIceToRideTheKnockback()).NaturalOrder(), jitter: 0f);
        for (var step = 1; step < HolyCometDrops.Length; step++)
        {
            var fraction = (float)step / (HolyCometDrops.Length - 1);
            ai.Move(HolyCometDrops[step - 1] + 0.05f, () => AiMove.Create(MeteorsSweepClockwise(fraction)).NaturalOrder(), jitter: 0f, sprint: true);
        }
        if (Lpdu) ai.Move(HolyCometDrops[^1] + 0.05f, () => AiMove.Create(MeteorsSweepClockwise(OneMoreSweepStep)).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(HolyCometDrops[^1] + (Lpdu ? 1.5f : 0.05f), () => AiMove.Create(MeteorsFollowTheWallToTheOppositeCardinal()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(148.47f, () => AiMove.Create(MeteorsToSecondTowers()).NaturalOrder(), jitter: 0f);

        ai.Move(150.67f, () => AiMove.Create(StackSouthOfUltimateEndThordan()).NaturalOrder());
        MoveLive(ai, 177.42f, () => StackBehindThordan(0), sprint: true);
        MoveLive(ai, 181.12f, () => DodgeIntoFirstBroadSwing(0));
        MoveLive(ai, 185.82f, () => StackBehindThordan(1), sprint: true);
        MoveLive(ai, 189.52f, () => DodgeIntoFirstBroadSwing(1));
    }

    private void StepThroughTheRingsFromTheSpread(AiManager ai)
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            var wave = HeavyImpactWave(SpreadSpot(role));
            if (wave == HeavyImpactWaves.Length - 1) continue;
            var stepIn = MathF.Max(HeavyImpactWaves[wave - 1] + 0.05f, AfterLightningStorm);
            ai.Move(stepIn, () => AiMove.Create(Only(role, StepIntoFiredRing(role, wave))).NaturalOrder(), jitter: 0f, sprint: true);
        }
        ai.Move(AfterLightningStorm, () => AiMove.Create(FarSupportsMoveUpTowardsTheirPartner()).NaturalOrder(), jitter: 0f);
        MoveLive(ai, 50.18f, () => DodgeWardMercy(), sprint: true);
        ai.Move(52.05f, () => AiMove.Create(LeaveOuterRing()).NaturalOrder(), jitter: 0f, sprint: true);
    }

    private void LightPartiesWalkInOnTheSafeLineThenRotate(AiManager ai)
    {
        ai.Move(AfterLightningStorm, () => AiMove.Create(WaitOutsideTheSecondRing()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(HeavyImpactWaves[1] + 0.05f, () => AiMove.Create(BaitMercyOnTheSafeLine()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(50.25f, () => AiMove.Create(RotateClockwiseOutOfTheMercyCones()).NaturalOrder(), jitter: 0f, sprint: true);
    }

    private void MoveLive(AiManager ai, float at, Func<Vector2?[]> spots, bool sprint = false, [System.Runtime.CompilerServices.CallerFilePath] string file = "", [System.Runtime.CompilerServices.CallerLineNumber] int line = 0) =>
        ai.Move(at, () => state.LivePlan.Decide(at, () => AiMove.Create(spots()).NaturalOrder(), sprint), jitter: 0f, sprint: sprint, file: file, line: line);

    private Vector2 MercyBaitSpot(PartyRole role, float rotated, float radius) =>
        Flat(AtBearing(state.SpreadSideBearing(role) + rotated, radius + MercyBaitSpacing * ((int)role / 2)));

    private Vector2?[] BaitMercyOnTheSafeLine() =>
        Enum.GetValues<PartyRole>().Select(role => (Vector2?)MercyBaitSpot(role, 0f, MercyBaitRadius)).ToArray();

    private Vector2?[] RotateClockwiseOutOfTheMercyCones() =>
        Enum.GetValues<PartyRole>().Select(role => (Vector2?)MercyBaitSpot(role, WardMercyDodgeDegrees, AfterMercyRadius)).ToArray();

    private Vector2?[] WaitOutsideTheSecondRing() =>
        Enum.GetValues<PartyRole>().Select(role =>
        {
            var spread = SpreadSpot(role);
            var bait = MercyBaitSpot(role, 0f, MercyBaitRadius);
            if (Vector2.Distance(spread, Guerrique) < 2f * HeavyImpactRingWidth) return (Vector2?)bait;
            var spot = spread;
            var step = Vector2.Normalize(bait - spread) * 0.5f;
            while (Vector2.Distance(spot + step, Guerrique) > 2f * HeavyImpactRingWidth + 1f && Vector2.Distance(spot, bait) > 1f) spot += step;
            return spot;
        }).ToArray();

    private static Vector2 Tangential(float bearing, float offset)
    {
        var right = Flat(AtBearing(bearing + 90f, 1f));
        return right * offset;
    }

    private Vector2?[] PlungeGroupsOnTheWall(float offsetDegrees)
    {
        var spots = new Vector2?[8];
        var sign = state.SanctitySign;
        var away = strat == DsrStrat.Naur ? state.AwayGroup : LightPartyOneAwaySwappingByRole(state.FirstPlungeTarget, state.SecondPlungeTarget);
        PlaceGroup(spots, away, state.DarkKnightBearing + 180f + sign * offsetDegrees);
        PlaceGroup(spots, Enum.GetValues<PartyRole>().Except(away).ToList(), state.DarkKnightBearing + sign * offsetDegrees);
        return spots;
    }

    public static IReadOnlyList<PartyRole> LightPartyOneAwaySwappingByRole(PartyRole oneSword, PartyRole twoSwords)
    {
        var away = DsrP2ThordanState.LightPartyOne.ToHashSet();
        if (away.Add(oneSword)) away.Remove(DsrP2ThordanState.Partner(oneSword));
        if (away.Remove(twoSwords)) away.Add(DsrP2ThordanState.Partner(twoSwords));
        return away.Order().ToList();
    }

    private static void PlaceGroup(Vector2?[] spots, IReadOnlyList<PartyRole> group, float bearing)
    {
        float[] offsets = [-1.2f, -0.4f, 0.4f, 1.2f];
        for (var i = 0; i < group.Count; i++)
            spots[(int)group[i]] = Flat(AtBearing(bearing, PlungeGroupRadius)) + Tangential(bearing, offsets[i % offsets.Length]);
    }

    private void FaceAwayFromBothGazes()
    {
        var sources = new[] { Flat(state.SanctityThordanSpot), Flat(state.EyeSpot) };
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (world.Party.Get(role) is not { } member || !world.Party.IsBotDriven(member)) continue;
            var at = Flat(member.Position);
            var bestFacing = 0f;
            var bestMargin = -1f;
            for (var degrees = 0f; degrees < 360f; degrees += 5f)
            {
                var facing = degrees * MathF.PI / 180f;
                var forward = new Vector2(MathF.Sin(facing), MathF.Cos(facing));
                var margin = sources.Min(source => MathF.Acos(Math.Clamp(Vector2.Dot(forward, Vector2.Normalize(source - at)), -1f, 1f)));
                if (margin <= bestMargin) continue;
                bestMargin = margin;
                bestFacing = facing;
            }
            member.TurnTo(bestFacing);
        }
    }

    private Vector2?[] MeteorPairsOnCardinals()
    {
        var cardinals = state.MeteorCardinals();
        return Enum.GetValues<PartyRole>().Select(role =>
        {
            var bearing = cardinals[role];
            var side = DsrP2ThordanState.IsSupport(role) ? -MeteorPairOffset : MeteorPairOffset;
            return (Vector2?)(Flat(AtBearing(bearing, DsrP2ThordanState.MeteorPairRadius)) + Tangential(bearing, side));
        }).ToArray();
    }

    private Vector2?[] SoakFirstSanctityTowers() =>
        state.FirstTowerSoaks().OrderBy(kv => kv.Key).Select(kv => (Vector2?)Flat(AtBearing(kv.Value.Bearing, kv.Value.Radius >= DsrP2ThordanState.OuterTowerRadius ? kv.Value.Radius : InnerTowerStandRadius))).ToArray();

    private Vector2?[] WaitForSecondSanctityTowers()
    {
        var spots = new Vector2?[8];
        var soaks = state.FirstTowerSoaks();
        var cardinals = state.MeteorCardinals();
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (state.MeteorTargets.Contains(role)) continue;
            if (state.IsMeteorRole(role))
                spots[(int)role] = Flat(AtBearing(state.SecondTowerBearing(role), DsrP2ThordanState.OuterTowerRadius));
            else if (soaks[role].Radius >= DsrP2ThordanState.OuterTowerRadius)
                spots[(int)role] = Flat(AtBearing(cardinals[role], DsrP2ThordanState.OuterTowerRadius));
            else
                spots[(int)role] = Flat(AtBearing(state.SecondTowerBearing(role), KnockbackRideRadius));
        }
        return spots;
    }

    private Vector2?[] WalkInPastTheFadedIceToRideTheKnockback()
    {
        var spots = new Vector2?[8];
        var soaks = state.FirstTowerSoaks();
        foreach (var role in Enum.GetValues<PartyRole>().Where(r => !state.IsMeteorRole(r)))
            spots[(int)role] = soaks[role].Radius >= DsrP2ThordanState.OuterTowerRadius
                ? Flat(AtBearing(state.SecondTowerBearing(role), OuterSecondTowerStandRadius))
                : Flat(AtBearing(state.SecondTowerBearing(role), KnockbackRideRadius));
        return spots;
    }

    private Vector2?[] MeteorsSweepClockwise(float fraction)
    {
        var spots = new Vector2?[8];
        var cardinals = state.MeteorCardinals();
        var towers = state.FirstTowerSoaks();
        foreach (var role in state.MeteorTargets)
        {
            var cardinal = cardinals[role];
            var start = cardinal + (DsrP2ThordanState.Normalize(towers[role].Bearing - cardinal + 180f) - 180f);
            var end = Lpdu ? start + (cardinal + 180f - start) * EvenPaceToTheOppositeCardinal : cardinal + MeteorSweepDegrees;
            spots[(int)role] = Flat(AtBearing(start + (end - start) * fraction, MeteorSweepRadius));
        }
        return spots;
    }

    private Vector2?[] MeteorsFollowTheWallToTheOppositeCardinal()
    {
        var spots = new Vector2?[8];
        foreach (var role in state.MeteorTargets)
            spots[(int)role] = Flat(AtBearing(state.SecondTowerBearing(role), MeteorSweepRadius));
        return spots;
    }

    private Vector2?[] MeteorsToSecondTowers()
    {
        var spots = new Vector2?[8];
        foreach (var role in state.MeteorTargets)
            spots[(int)role] = Flat(AtBearing(state.SecondTowerBearing(role), DsrP2ThordanState.OuterTowerRadius));
        return spots;
    }

    private static Vector2?[] StackSouthOfUltimateEndThordan()
    {
        var spots = Enumerable.Range(0, 8).Select(i => (Vector2?)new Vector2(-1.5f + 0.43f * i, -4f)).ToArray();
        spots[(int)PartyRole.MainTank] = new Vector2(0f, -13f);
        return spots;
    }

    private static Vector2 Forward(float rotation) => new(MathF.Sin(rotation), MathF.Cos(rotation));

    private static Vector2?[] Clustered(Vector2 centre) =>
        Enumerable.Range(0, 8).Select(i => (Vector2?)(centre + new Vector2(0.5f * ((i % 3) - 1), 0.5f * ((i / 3) - 1)))).ToArray();

    private Vector2?[] StackBehindThordan(int swing) =>
        Clustered(BroadSwingThordan - Forward(state.BroadSwingFacing[swing]) * BehindThordanDistance);

    private Vector2?[] DodgeIntoFirstBroadSwing(int swing)
    {
        var rotation = state.BroadSwingFacing[swing] + DsrP2ThordanScenario.BroadSwingOffset(state.BroadSwingRightFirst[swing], 0);
        return Clustered(BroadSwingThordan + Forward(rotation) * BroadSwingDodgeDistance);
    }

    private Vector2?[] TanksStepIntoTheirTethers()
    {
        var spots = new Vector2?[8];
        var adelphelsTank = state.AdelphelOnTheRight ? RightKnightTank : LeftKnightTank;
        var janlenouxsTank = state.AdelphelOnTheRight ? LeftKnightTank : RightKnightTank;
        (PartyRole Tank, float KnightBearing)[] tanks = [(adelphelsTank, state.AdelphelBearing), (janlenouxsTank, state.JanlenouxBearing)];
        for (var i = 0; i < tanks.Length; i++)
        {
            var knight = Flat(AtBearing(tanks[i].KnightBearing, DsrP2ThordanState.GuideKnightRadius));
            if (world.Party.Get(state.ShieldBashTethers[i]) is not { } holder) continue;
            spots[(int)tanks[i].Tank] = knight + Vector2.Normalize(Flat(holder.Position) - knight) * (Lpdu ? LpduTetherGrabDistance : TetherGrabDistance);
        }
        return spots;
    }

    private KnightSide MainTankKnight => state.ChosenMainTankKnight ?? (strat == DsrStrat.Naur ? KnightSide.Right : KnightSide.Left);

    private PartyRole RightKnightTank => MainTankKnight == KnightSide.Right ? PartyRole.MainTank : PartyRole.OffTank;

    private PartyRole LeftKnightTank => MainTankKnight == KnightSide.Left ? PartyRole.MainTank : PartyRole.OffTank;

    private static readonly Vector2[] MainTankNorthPartySouth =
    [
        new(0f, -6f),
        new(1f, 4.5f),
        new(-1f, 4.5f),
        new(1f, 5.7f),
        new(-1f, 5.7f),
        new(0f, 5.1f),
        new(-1f, 6.9f),
        new(1f, 6.9f),
    ];

    private static Vector2?[] MainTankNorthPartyStacksSouth() => MainTankNorthPartySouth.Select(spot => (Vector2?)spot).ToArray();

    private static readonly (float Bearing, float Radius)[] MercySplitSpots =
    [
        (30f, 7f),
        (124f, 4.4f),
        (263f, 6.5f),
        (248f, 6.7f),
        (107f, 6.1f),
        (234f, 6.5f),
        (128f, 7f),
        (135f, 6.1f),
    ];

    private static Vector2?[] SplitEastAndWestOutOfTheMercyCones() =>
        MercySplitSpots.Select(spot => (Vector2?)Flat(AtBearing(spot.Bearing, spot.Radius))).ToArray();

    private static readonly (float Bearing, float Radius)[] TanksSouthPartyNorthSpots =
    [
        (179f, 6.1f),
        (266f, 5.6f),
        (2f, 8f),
        (352f, 5.5f),
        (310f, 5.6f),
        (334f, 7.3f),
        (33f, 6.1f),
        (10f, 5.5f),
    ];

    private static Vector2?[] TanksSouthPartyNorthOfThordan() =>
        TanksSouthPartyNorthSpots.Select(spot => (Vector2?)Flat(AtBearing(spot.Bearing, spot.Radius))).ToArray();

    private static Vector2?[] Only(PartyRole role, Vector2 spot)
    {
        var spots = new Vector2?[8];
        spots[(int)role] = spot;
        return spots;
    }

    private Vector2 Guerrique => Flat(state.GuerriqueSpot);

    private int HeavyImpactWave(Vector2 at) =>
        Math.Clamp((int)MathF.Ceiling(Vector2.Distance(at, Guerrique) / HeavyImpactRingWidth) - 1, 0, HeavyImpactWaves.Length - 1);

    private float SpreadDegreesFromLine(PartyRole role) => role switch
    {
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => DpsSpreadDegrees,
        PartyRole.PhysRangedDps or PartyRole.CasterDps => -DpsSpreadDegrees,
        _ => 0f,
    };

    private bool StandsInside(PartyRole role) => Lpdu
        ? role is PartyRole.RegenHealer or PartyRole.ShieldHealer
        : role is PartyRole.MainTank or PartyRole.OffTank;

    private Vector2 SpreadSpot(PartyRole role)
    {
        var side = state.SpreadSideBearing(role);
        var innerRadius = Lpdu ? HealerInsideTankRadius : TankSpreadRadius;
        while (Vector2.Distance(Flat(AtBearing(side, innerRadius)), Guerrique) < MinSpreadDistanceFromGuerrique) innerRadius += 0.5f;
        var radius = StandsInside(role) ? innerRadius : DpsSpreadRadius;
        return Flat(AtBearing(side + SpreadDegreesFromLine(role), radius));
    }

    private Vector2?[] LightPartiesSpreadOnSafeLine() =>
        Enum.GetValues<PartyRole>().Select(role => (Vector2?)SpreadSpot(role)).ToArray();

    private Vector2 StepIntoFiredRing(PartyRole role, int wave)
    {
        var safeDistance = wave * HeavyImpactRingWidth - 0.5f;
        var bearing = state.SpreadSideBearing(role) + SpreadDegreesFromLine(role) / 2f;
        for (var radius = 10f; radius >= 2f; radius -= 0.5f)
        {
            var spot = Flat(AtBearing(bearing, radius));
            if (Vector2.Distance(spot, Guerrique) < safeDistance) return spot;
        }
        var spread = SpreadSpot(role);
        return Guerrique + Vector2.Normalize(spread - Guerrique) * (safeDistance - 0.5f);
    }

    private bool StillOutsideLastRing(PartyRole role) => HeavyImpactWave(SpreadSpot(role)) == HeavyImpactWaves.Length - 1;

    private Vector2?[] FarSupportsMoveUpTowardsTheirPartner()
    {
        var spots = new Vector2?[8];
        foreach (var support in Enum.GetValues<PartyRole>().Where(DsrP2ThordanState.IsSupport).Where(StillOutsideLastRing))
            spots[(int)support] = Flat(AtBearing(state.SpreadSideBearing(support), FarSupportRadius));
        return spots;
    }

    private Vector2?[] DodgeWardMercy()
    {
        var spots = new Vector2?[8];
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (world.Party.Get(role) is not { } member) continue;
            var at = Flat(member.Position);
            var radius = at.Length();
            var bearing = MathF.Atan2(at.X, -at.Y) * 180f / MathF.PI;
            var slide = MathF.Sign(SpreadDegreesFromLine(role));
            if (StillOutsideLastRing(role) && slide != 0f)
            {
                spots[(int)role] = Flat(AtBearing(bearing + slide * OuterRingDodgeDegrees, radius));
                continue;
            }
            var safeDistance = 3f * HeavyImpactRingWidth - 0.5f;
            Vector2 dodge;
            var scale = 0.64f;
            do
            {
                dodge = Flat(AtBearing(bearing + WardMercyDodgeDegrees, MathF.Max(3f, radius * scale)));
                scale -= 0.08f;
            } while (Vector2.Distance(dodge, Guerrique) >= safeDistance && scale > 0.2f);
            spots[(int)role] = dodge;
        }
        return spots;
    }

    private Vector2?[] LeaveOuterRing()
    {
        var spots = new Vector2?[8];
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (!StillOutsideLastRing(role) || world.Party.Get(role) is not { } member) continue;
            var at = Flat(member.Position);
            spots[(int)role] = Vector2.Normalize(at) * 14f;
        }
        return spots;
    }

    private Vector2?[] TanksUnderKnightsDefamationsOutStackUnderThordan()
    {
        var spots = new Vector2?[8];
        spots[(int)RightKnightTank] = Lpdu ? Flat(state.RelativeToThordan(LpduTankWaitBearing, LpduTankWaitRadius)) : Flat(AtBearing(state.RightKnightBearing, TankTetherStartRadius));
        spots[(int)LeftKnightTank] = Lpdu ? Flat(state.RelativeToThordan(-LpduTankWaitBearing, LpduTankWaitRadius)) : Flat(AtBearing(state.LeftKnightBearing, TankTetherStartRadius));
        for (var i = 0; i < state.Defamations.Count; i++)
            spots[(int)state.Defamations[i]] = Flat(state.RelativeToThordan(DsrP2ThordanState.DefamationSpotBearings[i], WallRadius));
        for (var i = 0; i < state.Stackers.Count; i++)
            spots[(int)state.Stackers[i]] = Flat(state.RelativeToThordan(StackerOffsetDegrees[i], StackRadius));
        return spots;
    }

    private Vector2?[] TanksCrossTethersToThordan()
    {
        var spots = new Vector2?[8];
        spots[(int)RightKnightTank] = Flat(state.RelativeToThordan(-TankBesideThordanDegrees, WallRadius));
        spots[(int)LeftKnightTank] = Flat(state.RelativeToThordan(TankBesideThordanDegrees, WallRadius));
        return spots;
    }

    private Vector2?[] SoakTowers()
    {
        var spots = new Vector2?[8];
        for (var i = 0; i < state.Defamations.Count; i++)
            spots[(int)state.Defamations[i]] = Flat(state.RelativeToThordan(DsrP2ThordanState.DefamationTowerBearings[i], DsrP2ThordanState.TowerRadius));
        for (var i = 0; i < state.Stackers.Count; i++)
            spots[(int)state.Stackers[i]] = Flat(state.RelativeToThordan(DsrP2ThordanState.StackerTowerBearings[i], DsrP2ThordanState.TowerRadius));
        return spots;
    }

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
}
