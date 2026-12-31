using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Legacy;

namespace AsuMech.Scenarios.Dsr.P1Knights;

public sealed class DsrP1KnightsAi(DsrStrat strat = DsrStrat.Naur) : IScenarioAi<DsrP1KnightsState>, IDsrStrat
{
    public string Name => strat switch
    {
        DsrStrat.Oce => "OCE (PF)",
        DsrStrat.Lpdu => "LPDU (PF)",
        DsrStrat.Kr => "KR · 09STOP",
        _ => "Toolbox (PF)",
    };

    public DsrWaymarks Waymarks => DsrWaymarks.For(strat);

    private PartyRole AdelphelTank => strat == DsrStrat.Oce ? PartyRole.OffTank : PartyRole.MainTank;

    private PartyRole GrinnauxTank => strat == DsrStrat.Oce ? PartyRole.MainTank : PartyRole.OffTank;

    private IReadOnlyList<Waymark> KnightsWaymarks => Waymarks.Knights;

    private const float CardinalChainStart = 1.5f;
    private const float DiagonalChainStart = 2.5f;
    private const float SafeQuadrantRadius = 14.1f;
    private const float ExecutionBaitRadius = 21.9f;
    private const float FullDimensionRadius = 9f;

    private static readonly WaymarkSlot[] NumberMarkers = [WaymarkSlot.Two, WaymarkSlot.Three, WaymarkSlot.One, WaymarkSlot.Four];
    private static readonly WaymarkSlot[] LetterMarkers = [WaymarkSlot.B, WaymarkSlot.C, WaymarkSlot.A, WaymarkSlot.D];
    private static readonly float[] BrightwingBaits = [128.16f, 133.20f, 138.23f, 143.27f];

    private static readonly Vector2 PrisonStackOffset = new(0f, 1f);
    private static readonly Vector2 PrisonEastDropOffset = new(6f, 0f);
    private static readonly Vector2 PrisonWestDropOffset = new(-5.5f, 2.5f);
    private static readonly Vector2[] BrightwingBaitOffsets = [new(1.2f, 7f), new(-1.2f, 7f)];

    private const float KrSafeQuadrantRadius = 16f;
    private const float KrExecutionBaitRadius = 16.8f;
    private static readonly Vector2 KrPrisonStackOffset = new(-6.3f, 1.5f);
    private static readonly Vector2[] KrBrightwingBaitOffsets = [new(3.7f, 5.1f), new(0f, 8.3f)];
    private static readonly Vector2[] KrSkyblindDropOffsets = [new(0f, -7.4f), new(0f, -1.7f), new(1.3f, -7.4f), new(0.6f, 8f)];

    private bool Kr => strat == DsrStrat.Kr;

    private WaymarkSlot[] NorthPreyMarkers => Kr ? LetterMarkers : NumberMarkers;

    private WaymarkSlot[] SouthPreyMarkers => Kr ? NumberMarkers : LetterMarkers;

    private Vector2 PrisonStack => Kr ? KrPrisonStackOffset : PrisonStackOffset;

    private Vector2[] BrightwingBaitSpots => Kr ? KrBrightwingBaitOffsets : BrightwingBaitOffsets;

    internal Vector2 SkyblindDrop(int pair) => Kr ? KrSkyblindDropOffsets[pair] : pair % 2 == 0 ? PrisonEastDropOffset : PrisonWestDropOffset;

    private Vector2 SkyblindPairSpacing => Kr ? new Vector2(0.4f, 0f) : new Vector2(0f, 0.8f);

    private DsrP1KnightsState state = null!;
    private SimWorld world = null!;

    public void Run(DsrP1KnightsState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => AiMove.Create(TanksNorthPartySouth()).NaturalOrder());
        world.Events.Add(14.5f, GrinnauxTankWalksThroughShieldBashTether);
        ai.Move(16.4f, () => AiMove.Create(GrinnauxTankNorthPartyStacksSouth()).NaturalOrder());
        ai.Move(25.0f, () => AiMove.Create(TanksNorthPartySouth()).NaturalOrder());

        ai.Move(35.0f, () => AiMove.Create(PreySpreadAndStack(state.FirstSlashTargets, NorthPreyMarkers, new Vector2(0f, 4.5f))).NaturalOrder(), jitter: 0f);
        ai.Move(41.2f, () => AiMove.Create(PreySpreadAndStack(state.SecondSlashTargets, SouthPreyMarkers, new Vector2(0f, -4.5f))).NaturalOrder(), jitter: 0f);
        ai.Move(48.6f, () => AiMove.Create(TanksNorthPartySouth()).NaturalOrder());
        ai.Move(50.9f, () => AiMove.Create(GroupOppositeAdelphel()).NaturalOrder());
        ai.Move(59.2f, () => AiMove.Create(GroupInSafeQuadrantAdelphelTankPastThem()).NaturalOrder());
        if (Kr) ai.Move(62.7f, () => AiMove.Create(AdelphelTankFollowsTheCircleOnceTheSpheresAreGone()).NaturalOrder(), jitter: 0f, arrivalTime: 64.5f);
        world.Events.Add(63.8f, InvulnAdelphelTankForExecution);
        ai.Move(66.0f, () => AiMove.Create(TanksNorthPartySouth()).NaturalOrder());

        ai.Move(77.2f, () => AiMove.Create(ChainStartsAroundGrinnaux()).NaturalOrder(), jitter: 0f);
        ai.Move(85.6f, () => AiMove.Create(TanksNorthPartySouth()).NaturalOrder());
        ai.Move(95.4f, () => AiMove.Create(state.SecondDimension == Dimension.Empty ? TanksNorthPartySouth() : MaxMeleeAroundGrinnaux()).NaturalOrder());
        ai.Move(100.4f, () => AiMove.Create(TanksNorthPartySouth()).NaturalOrder());

        ai.Move(109.5f, () => AiMove.Create(StackInPrison()).NaturalOrder());
        for (var pair = 0; pair < BrightwingBaits.Length; pair++)
        {
            var bait = BrightwingBaits[pair];
            var roles = DsrP1KnightsState.BrightwingPairs[pair];
            var drop = SkyblindDrop(pair);
            ai.Move(bait - 3f, () => AiMove.Create(PairBaitsBrightwing(roles)).NaturalOrder(), jitter: 0.1f);
            ai.Move(bait + 0.4f, () => AiMove.Create(PairCarriesSkyblindOut(roles, drop)).NaturalOrder(), jitter: 0.1f);
            ai.Move(bait + 5.7f, () => AiMove.Create(PairReturnsBehindCharibert(roles)).NaturalOrder(), jitter: 0.1f);
        }
        ai.Move(149.0f, () => AiMove.Create(MainTankNorthForThordan()).NaturalOrder());
    }

    private void InvulnAdelphelTankForExecution()
    {
        if (world.Party.Get(AdelphelTank) is { } tank && tank.IsAlive() && world.Party.IsBotDriven(tank))
            DamageSolver.GiveBotInvuln(tank, 10f);
    }

    private void GrinnauxTankWalksThroughShieldBashTether()
    {
        if (world.Party.Get(GrinnauxTank) is not { } tank || !world.Party.IsBotDriven(tank)) return;
        var walk = state.LivePlan.Decide(0f, () => AiMove.Create(GrinnauxTankIntoTheShieldBashTether(tank)).NaturalOrder());
        if (walk[(int)GrinnauxTank] is { } spot) tank.MoveTo(new Vector3(spot.X, 0f, spot.Y), 6.5f);
    }

    private Vector2?[] GrinnauxTankIntoTheShieldBashTether(SimCharacter tank)
    {
        var spots = new Vector2?[8];
        if (state.ShieldBashTether?.B is { } holder && holder != tank)
            spots[(int)GrinnauxTank] = new Vector2(holder.Position.X * 0.5f, holder.Position.Z * 0.5f);
        return spots;
    }

    private static Vector2?[] TanksNorthPartySouth() =>
    [
        new(-0.8f, -4f),
        new(0.8f, -4f),
        new(-1f, 4f),
        new(1f, 4f),
        new(-1.5f, 3.2f),
        new(1.5f, 3.2f),
        new(-1f, 5f),
        new(1f, 5f),
    ];

    private Vector2?[] GrinnauxTankNorthPartyStacksSouth()
    {
        var spots = Enumerable.Repeat<Vector2?>(new Vector2(0f, 3.5f), 8).ToArray();
        spots[(int)GrinnauxTank] = new Vector2(0f, -4f);
        spots[(int)AdelphelTank] = new Vector2(-3f, -4f);
        return spots;
    }

    private Vector2?[] PreySpreadAndStack(IReadOnlyList<PartyRole> prey, WaymarkSlot[] markers, Vector2 stack)
    {
        var spots = Enumerable.Repeat<Vector2?>(stack, 8).ToArray();
        for (var i = 0; i < prey.Count; i++)
            spots[(int)prey[i]] = Flat(KnightsWaymarks.First(w => w.Slot == markers[i]).Offset);
        return spots;
    }

    private Vector2?[] GroupOppositeAdelphel()
    {
        var opposite = Flat(DsrConstants.AtBearing(state.AdelphelLandingBearing + 180f, 5f));
        return Enumerable.Repeat<Vector2?>(opposite, 8).ToArray();
    }

    private Vector2?[] GroupInSafeQuadrantAdelphelTankPastThem()
    {
        var bearing = state.SafeQuadrantBearing();
        var spots = Enumerable.Repeat<Vector2?>(Flat(DsrConstants.AtBearing(bearing, Kr ? KrSafeQuadrantRadius : SafeQuadrantRadius)), 8).ToArray();
        if (!Kr) spots[(int)AdelphelTank] = Flat(DsrConstants.AtBearing(bearing, ExecutionBaitRadius));
        return spots;
    }

    private Vector2?[] AdelphelTankFollowsTheCircleOnceTheSpheresAreGone()
    {
        var spots = new Vector2?[8];
        spots[(int)AdelphelTank] = Flat(DsrConstants.AtBearing(state.AdelphelFirstDashBearing, KrExecutionBaitRadius));
        return spots;
    }

    public float ChainBearing(DsrP1KnightsState symbols, PartyRole role) => symbols.Symbols[role] switch
    {
        ChainSymbol.Cross => DsrP1KnightsState.IsTank(role) ? 0f : 180f,
        ChainSymbol.Square => DsrP1KnightsState.IsTank(role) ? 45f : 225f,
        ChainSymbol.Triangle => DsrP1KnightsState.IsHealer(role) ? 135f : 315f,
        _ => TakesEastCircle(symbols, role) ? 90f : 270f,
    };

    private bool TakesEastCircle(DsrP1KnightsState symbols, PartyRole role)
    {
        var partner = symbols.Symbols.First(kv => kv.Value == ChainSymbol.Circle && kv.Key != role).Key;
        if (Kr) return role > partner;
        if (DsrP1KnightsState.IsMelee(role) != DsrP1KnightsState.IsMelee(partner)) return DsrP1KnightsState.IsMelee(role);
        return role < partner;
    }

    private Vector2?[] ChainStartsAroundGrinnaux()
    {
        var spots = new Vector2?[8];
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            var bearing = ChainBearing(state, role);
            var radius = bearing % 90f == 0f ? CardinalChainStart : DiagonalChainStart;
            spots[(int)role] = Flat(DsrConstants.AtBearing(bearing, radius));
        }
        return spots;
    }

    private static Vector2?[] MaxMeleeAroundGrinnaux()
    {
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = new Vector2(-1f, -FullDimensionRadius);
        spots[(int)PartyRole.OffTank] = new Vector2(1f, -FullDimensionRadius);
        float[] southBearings = [165f, 195f, 150f, 210f, 175f, 185f];
        PartyRole[] rest = [PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];
        for (var i = 0; i < rest.Length; i++)
            spots[(int)rest[i]] = Flat(DsrConstants.AtBearing(southBearings[i], FullDimensionRadius));
        return spots;
    }

    private static Vector2 InPrison(Vector2 offset) => Flat(DsrP1KnightsState.PrisonCentre) + offset;

    internal Vector2?[] StackInPrison() => Enumerable.Repeat<Vector2?>(InPrison(PrisonStack), 8).ToArray();

    internal Vector2?[] PairReturnsBehindCharibert(PartyRole[] pair)
    {
        var spots = new Vector2?[8];
        foreach (var role in pair) spots[(int)role] = InPrison(PrisonStack);
        return spots;
    }

    internal Vector2?[] PairBaitsBrightwing(PartyRole[] pair)
    {
        var spots = new Vector2?[8];
        spots[(int)pair[0]] = InPrison(BrightwingBaitSpots[0]);
        spots[(int)pair[1]] = InPrison(BrightwingBaitSpots[1]);
        return spots;
    }

    internal Vector2?[] PairCarriesSkyblindOut(PartyRole[] pair, Vector2 drop)
    {
        var spots = new Vector2?[8];
        spots[(int)pair[0]] = InPrison(drop - SkyblindPairSpacing);
        spots[(int)pair[1]] = InPrison(drop + SkyblindPairSpacing);
        return spots;
    }

    private static Vector2?[] MainTankNorthForThordan()
    {
        var spots = Enumerable.Repeat<Vector2?>(new Vector2(0f, 5f), 8).ToArray();
        spots[(int)PartyRole.MainTank] = new Vector2(0f, -6f);
        spots[(int)PartyRole.OffTank] = new Vector2(1.5f, -5f);
        return spots;
    }

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
}
