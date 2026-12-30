using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Legacy;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Scenarios.Dsr.P6DoubleDragons;

public sealed class DsrP6DoubleDragonsAi(DsrP6DoubleDragonsAi.Layout layout = DsrP6DoubleDragonsAi.Layout.NaPf, bool automarkers = false) : IScenarioAi<DsrP6DoubleDragonsState>, IDsrStrat
{
    public enum Layout { NaPf, Lpdu, Oce, Kr }

    public string Name => LayoutName + (automarkers ? " (automarkers)" : "");
    private string LayoutName => layout switch
    {
        Layout.NaPf => "NA PF (Light vs Dark)",
        Layout.Lpdu => "LPDU (Light vs Dark)",
        Layout.Kr => "KR · 09STOP",
        _ => "OCE (MUR)",
    };

    public DsrWaymarks Waymarks => layout switch { Layout.Oce => DsrWaymarks.Oce, Layout.Lpdu => DsrWaymarks.Lpdu, Layout.Kr => DsrWaymarks.Kr, _ => DsrWaymarks.Naur };

    private bool Kr => layout == Layout.Kr;
    public PartyRole VowHolderAfterWrothFlames => Kr ? MainTank : OffTank;
    private PartyRole FirstVowTaker => Kr ? OffTank : MainTank;
    private Vector2 FirstVowPassSpot => Kr ? new(NumberMark * SafeDiveSide, NumberMark * SafeWingSide) : Vector2.Zero;
    private Vector2 FirstVowRestSpot => Kr ? Vector2.Zero : new(0f, 9f);
    private Vector2 SecondVowPassSpot => Kr ? new(0f, 3f * AkhMornTravel.Z) : new(2f, -6f);
    private Vector2 SecondVowRestSpot => Kr ? new(0f, 12f * AkhMornTravel.Z) : new(-2f, 6f);
    private Vector2 ThirdVowPassSpot => Kr ? SecondWingsPartySpot : Vector2.Zero;
    private Vector2 ThirdVowRestSpot => Kr ? Vector2.Zero : new(0f, 9f);
    private Vector2 LastVowRestSpot => Kr ? new(0f, 6f) : new(0f, -5f);

    private static readonly PartyRole[] GroupOne = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];
    private static readonly PartyRole[] GroupTwo = [OffTank, ShieldHealer, MeleeDpsB, CasterDps];
    private static readonly PartyRole[] LineupPriority = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer, MainTank, OffTank];
    private static readonly Vector2 FrontPairSpot = new(0f, 7.7f);
    private static readonly Vector2 WestPairSpot = new(-5.5f, 18.3f);
    private static readonly Vector2 EastPairSpot = new(5f, 18.3f);
    private static readonly float[] KrPairColumnZ = [8.8f, 14.2f, 19.4f];
    private static readonly PartyRole[] KrLineTopToBottom = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer];
    private static readonly PartyRole[] KrSouthOutsideFirst = [MeleeDpsA, MeleeDpsB, CasterDps, PhysRangedDps, RegenHealer, ShieldHealer];
    private static readonly Vector2[] KrSouthEdgeSpots = [new(14.4f, 12f), new(10.6f, 15.8f), new(4.6f, 18.3f)];
    private const float NumberMark = 14.2f;
    private const float PairOffset = 0.4f;
    private static readonly Vector2 MainTankCornerSpot = new(-12.5f, -14.5f);
    private static readonly Vector2 OffTankCornerSpot = new(12.5f, -14.5f);
    private static readonly Vector2 SharedBusterSpot = new(0f, -9f);
    private static readonly float[] SpreadLineX = [-20f, -13.5f, -7f, -0.5f];
    private const float NearStackX = 7.5f;
    private const float WallStackX = 17f;
    private const float HotTailLineZ = 13f;
    private const float HotWingStripZ = 2f;
    private static readonly Vector2 SecondWyrmsbreathMainTankSpot = new(-14.8f, -12f);
    private static readonly Vector2 SecondWyrmsbreathOffTankSpot = new(14.3f, 12.1f);
    private static readonly Vector2 WaitForTheDivesSpot = new(0f, -8f);
    private const float DiveLaneStandX = 6.5f;
    private const float DiveLaneStandZ = -8f;
    private const float DiveTankX = 8f;
    private const float DiveTankZ = -20f;
    private static readonly Vector2 NorthWallSpot = new(0f, -20f);
    private static readonly PartyRole[] FiveNorthDpsPriority = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly Vector2 FiveNorthMiddleSpot = new(0f, -19.7f);
    private static readonly Vector2 FiveNorthInnerSpot = new(7.5f, -18.5f);
    private static readonly Vector2 FiveNorthOuterSpot = new(13.4f, -14.7f);
    private static readonly Vector2 OneSouthSpot = new(0f, 19.6f);
    private static readonly Vector2 FiveNorthMainTankSpot = new(15.6f, 12.2f);
    private static readonly Vector2 FiveNorthOffTankSpot = new(-16.2f, 11.6f);

    private static readonly Dictionary<PartyRole, Vector2> OceVowSpread = new()
    {
        [MainTank] = new(1.2f, 5.7f),
        [OffTank] = new(-2.1f, 5.7f),
        [RegenHealer] = new(-0.3f, 9.7f),
        [ShieldHealer] = new(-0.2f, 12.8f),
        [MeleeDpsA] = new(-19f, 19f),
        [MeleeDpsB] = new(10.7f, 11.7f),
        [PhysRangedDps] = new(19f, 19f),
        [CasterDps] = new(-13.8f, 10.6f),
    };

    private DsrP6DoubleDragonsState state = null!;
    private SimWorld world = null!;

    public void Run(DsrP6DoubleDragonsState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => AiMove.Create(PrePositionForTethers()).NaturalOrder());
        ai.Move(DsrP6DoubleDragonsScenario.TethersOut + 0.4f, () => AiMove.Create(PairUpWithOppositeTethers()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(DsrP6DoubleDragonsScenario.BreathsLand + 0.5f, () => AiMove.Create(layout == Layout.Oce ? DpsToTheEdgesSupportsMidForMortalVow() : SupportsPairUpMidDpsOutForMortalVow()).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.VowApplied + 0.4f, () => AiMove.Create(LightPartiesNorthAndSouth()).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.AkhAfahLands + 0.6f, () => AiMove.Create(Cluster(Vector2.Zero, Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.HallowedWingsCast + 0.4f, () => AiMove.Create(Cluster(new Vector2(0f, 6f * SafeWingSide), Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.NidhoggCauterizeCast + 0.3f, () => AiMove.Create(HallowedWingsSpots()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(DsrP6DoubleDragonsScenario.HallowedWingsLands + 0.8f, () => AiMove.Create(VowHolderMeetsTank(state.VowTarget, FirstVowTaker, FirstVowPassSpot, FirstVowRestSpot)).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.VowPasses[0] + 0.4f, () => AiMove.Create(Cluster(Vector2.Zero, Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.HraesvelgrCauterizeCast + 0.25f, () => AiMove.Create(Cluster(AkhMornPath()[0], Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f, sprint: true);
        for (var i = 0; i < DsrP6DoubleDragonsScenario.AkhMornHits.Length; i++)
        {
            var next = i + 1;
            ai.Move(DsrP6DoubleDragonsScenario.AkhMornHits[i] + 0.05f, () => AiMove.Create(Cluster(AkhMornPath()[next], Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f, sprint: true);
        }
        ai.Move(DsrP6DoubleDragonsScenario.FlameBlastCasts[2] + DsrP6DoubleDragonsScenario.FlameBlastDelay + 0.07f, () => AiMove.Create(LineUpForWrothFlames()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(DsrP6DoubleDragonsScenario.FlamesResolve + 0.15f, () => AiMove.Create(VowHolderMeetsTank(FirstVowTaker, VowHolderAfterWrothFlames, SecondVowPassSpot, SecondVowRestSpot)).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(DsrP6DoubleDragonsScenario.VowPasses[1] + 0.4f, () => AiMove.Create(Cluster(Vector2.Zero, Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f);

        ai.Move(DsrP6DoubleDragonsScenario.SecondHalfStart + 0.3f, () => AiMove.Create(Cluster(Vector2.Zero, Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.SecondAkhAfahCast + 0.4f, () => AiMove.Create(LightPartiesNorthAndSouth()).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.SecondAkhAfahLands + 0.6f, () => AiMove.Create(Cluster(Vector2.Zero, Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.SecondHotWingCast + 0.35f, () => AiMove.Create(SecondHallowedWingsSpots()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(DsrP6DoubleDragonsScenario.SecondHotWingLands + 0.6f, () => AiMove.Create(VowHolderMeetsTank(VowHolderAfterWrothFlames, ThirdVowHolder, ThirdVowPassSpot, ThirdVowRestSpot)).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(DsrP6DoubleDragonsScenario.VowPasses[2] + 0.4f, () => AiMove.Create(Cluster(new Vector2(0f, -3f), Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.SecondTethersOut + 0.4f, () => AiMove.Create(layout switch { Layout.NaPf => StaticSecondWyrmsbreathSpots(), Layout.Oce => OceStaticSecondWyrmsbreathSpots(), Layout.Kr => KrSecondWyrmsbreathSpots(), _ => FiveNorthOneSouthSpots() }).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(DsrP6DoubleDragonsScenario.SecondBreathsLand + 0.5f, () => AiMove.Create(WaitNorthForTheDives()).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.CauterizeCast + 0.1f, () => AiMove.Create(IntoTheOppositeElementsLane()).NaturalOrder(), jitter: 0f, sprint: true);
        if (layout == Layout.Oce || Kr) world.Events.Add(DsrP6DoubleDragonsScenario.CauterizeLands - 1.5f, InvulnBothTanksForCauterize);
        ai.Move(DsrP6DoubleDragonsScenario.CauterizeLands + 0.4f, () => AiMove.Create(Cluster(NorthWallSpot, Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f, sprint: true);
        ai.Move(DsrP6DoubleDragonsScenario.RevengeOfTheHorde - 0.6f, () => AiMove.Create(VowHolderMeetsTank(ThirdVowHolder, LastVowTaker, new Vector2(0f, -18f), LastVowRestSpot)).NaturalOrder(), jitter: 0f);
        ai.Move(DsrP6DoubleDragonsScenario.VowPasses[3] + 0.4f, () => AiMove.Create(Cluster(LastVowRestSpot, Enum.GetValues<PartyRole>())).NaturalOrder(), jitter: 0f);

        if (!automarkers) return;
        ai.Automarker(72.1f, WrothFlamesMarkers);
        ai.Automarker(93.4f, () => new Dictionary<PartyRole, Sign>());
    }

    private PartyRole LastVowTaker => layout switch
    {
        Layout.Oce => PhysRangedDps,
        Layout.Kr => ThirdVowHolder == PhysRangedDps ? CasterDps : PhysRangedDps,
        _ => CasterDps,
    };

    private PartyRole ThirdVowHolder => Kr ? RangedFreeForTheVow : state.VowTarget == MeleeDpsA ? MeleeDpsB : MeleeDpsA;

    private PartyRole RangedFreeForTheVow => state.VowTarget == PhysRangedDps ? CasterDps : PhysRangedDps;

    private float SecondWingsZ => (state.SecondWingsNorth ? 1f : -1f) * (state.SecondHotWing ? HotWingStripZ : HotTailLineZ);

    private Vector2 SecondWingsPartySpot => new(state.SecondPlumesNear ? -18f : 19f, SecondWingsZ);

    private Vector2?[] SecondHallowedWingsSpots()
    {
        var z = SecondWingsZ;
        var (wallTank, middleTank) = state.SecondPlumesNear ? (19.5f, 1.8f) : (-19.5f, 0.5f);
        var spots = Cluster(SecondWingsPartySpot, [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps]);
        spots[(int)MainTank] = new Vector2(Kr ? middleTank : wallTank, z);
        spots[(int)OffTank] = new Vector2(Kr ? wallTank : middleTank, z);
        return spots;
    }

    private Vector2?[] StaticSecondWyrmsbreathSpots()
    {
        var spots = new Vector2?[8];
        spots[(int)RegenHealer] = new Vector2(0f, -19.5f);
        spots[(int)CasterDps] = new Vector2(7.6f, -17.8f);
        spots[(int)MeleeDpsA] = new Vector2(2.1f, -9.3f);
        spots[(int)ShieldHealer] = new Vector2(0.1f, 19f);
        spots[(int)PhysRangedDps] = new Vector2(-7.5f, 18f);
        spots[(int)MeleeDpsB] = new Vector2(-2.75f, 9.7f);
        var sharedBuster = state.SecondGlow == BreathGlow.Both;
        spots[(int)MainTank] = sharedBuster ? new Vector2(-0.3f, 0f) : SecondWyrmsbreathMainTankSpot;
        spots[(int)OffTank] = sharedBuster ? new Vector2(0.3f, 0f) : SecondWyrmsbreathOffTankSpot;
        return spots;
    }

    private static Vector2?[] WaitNorthForTheDives()
    {
        var spots = Cluster(WaitForTheDivesSpot, [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps]);
        spots[(int)MainTank] = new Vector2(-4f, -14f);
        spots[(int)OffTank] = new Vector2(4f, -14f);
        return spots;
    }

    private Vector2?[] IntoTheOppositeElementsLane()
    {
        var nidhoggSide = state.NidhoggCauterizesWest ? -1f : 1f;
        var frozen = state.HraesvelgrTethersAt(1).ToArray();
        var burning = state.NidhoggTethersAt(1).ToArray();
        var spots = Cluster(new Vector2(nidhoggSide * DiveLaneStandX, DiveLaneStandZ), frozen);
        var hraesvelgrLane = Cluster(new Vector2(-nidhoggSide * DiveLaneStandX, DiveLaneStandZ), burning);
        foreach (var role in burning) spots[(int)role] = hraesvelgrLane[(int)role];
        spots[(int)MainTank] = new Vector2(-DiveTankX, DiveTankZ);
        spots[(int)OffTank] = new Vector2(DiveTankX, DiveTankZ);
        return spots;
    }

    private Vector2?[] OceStaticSecondWyrmsbreathSpots()
    {
        var spots = StaticSecondWyrmsbreathSpots();
        (spots[(int)RegenHealer], spots[(int)ShieldHealer]) = (spots[(int)ShieldHealer], spots[(int)RegenHealer]);
        (spots[(int)MeleeDpsA], spots[(int)MeleeDpsB]) = (spots[(int)MeleeDpsB], spots[(int)MeleeDpsA]);
        return spots;
    }

    private Vector2?[] KrSecondWyrmsbreathSpots() =>
        state.ChosenSecondWyrmsbreath == KrSecondWyrmsbreath.SouthThreeAndThree ? SouthThreeAndThreeTanksNorth() : KrStaticSecondWyrmsbreathSpots();

    private Vector2?[] KrStaticSecondWyrmsbreathSpots()
    {
        var spots = StaticSecondWyrmsbreathSpots();
        (spots[(int)CasterDps], spots[(int)ShieldHealer]) = (spots[(int)ShieldHealer], spots[(int)CasterDps]);
        (spots[(int)MeleeDpsA], spots[(int)MeleeDpsB]) = (spots[(int)MeleeDpsB], spots[(int)MeleeDpsA]);
        spots[(int)OffTank] = SecondWyrmsbreathOffTankSpot;
        if (state.SecondGlow == BreathGlow.Both) spots[(int)MainTank] = SecondWyrmsbreathOffTankSpot + new Vector2(-0.8f, -0.6f);
        return spots;
    }

    private Vector2?[] SouthThreeAndThreeTanksNorth()
    {
        var spots = new Vector2?[8];
        var east = KrSouthOutsideFirst.Where(state.SecondNidhoggTethers.Contains).ToArray();
        var west = KrSouthOutsideFirst.Except(east).ToArray();
        for (var i = 0; i < east.Length; i++) spots[(int)east[i]] = KrSouthEdgeSpots[i];
        for (var i = 0; i < west.Length; i++) spots[(int)west[i]] = KrSouthEdgeSpots[i] with { X = -KrSouthEdgeSpots[i].X };
        TanksNorthOffTankFixed(spots, state.SecondGlow);
        return spots;
    }

    private static void TanksNorthOffTankFixed(Vector2?[] spots, BreathGlow glow)
    {
        spots[(int)OffTank] = OffTankCornerSpot;
        spots[(int)MainTank] = glow == BreathGlow.Both ? OffTankCornerSpot + new Vector2(-0.8f, 0.6f) : MainTankCornerSpot;
    }

    private void InvulnBothTanksForCauterize()
    {
        foreach (var role in new[] { MainTank, OffTank })
            if (world.Party.Get(role) is { } tank && tank.IsAlive() && world.Party.IsBotDriven(tank))
                DamageSolver.GiveBotInvuln(tank, 4f);
    }

    private static Vector2?[] DpsToTheEdgesSupportsMidForMortalVow()
    {
        var spots = new Vector2?[8];
        foreach (var (role, spot) in OceVowSpread) spots[(int)role] = spot;
        return spots;
    }

    private static Vector2?[] SupportsPairUpMidDpsOutForMortalVow()
    {
        var spots = new Vector2?[8];
        spots[(int)MainTank] = new Vector2(-0.8f, -2.9f);
        spots[(int)OffTank] = new Vector2(0.8f, -2.9f);
        spots[(int)RegenHealer] = new Vector2(-0.9f, 4.4f);
        spots[(int)ShieldHealer] = new Vector2(0.9f, 4.4f);
        spots[(int)MeleeDpsA] = new Vector2(-6.7f, 1.2f);
        spots[(int)MeleeDpsB] = new Vector2(8.2f, 2.1f);
        spots[(int)PhysRangedDps] = new Vector2(-6.9f, 10.8f);
        spots[(int)CasterDps] = new Vector2(8.4f, 11.5f);
        return spots;
    }

    private Vector2?[] FiveNorthOneSouthSpots()
    {
        var spots = new Vector2?[8];
        var nidhoggTethers = state.NidhoggTethersAt(1);
        var healersSplit = nidhoggTethers.Contains(RegenHealer) != nidhoggTethers.Contains(ShieldHealer);
        spots[(int)RegenHealer] = OneSouthSpot;
        var stretchedEast = FiveNorthDpsPriority.Where(nidhoggTethers.Contains).ToList();
        var stretchedWest = FiveNorthDpsPriority.Where(r => !nidhoggTethers.Contains(r)).ToList();
        if (healersSplit)
            spots[(int)ShieldHealer] = FiveNorthMiddleSpot;
        else
        {
            var crowded = stretchedEast.Count > stretchedWest.Count ? stretchedEast : stretchedWest;
            spots[(int)crowded[^1]] = FiveNorthMiddleSpot;
            crowded.RemoveAt(crowded.Count - 1);
            (nidhoggTethers.Contains(ShieldHealer) ? stretchedEast : stretchedWest).Add(ShieldHealer);
        }
        StretchAcross(spots, stretchedEast, 1f);
        StretchAcross(spots, stretchedWest, -1f);
        var sharedBuster = state.SecondGlow == BreathGlow.Both;
        spots[(int)MainTank] = sharedBuster ? new Vector2(-0.3f, 0f) : FiveNorthMainTankSpot;
        spots[(int)OffTank] = sharedBuster ? new Vector2(0.3f, 0f) : FiveNorthOffTankSpot;
        return spots;
    }

    private static void StretchAcross(Vector2?[] spots, IReadOnlyList<PartyRole> side, float sx)
    {
        Vector2[] outerThenInner = [FiveNorthOuterSpot, FiveNorthInnerSpot];
        for (var i = 0; i < side.Count; i++)
            spots[(int)side[i]] = outerThenInner[i] with { X = sx * outerThenInner[i].X };
    }

    private Vector2?[] PrePositionForTethers()
    {
        var spots = new Vector2?[8];
        spots[(int)MainTank] = new Vector2(-2f, -3f);
        spots[(int)OffTank] = new Vector2(2f, -3f);
        if (Kr)
        {
            for (var i = 0; i < KrLineTopToBottom.Length; i++) spots[(int)KrLineTopToBottom[i]] = new Vector2(0f, 2.2f + 2.3f * i);
            return spots;
        }
        Place(spots, new Vector2(0f, 5f), MeleeDpsA, MeleeDpsB);
        if (layout != Layout.Lpdu)
        {
            Place(spots, new Vector2(-5f, 14f), RegenHealer, PhysRangedDps);
            Place(spots, new Vector2(5f, 14f), ShieldHealer, CasterDps);
        }
        else
        {
            Place(spots, new Vector2(-5f, 14f), RegenHealer, ShieldHealer);
            Place(spots, new Vector2(5f, 14f), PhysRangedDps, CasterDps);
        }
        return spots;
    }

    private Vector2?[] PairsInAColumnTanksNorth()
    {
        bool Fire(PartyRole role) => state.NidhoggTethers.Contains(role);
        var flexes = KrLineTopToBottom.Where(r => r is not (MeleeDpsA or ShieldHealer)).ToList();
        var top = flexes.First(r => Fire(r) != Fire(MeleeDpsA));
        var bottom = flexes.Last(r => r != top && Fire(r) != Fire(ShieldHealer));
        var middle = flexes.Where(r => r != top && r != bottom).ToArray();
        PartyRole[][] pairs = [[MeleeDpsA, top], middle, [ShieldHealer, bottom]];
        var spots = new Vector2?[8];
        for (var i = 0; i < pairs.Length; i++)
            foreach (var role in pairs[i])
                spots[(int)role] = new Vector2(StandAwayFromYourDragon(role), KrPairColumnZ[i]);
        TanksNorthOffTankFixed(spots, state.Glow);
        return spots;
    }

    private Vector2?[] PairUpWithOppositeTethers()
    {
        if (Kr) return PairsInAColumnTanksNorth();
        var anchors = layout switch
        {
            Layout.NaPf => new[] { MeleeDpsA, RegenHealer, ShieldHealer },
            Layout.Oce => new[] { MeleeDpsA, RegenHealer, CasterDps },
            _ => new[] { MeleeDpsA, RegenHealer, PhysRangedDps },
        };
        var flexes = layout switch
        {
            Layout.NaPf => new[] { MeleeDpsB, PhysRangedDps, CasterDps },
            Layout.Oce => new[] { MeleeDpsB, PhysRangedDps, ShieldHealer },
            _ => new[] { MeleeDpsB, ShieldHealer, CasterDps },
        };
        var pairSpots = new[] { FrontPairSpot, WestPairSpot, EastPairSpot };
        SwapFlexesSoEachPairHoldsBothElements(anchors, flexes);
        var spots = new Vector2?[8];
        for (var i = 0; i < anchors.Length; i++)
        {
            spots[(int)anchors[i]] = pairSpots[i] + new Vector2(StandAwayFromYourDragon(anchors[i]), 0f);
            spots[(int)flexes[i]] = pairSpots[i] + new Vector2(StandAwayFromYourDragon(flexes[i]), 0f);
        }
        var sharedBuster = state.Glow == BreathGlow.Both;
        spots[(int)MainTank] = sharedBuster ? SharedBusterSpot + new Vector2(-0.3f, 0f) : MainTankCornerSpot;
        spots[(int)OffTank] = sharedBuster ? SharedBusterSpot + new Vector2(0.3f, 0f) : OffTankCornerSpot;
        return spots;
    }

    private void SwapFlexesSoEachPairHoldsBothElements(PartyRole[] anchors, PartyRole[] flexes)
    {
        bool Fire(PartyRole role) => state.NidhoggTethers.Contains(role);
        for (var i = 0; i < anchors.Length; i++)
        {
            if (Fire(anchors[i]) != Fire(flexes[i])) continue;
            for (var j = i + 1; j < anchors.Length; j++)
            {
                if (Fire(anchors[j]) != Fire(flexes[j]) || Fire(flexes[j]) == Fire(flexes[i])) continue;
                (flexes[i], flexes[j]) = (flexes[j], flexes[i]);
                break;
            }
        }
    }

    private float StandAwayFromYourDragon(PartyRole role) => state.NidhoggTethers.Contains(role) ? PairOffset : -PairOffset;

    private static Vector2?[] LightPartiesNorthAndSouth()
    {
        var spots = Cluster(new Vector2(0f, -5.5f), GroupOne);
        var south = Cluster(new Vector2(0f, 6f), GroupTwo);
        foreach (var role in GroupTwo) spots[(int)role] = south[(int)role];
        return spots;
    }

    private float SafeWingSide => state.WingsNorth ? 1f : -1f;

    private float SafeDiveSide => state.NidhoggDivesEast ? -1f : 1f;

    private Vector2?[] HallowedWingsSpots()
    {
        var sz = SafeWingSide;
        var east = SafeDiveSide > 0f;
        var (mainTank, offTank, party) = (state.PlumesNear, east) switch
        {
            (true, false) => (new Vector2(-2.5f, 2.5f), new Vector2(-2.5f, 19.5f), new Vector2(-17f, 11f)),
            (true, true) => (new Vector2(19.5f, 2.5f), new Vector2(19.5f, 15f), new Vector2(3f, 4.5f)),
            (false, false) => (new Vector2(-19.5f, 2.5f), new Vector2(-19.5f, 19f), new Vector2(-2.5f, 7f)),
            _ => (new Vector2(2.5f, 2.5f), new Vector2(2.5f, 19f), new Vector2(19f, 7f)),
        };
        var spots = Cluster(party with { Y = party.Y * sz }, [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps]);
        var (centreTank, wallTank) = layout == Layout.Oce ? (OffTank, MainTank) : (MainTank, OffTank);
        spots[(int)centreTank] = mainTank with { Y = mainTank.Y * sz };
        spots[(int)wallTank] = offTank with { Y = offTank.Y * sz };
        return spots;
    }

    private static Vector2?[] VowHolderMeetsTank(PartyRole holder, PartyRole taker, Vector2 passSpot, Vector2 restSpot)
    {
        var rest = Enum.GetValues<PartyRole>().Where(r => r != holder && r != taker).ToArray();
        var spots = Cluster(restSpot, rest);
        spots[(int)holder] = passSpot + new Vector2(-0.3f, 0f);
        spots[(int)taker] = passSpot + new Vector2(0.3f, 0f);
        return spots;
    }

    private bool CrossRoute => Kr && state.ChosenAkhMornRoute == KrAkhMornRoute.Cross;

    private (int X, int Z) AkhMornTravel => CrossRoute ? state.SecondSetCorner : (-StartCorner().X, -StartCorner().Z);

    private List<Vector2> DiagonalRoute()
    {
        var (cx, cz) = StartCorner();
        Vector2 At(float x, float z) => new(cx * x, cz * z);
        return [At(19.3f, 19f), At(11.5f, 19f), At(11.5f, 19f), At(3.2f, 17f), Vector2.Zero];
    }

    private List<Vector2> CrossingRoute()
    {
        var (tx, tz) = state.ThirdSetCorner;
        var start = state.HraesvelgrLane == 0 ? new Vector2(20f * tx, 0f) : new Vector2(-2f * state.HraesvelgrLane, 20f * tz);
        var besideTheFirstOrbs = state.HraesvelgrLane == 0 ? new Vector2(20f * tx, 10.8f * tz) : new Vector2(10.8f * tx, 19.5f * tz);
        return [start, besideTheFirstOrbs, new(10.8f * tx, 10.8f * tz), new(2.5f * tx, 2.5f * tz), Vector2.Zero];
    }

    private (int X, int Z) StartCorner() => Kr && state.HraesvelgrLane == 0 ? state.ThirdSetCorner : (HraesvelgrDivesThroughNidhogg ? 1 : -1, -state.SecondSetCorner.Z);

    private bool HraesvelgrDivesThroughNidhogg => state.HraesvelgrLane < 0;

    private List<Vector2> AkhMornPath()
    {
        if (Kr) return CrossRoute ? CrossingRoute() : DiagonalRoute();
        var (cx, cz) = StartCorner();
        Vector2 At(float x, float z) => new(cx * x, cz * z);
        return [At(19.5f, 14f), At(17f, 14f), At(11.5f, 14f), At(3f, 12.5f), Vector2.Zero];
    }

    private Vector2?[] SpreadsLeftStacksRightOfTheTravel()
    {
        var spots = new Vector2?[8];
        var z = state.HotWing ? 0f : HotTailLineZ * AkhMornTravel.Z;
        foreach (var (role, sign) in WrothFlamesMarkers()) spots[(int)role] = new Vector2(-AkhMornTravel.Z * LineupXOf(sign), z);
        return spots;
    }

    private Vector2?[] SpreadsInTheFarCornerStacksBehindThem()
    {
        var (sx, sz) = AkhMornTravel;
        var spots = new Vector2?[8];
        foreach (var (role, sign) in WrothFlamesMarkers())
        {
            var fromTheWall = sign switch
            {
                Sign.Attack1 or Sign.Attack2 => 20f,
                Sign.Attack3 or Sign.Attack4 => 13.7f,
                Sign.Bind1 or Sign.Bind2 => 7.2f,
                _ => 0.5f,
            };
            var row = sign switch { Sign.Attack1 or Sign.Attack3 => 2.8f, Sign.Attack2 or Sign.Attack4 => -2.8f, _ => 0f };
            spots[(int)role] = new Vector2(sx * fromTheWall, state.HotWing ? row : sz * (16f + row));
        }
        return spots;
    }

    private Vector2?[] LineUpForWrothFlames()
    {
        if (Kr) return CrossRoute ? SpreadsInTheFarCornerStacksBehindThem() : SpreadsLeftStacksRightOfTheTravel();
        var z = state.HotWing ? 0f : HotTailLineZ;
        var spots = new Vector2?[8];
        foreach (var (role, sign) in WrothFlamesMarkers()) spots[(int)role] = new Vector2(LineupXOf(sign), z);
        return spots;
    }

    private Dictionary<PartyRole, Sign> WrothFlamesMarkers()
    {
        var markers = new Dictionary<PartyRole, Sign>();
        HandOut(LineupPriority.Where(state.Spreads.Contains), Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4);
        HandOut(LineupPriority.Where(state.Stacks.Contains), Kr ? [Sign.Bind1, Sign.Ignore1] : [Sign.Ignore1, Sign.Bind1]);
        HandOut(LineupPriority.Where(r => !state.Spreads.Contains(r) && !state.Stacks.Contains(r)), Kr ? [Sign.Bind2, Sign.Ignore2] : [Sign.Ignore2, Sign.Bind2]);
        return markers;

        void HandOut(IEnumerable<PartyRole> roles, params Sign[] signs)
        {
            foreach (var (role, sign) in roles.Zip(signs)) markers[role] = sign;
        }
    }

    private static float LineupXOf(Sign sign) => sign switch
    {
        Sign.Ignore1 => NearStackX,
        Sign.Ignore2 => NearStackX + 0.5f,
        Sign.Bind1 => WallStackX,
        Sign.Bind2 => WallStackX + 0.5f,
        _ => SpreadLineX[sign - Sign.Attack1],
    };

    private static void Place(Vector2?[] spots, Vector2 at, params PartyRole[] roles)
    {
        foreach (var role in roles) spots[(int)role] = at;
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
