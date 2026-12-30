using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Dsr.DsrConstants;

namespace AsuMech.Scenarios.Dsr.P3Nidhogg;

public sealed class DsrP3NidhoggAi(DsrP3NidhoggAi.Layout layout = DsrP3NidhoggAi.Layout.Naur) : IScenarioAi<DsrP3NidhoggState>, IDsrStrat
{
    public enum Layout { Naur, Lpdu, Oce, Kr }

    public string Name => layout switch
    {
        Layout.Naur => "NAUR (PF)",
        Layout.Lpdu => "LPDU (Easthogg)",
        Layout.Kr => "KR · 09STOP",
        _ => "OCE (Easthogg)",
    };

    public DsrWaymarks Waymarks => layout switch { Layout.Oce => DsrWaymarks.Oce, Layout.Lpdu => DsrWaymarks.Lpdu, Layout.Kr => DsrWaymarks.Kr, _ => DsrWaymarks.Naur };

    private bool ArrowsFaceWest => layout == Layout.Naur;
    private (PartyRole Anchor, PartyRole Partner)[] FourTowerPairs => layout is Layout.Oce or Layout.Kr ? OceFourTowerPairs : NaurFourTowerPairs;

    private const float FacingWest = -MathF.PI / 2f;
    private const float FacingEast = MathF.PI / 2f;
    private bool Kr => layout == Layout.Kr;
    private float[] EvenDiveBearings => Kr ? KrEvenDiveBearings : IntercardinalEvenDiveBearings;
    private float EvenDiveRadius => Kr ? KrEvenDiveRadius : IntercardinalEvenDiveRadius;
    private const float OddDiveRadius = 6.7f;
    private const float IntercardinalEvenDiveRadius = 10f;
    private const float KrEvenDiveRadius = 12.2f;
    private const float ThirdsClaimRadius = 10f;
    private const float InsideWheelRadius = 3.5f;
    private const float OutsideWheelRadius = 10f;
    private const float TowerEdge = 3.5f;
    private const float BaitBeyondTower = 4f;
    private const float FourTowerBaitRadius = 16f;
    private const float FourTowerDodgeRadius = 15f;
    private const float SoulTetherSourceMargin = 3.5f;
    private static readonly Vector2 MainTankSpot = new(0f, -6f);
    private static readonly Vector2 NorthStack = new(0f, -8f);
    private static readonly Vector2 SouthStack = new(0f, 6f);
    private static readonly Vector2 NorthWestHold = new(-6f, -6f);
    private static readonly float[] OddDiveBearings = [90f, 180f, 270f];
    private static readonly float[] IntercardinalEvenDiveBearings = [45f, 315f];
    private static readonly float[] KrEvenDiveBearings = [32f, 328f];
    private static readonly (PartyRole Anchor, PartyRole Partner)[] NaurFourTowerPairs =
    [
        (PartyRole.PhysRangedDps, PartyRole.MainTank),
        (PartyRole.ShieldHealer, PartyRole.MeleeDpsB),
        (PartyRole.CasterDps, PartyRole.OffTank),
        (PartyRole.RegenHealer, PartyRole.MeleeDpsA),
    ];
    private static readonly (PartyRole Anchor, PartyRole Partner)[] OceFourTowerPairs =
    [
        (PartyRole.CasterDps, PartyRole.OffTank),
        (PartyRole.ShieldHealer, PartyRole.MeleeDpsB),
        (PartyRole.RegenHealer, PartyRole.MeleeDpsA),
        (PartyRole.PhysRangedDps, PartyRole.MainTank),
    ];

    private DsrP3NidhoggState state = null!;
    private SimWorld world = null!;

    public void Run(DsrP3NidhoggState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => AiMove.Create(MainTankNorthPartySouth()).NaturalOrder());

        ai.Move(23.5f, () => AiMove.Create(ClaimDiveSpotsByNumber()).NaturalOrder(), jitter: 0f);
        ai.Move(30.5f, () => AiMove.Create(DiveSpotsAndNorthStack(1)).NaturalOrder(), jitter: 0f);
        world.Events.Add(36.7f, () => FaceArrows(1));
        MoveLive(ai, 37.5f, () => WaitOnTowerBearingsForFirstWheel(0, 1), sprint: true);
        MoveLive(ai, 41.4f, () => SoakDiveTowers(1, 0), sprint: true);
        MoveLive(ai, 44.2f, () => BaitGeirskoguls(1), sprint: true);
        ai.Move(44.2f, () => AiMove.Create(EvenDiveSpots()).NaturalOrder(), jitter: 0f, sprint: true);
        world.Events.Add(46.7f, () => FaceArrows(2));
        MoveLive(ai, 47.45f, () => BaitersToNorthStack(1), sprint: true);

        ai.Move(47.5f, () => AiMove.Create(EvenDiversToNorthStack()).NaturalOrder(), jitter: 0f, sprint: true);
        MoveLive(ai, 47.5f, () => SoakDiveTowers(2, null), sprint: true);
        MoveLive(ai, 53.95f, () => BaitGeirskoguls(2), sprint: true);
        ai.Move(53.95f, () => AiMove.Create(OddDiveSpots(3)).NaturalOrder(), jitter: 0f, sprint: true);
        world.Events.Add(57.7f, () => FaceArrows(3));
        MoveLive(ai, 56.6f, () => BaitersToNorthStack(2), sprint: true);

        MoveLive(ai, 59.1f, () => WaitOnTowerBearingsForFirstWheel(1, 3), sprint: true);
        MoveLive(ai, 62.5f, () => SoakDiveTowers(3, 1), sprint: true);
        MoveLive(ai, 65.6f, () => BaitGeirskoguls(3), sprint: true);
        if (Kr)
        {
            PairsWaitAtTheirTowersAndTanksTakeTheirOwnSoulTether(ai);
            return;
        }
        ai.Move(67.6f, () => AiMove.Create(EveryoneButMainTankNorthWest()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(72.5f, () => AiMove.Create(PartyOutOfTheComingDrachenlance()).NaturalOrder(), sprint: true);

        ai.Move(74.3f, () => AiMove.Create(MainTankStepsOutOfDrachenlance()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(77.8f, () => AiMove.Create(SoakFourTowers()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(84.2f, () => AiMove.Create(BaitFourTowerGeirskoguls()).NaturalOrder(), jitter: 0f, sprint: true);
        MoveLive(ai, 86.8f, () => CollapseEastOrWestAndTanksIntercept(), sprint: true);
        foreach (var at in new[] { 87.6f, 88.6f, 89.6f })
            MoveLive(ai, at, () => TanksHoldTheirSoulTetherAndTheIdleOneTakesTheFree(), sprint: true);
        ai.Move(91.3f, () => AiMove.Create(MainTankSouthPartyNorth()).NaturalOrder(), sprint: true);
        ai.Move(110.5f, () => AiMove.Create(Stacked(NorthStack)).NaturalOrder(), sprint: true);
    }

    private void MoveLive(AiManager ai, float at, Func<Vector2?[]> spots, bool sprint = false, [System.Runtime.CompilerServices.CallerFilePath] string file = "", [System.Runtime.CompilerServices.CallerLineNumber] int line = 0) =>
        ai.Move(at, () => state.LivePlan.Decide(at, () => AiMove.Create(spots()).NaturalOrder(), sprint), jitter: 0f, sprint: sprint, file: file, line: line);

    private void PairsWaitAtTheirTowersAndTanksTakeTheirOwnSoulTether(AiManager ai)
    {
        ai.Move(67.6f, () => AiMove.Create(PairsAtTheirTowersMainTankNorth()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(72.9f, () => AiMove.Create(PairsAtTheirTowers()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(74.3f, () => AiMove.Create(NorthWestPairStepsWestOfDrachenlance()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(77.8f, () => AiMove.Create(SoakFourTowersMainTankInsideOffTankOutside()).NaturalOrder(), jitter: 0f, sprint: true);
        foreach (var at in new[] { 84.2f, 85.4f })
            MoveLive(ai, at, () => AnchorsBaitOutsideAndFlexesStepIn(anchorsBeside: false), sprint: true);
        foreach (var at in new[] { 86.8f, 87.6f, 88.6f, 89.6f })
            MoveLive(ai, at, () => AnchorsBaitOutsideAndFlexesStepIn(anchorsBeside: true), sprint: true);
        ai.Move(91.3f, () => AiMove.Create(MainTankNorthPartyEast()).NaturalOrder(), sprint: true);
    }

    private const float KrWaitAtTowerRadius = 8f;
    private const float KrAnchorWaitRadius = 11f;
    private const float KrAnchorOffTheAutoDegrees = 17f;
    private const float KrBesideDrachenlanceBearing = 256f;
    private const float KrFlexRadius = 8f;
    private const float KrAnchorDodgeDegrees = 25f;
    private const float KrDiverBusterRadius = 7.8f;
    private static readonly Vector2 KrEastStack = new(8.7f, 0f);

    private Vector2?[] PairsAtTheirTowersMainTankNorth()
    {
        var spots = PairsAtTheirTowers();
        spots[(int)PartyRole.MainTank] = MainTankSpot;
        return spots;
    }

    private Vector2?[] PairsAtTheirTowers()
    {
        var spots = new Vector2?[8];
        for (var tower = 0; tower < FourTowerPairs.Length; tower++)
        {
            var bearing = DsrP3NidhoggState.TowerBearings[tower];
            spots[(int)FourTowerPairs[tower].Partner] = Flat(AtBearing(bearing, KrWaitAtTowerRadius));
            spots[(int)FourTowerPairs[tower].Anchor] = Flat(AtBearing(bearing + TowardsEastOrWest(tower) * KrAnchorOffTheAutoDegrees, KrAnchorWaitRadius));
        }
        return spots;
    }

    private static float TowardsEastOrWest(int tower) => tower is 0 or 2 ? 1f : -1f;

    private Vector2?[] NorthWestPairStepsWestOfDrachenlance()
    {
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = Flat(AtBearing(KrBesideDrachenlanceBearing, KrWaitAtTowerRadius));
        spots[(int)PartyRole.PhysRangedDps] = Flat(AtBearing(KrBesideDrachenlanceBearing, KrAnchorWaitRadius));
        return spots;
    }

    private const float KrMainTankTowerRadius = 8.8f;
    private const float KrOffTankTowerRadius = 13.4f;
    private const float KrOffTankOffTheAnchorsWayDegrees = 8f;

    private Vector2?[] SoakFourTowersMainTankInsideOffTankOutside()
    {
        var spots = SoakFourTowers();
        foreach (var (role, tower) in FourTowerAssignments())
            if (role is PartyRole.MainTank or PartyRole.OffTank)
                spots[(int)role] = role == PartyRole.MainTank
                    ? Flat(AtBearing(DsrP3NidhoggState.TowerBearings[tower], KrMainTankTowerRadius))
                    : Flat(AtBearing(DsrP3NidhoggState.TowerBearings[tower] + TowardsEastOrWest(tower) * KrOffTankOffTheAnchorsWayDegrees, KrOffTankTowerRadius));
        return spots;
    }

    private Vector2?[] AnchorsBaitOutsideAndFlexesStepIn(bool anchorsBeside)
    {
        var spots = new Vector2?[8];
        for (var tower = 0; tower < FourTowerPairs.Length; tower++)
        {
            var bearing = DsrP3NidhoggState.TowerBearings[tower] + (anchorsBeside ? TowardsEastOrWest(tower) * KrAnchorDodgeDegrees : 0f);
            spots[(int)FourTowerPairs[tower].Anchor] = Flat(AtBearing(bearing, FourTowerBaitRadius));
        }
        var diverIsNorth = state.SoulTetherSource(1).Z < 0f;
        spots[(int)PartyRole.MeleeDpsA] = Flat(AtBearing(270f, KrFlexRadius));
        spots[(int)PartyRole.MeleeDpsB] = Flat(AtBearing(diverIsNorth ? 180f : 0f, KrFlexRadius));
        TanksOnTheirSoulTethers(spots);
        return spots;
    }

    private void TanksOnTheirSoulTethers(Vector2?[] spots)
    {
        var held = new Dictionary<PartyRole, int>();
        foreach (var tether in SoulTethers())
            if (tether.B is ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } tank && SoulTetherIndex(tether) is { } i)
                held[tank.Role] = i;
        foreach (var tank in new[] { PartyRole.MainTank, PartyRole.OffTank })
        {
            if (held.TryGetValue(tank, out var mine)) spots[(int)tank] = SoulTetherBusterSpot(mine);
            else if (held.TryGetValue(OtherTank(tank), out var theirs)) spots[(int)tank] = SourceEndOfSoulTether(1 - theirs, spots);
            else spots[(int)tank] = SourceEndOfSoulTether(tank == PartyRole.MainTank ? 0 : 1, spots);
        }
    }

    private Vector2 SoulTetherBusterSpot(int tether) =>
        tether == 0 ? Vector2.Zero : Vector2.Normalize(Flat(state.SoulTetherSource(1))) * KrDiverBusterRadius;

    private static Vector2?[] MainTankNorthPartyEast()
    {
        var spots = Stacked(KrEastStack);
        spots[(int)PartyRole.MainTank] = MainTankSpot;
        return spots;
    }

    private bool DrachenlancePointsNorthEast => layout == Layout.Naur;
    private static readonly Vector2 MainTankNorthEastSpot = new(4.6f, -4.6f);
    private static readonly Vector2 EastOfTheNorthEastDrachenlance = new(6f, 2.5f);
    private static readonly Vector2 NorthOfTheNorthEastDrachenlance = new(-2.6f, -7f);
    private const float BesideYourTowerRadius = 8f;

    private Vector2?[] MainTankStepsOutOfDrachenlance()
    {
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = DrachenlancePointsNorthEast ? EastOfTheNorthEastDrachenlance : SouthStack + new Vector2(2f, 0f);
        return spots;
    }

    private Vector2?[] PartyOutOfTheComingDrachenlance() =>
        DrachenlancePointsNorthEast ? MainTankNorthEastPairsBesideTheirTowers() : MainTankNorthPartySouth();

    private Vector2?[] MainTankNorthEastPairsBesideTheirTowers()
    {
        var spots = new Vector2?[8];
        for (var tower = 0; tower < FourTowerPairs.Length; tower++)
        {
            var beside = Flat(AtBearing(DsrP3NidhoggState.TowerBearings[tower], BesideYourTowerRadius));
            spots[(int)FourTowerPairs[tower].Anchor] = beside + Spread(FourTowerPairs[tower].Anchor);
            spots[(int)FourTowerPairs[tower].Partner] = beside + Spread(FourTowerPairs[tower].Partner);
        }
        spots[(int)FourTowerPairs[0].Anchor] = NorthOfTheNorthEastDrachenlance;
        spots[(int)PartyRole.MainTank] = MainTankNorthEastSpot;
        return spots;
    }

    private static Vector2?[] MainTankSouthPartyNorth()
    {
        var spots = Stacked(NorthStack);
        spots[(int)PartyRole.MainTank] = -MainTankSpot;
        return spots;
    }

    private static Vector2?[] MainTankNorthPartySouth()
    {
        var spots = Enumerable.Range(0, 8).Select(i => (Vector2?)(SouthStack + new Vector2(0.6f * (i % 3 - 1), 0.6f * (i / 3 - 1)))).ToArray();
        spots[(int)PartyRole.MainTank] = MainTankSpot;
        return spots;
    }

    private Vector2?[] ClaimDiveSpotsByNumber()
    {
        var spots = new Vector2?[8];
        foreach (var (role, i) in state.Line(1).Select((r, i) => (r, i)))
            spots[(int)role] = Flat(AtBearing(OddDiveBearings[i], OddDiveRadius));
        foreach (var (role, i) in state.Line(3).Select((r, i) => (r, i)))
            spots[(int)role] = Flat(AtBearing(OddDiveBearings[i], ThirdsClaimRadius));
        foreach (var (role, i) in state.Line(2).Select((r, i) => (r, i)))
            spots[(int)role] = Flat(AtBearing(EvenDiveBearings[i], EvenDiveRadius));
        return spots;
    }

    private Vector2?[] DiveSpotsAndNorthStack(int line)
    {
        var spots = Stacked(NorthStack);
        foreach (var (role, spot) in OddDiveAssignments(line))
            spots[(int)role] = spot;
        return spots;
    }

    private Vector2?[] OddDiveSpots(int line)
    {
        var spots = new Vector2?[8];
        foreach (var (role, spot) in OddDiveAssignments(line))
            spots[(int)role] = spot;
        return spots;
    }

    private Vector2?[] EvenDiveSpots()
    {
        var spots = new Vector2?[8];
        foreach (var (role, spot) in EvenDiveAssignments())
            spots[(int)role] = spot;
        return spots;
    }

    private IEnumerable<(PartyRole Role, Vector2 Spot)> OddDiveAssignments(int line) =>
        OrderedDivers(line).Select((role, i) => (role, Flat(AtBearing(OddDiveBearings[i], OddDiveRadius))));

    private IEnumerable<(PartyRole Role, Vector2 Spot)> EvenDiveAssignments() =>
        OrderedDivers(2).Select((role, i) => (role, Flat(AtBearing(EvenDiveBearings[i], EvenDiveRadius))));

    private List<PartyRole> OrderedDivers(int line)
    {
        var divers = state.Line(line).ToList();
        if (!state.LineHasArrows(line)) return divers;
        var up = divers.First(r => state.Arrows[r] == DiveArrow.Up);
        var down = divers.First(r => state.Arrows[r] == DiveArrow.Down);
        var circles = divers.Where(r => state.Arrows[r] == DiveArrow.Circle).ToList();
        var (east, west) = ArrowsFaceWest ? (up, down) : (down, up);
        return line == 2 ? [east, west] : [east, circles[0], west];
    }

    private void FaceArrows(int line)
    {
        foreach (var role in state.Line(line).Where(r => state.Arrows[r] != DiveArrow.Circle))
            if (world.Party.Get(role) is { } member && world.Party.IsBotDriven(member))
                member.TurnTo(ArrowsFaceWest ? FacingWest : FacingEast);
    }

    private IEnumerable<(PartyRole Role, Vector3 Spot)> TowerSoakers(int line)
    {
        var towers = state.DiveTowers[line - 1];
        if (towers.Count == 0) yield break;
        var byX = towers.OrderBy(t => t.Spot.X).ToList();
        var eastTower = byX[^1].Spot;
        var westTower = byX[0].Spot;
        switch (line)
        {
            case 1:
            {
                var soakers = OrderedDivers(3);
                var south = towers.OrderByDescending(t => t.Spot.Z).First().Spot;
                yield return (soakers[0], eastTower);
                yield return (soakers[1], south);
                yield return (soakers[2], westTower);
                break;
            }
            case 2:
            {
                var soakers = OrderedDivers(1);
                yield return (soakers[0], eastTower);
                yield return (soakers[2], westTower);
                break;
            }
            default:
            {
                var even = OrderedDivers(2);
                var south = towers.OrderByDescending(t => t.Spot.Z).First().Spot;
                yield return (even[0], eastTower);
                yield return (OrderedDivers(1)[1], south);
                yield return (even[1], westTower);
                break;
            }
        }
    }

    private Vector2?[] WaitOnTowerBearingsForFirstWheel(int wheel, int line)
    {
        var radius = state.LashFirst[wheel] ? InsideWheelRadius : OutsideWheelRadius;
        var spots = Stacked(new Vector2(0f, -radius));
        foreach (var (role, tower) in TowerSoakers(line))
            spots[(int)role] = Vector2.Normalize(Flat(tower)) * radius;
        return spots;
    }

    private Vector2?[] SoakDiveTowers(int line, int? wheel)
    {
        var secondWheelInside = wheel is { } w && !state.LashFirst[w];
        var others = wheel is null ? NorthStack : new Vector2(0f, secondWheelInside ? -InsideWheelRadius : -OutsideWheelRadius);
        var spots = wheel is null ? new Vector2?[8] : Stacked(others);
        foreach (var (role, tower) in TowerSoakers(line))
        {
            var at = Flat(tower);
            var outward = Vector2.Normalize(at);
            spots[(int)role] = wheel is null
                ? at + outward * 2f
                : secondWheelInside ? outward * MathF.Max(at.Length() - TowerEdge, 1.5f) : at + outward * TowerEdge;
        }
        return spots;
    }

    private Vector2?[] BaitGeirskoguls(int line)
    {
        var spots = new Vector2?[8];
        foreach (var (role, tower) in TowerSoakers(line))
            spots[(int)role] = Flat(tower) + Vector2.Normalize(Flat(tower)) * BaitBeyondTower;
        return spots;
    }

    private Vector2?[] BaitersToNorthStack(int line)
    {
        var spots = new Vector2?[8];
        var tight = Stacked(NorthStack);
        foreach (var (role, _) in TowerSoakers(line))
            spots[(int)role] = tight[(int)role];
        return spots;
    }

    private Vector2?[] EvenDiversToNorthStack()
    {
        var spots = new Vector2?[8];
        var tight = Stacked(NorthStack);
        foreach (var role in state.Line(2))
            spots[(int)role] = tight[(int)role];
        return spots;
    }

    private Vector2?[] EveryoneButMainTankNorthWest()
    {
        var spots = Stacked(NorthWestHold);
        spots[(int)PartyRole.MainTank] = DrachenlancePointsNorthEast ? MainTankNorthEastSpot : MainTankSpot;
        return spots;
    }

    private Dictionary<PartyRole, int> FourTowerAssignments()
    {
        var needed = state.TowerSoakers.ToArray();
        var assigned = new Dictionary<PartyRole, int>();
        for (var i = 0; i < FourTowerPairs.Length; i++)
        {
            assigned[FourTowerPairs[i].Anchor] = i;
            needed[i]--;
        }
        for (var i = 0; i < FourTowerPairs.Length; i++)
        {
            if (needed[i] <= 0) continue;
            assigned[FourTowerPairs[i].Partner] = i;
            needed[i]--;
        }
        for (var i = 0; i < FourTowerPairs.Length; i++)
        {
            if (assigned.ContainsKey(FourTowerPairs[i].Partner)) continue;
            var tower = ClockwiseThenCounterThenDiagonal(i).Where(t => needed[t] > 0).Select(t => (int?)t).FirstOrDefault() ?? i;
            assigned[FourTowerPairs[i].Partner] = tower;
            needed[tower]--;
        }
        return assigned;
    }

    private static int[] ClockwiseThenCounterThenDiagonal(int tower) => [(tower + 1) % 4, (tower + 3) % 4, (tower + 2) % 4];

    private Vector2?[] SoakFourTowers()
    {
        var spots = new Vector2?[8];
        foreach (var (role, tower) in FourTowerAssignments())
            spots[(int)role] = Flat(DsrP3NidhoggState.FourTowerSpot(tower)) + Spread(role);
        return spots;
    }

    private Vector2?[] BaitFourTowerGeirskoguls()
    {
        var spots = new Vector2?[8];
        foreach (var (role, tower) in FourTowerAssignments())
            spots[(int)role] = Flat(AtBearing(DsrP3NidhoggState.TowerBearings[tower], FourTowerBaitRadius)) + Spread(role);
        return spots;
    }

    private Vector2?[] CollapseEastOrWestAndTanksIntercept()
    {
        var spots = CollapsedEastOrWest();
        var diverTetherTank = SoulTetherSplitCost(spots, PartyRole.OffTank) <= SoulTetherSplitCost(spots, PartyRole.MainTank)
            ? PartyRole.OffTank
            : PartyRole.MainTank;
        var nidhoggTetherTank = OtherTank(diverTetherTank);
        spots[(int)nidhoggTetherTank] = SourceEndOfSoulTether(0, spots);
        spots[(int)diverTetherTank] = SourceEndOfSoulTether(1, spots);
        return spots;
    }

    private float SoulTetherSplitCost(Vector2?[] spots, PartyRole diverTank) =>
        MathF.Max(WalkToSoulTether(spots, diverTank, 1), WalkToSoulTether(spots, OtherTank(diverTank), 0));

    private float WalkToSoulTether(Vector2?[] spots, PartyRole tank, int tether)
    {
        var from = TankPosition(tank);
        return Vector2.Distance(from, SourceEndOfSoulTether(tether, spots));
    }

    private Vector2?[] TanksHoldTheirSoulTetherAndTheIdleOneTakesTheFree()
    {
        var spots = new Vector2?[8];
        var tethers = SoulTethers();
        var collapsed = CollapsedEastOrWest();
        foreach (var tether in tethers.Where(t => t.B is ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank }))
            if (SoulTetherIndex(tether) is { } i)
                spots[(int)((ISimPartyMember)tether.B!).Role] = SourceEndOfSoulTether(i, collapsed);
        var free = tethers.Where(t => !IsTank(t.B!)).ToList();
        var idle = new[] { PartyRole.MainTank, PartyRole.OffTank }
            .Where(role => world.Party.Get(role) is { } tank && tethers.All(t => t.B != tank)).ToList();
        if (free.Count != 1 || idle.Count != 1 || free[0].B is not ISimPartyMember holder) return spots;
        var holderSpot = collapsed[(int)holder.Role] ?? Flat(free[0].B!.Position);
        spots[(int)idle[0]] = SourceEndOfBeam(Flat(free[0].A!.Position), holderSpot);
        return spots;
    }

    private int? SoulTetherIndex(SimTether tether) =>
        Enumerable.Range(0, 2).Where(i => Vector2.Distance(Flat(tether.A!.Position), Flat(state.SoulTetherSource(i))) < 1f).Select(i => (int?)i).FirstOrDefault();

    private List<SimTether> SoulTethers() => world.Children.OfType<SimTether>()
        .Where(t => t.IsActive && t.TetherId == TetherId.SoulTether && t.A != null && t.B != null).ToList();

    private static bool IsTank(SimCharacter member) => member is ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank };

    private static PartyRole OtherTank(PartyRole tank) => tank == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;

    private Vector2 TankPosition(PartyRole tank) => world.Party.Get(tank) is { } m ? Flat(m.Position) : Vector2.Zero;

    private Vector2 SourceEndOfSoulTether(int tether, Vector2?[] spots) =>
        SourceEndOfBeam(Flat(state.SoulTetherSource(tether)), spots[(int)state.SoulTetherTargets[tether]] ?? Vector2.Zero);

    private static Vector2 SourceEndOfBeam(Vector2 source, Vector2 holder)
    {
        var beam = holder - source;
        return beam.Length() < 0.01f ? source : source + Vector2.Normalize(beam) * SoulTetherSourceMargin;
    }

    private Vector2?[] CollapsedEastOrWest()
    {
        var spots = new Vector2?[8];
        foreach (var (role, tower) in FourTowerAssignments())
            spots[(int)role] = Flat(AtBearing(IsEastTower(tower) ? 90f : 270f, FourTowerDodgeRadius)) + Spread(role);
        return spots;
    }

    private static bool IsEastTower(int tower) => tower <= 1;

    private static Vector2 Spread(PartyRole role) => new(0.5f * ((int)role % 3 - 1), 0.5f * ((int)role / 3 - 1));

    private static Vector2?[] Stacked(Vector2 centre) =>
        Enumerable.Range(0, 8).Select(i => (Vector2?)(centre + new Vector2(0.5f * (i % 3 - 1), 0.5f * (i / 3 - 1)))).ToArray();

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
}
