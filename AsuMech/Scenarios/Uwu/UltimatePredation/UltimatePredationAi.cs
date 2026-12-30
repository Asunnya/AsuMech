using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Uwu.UwuConstants;

namespace AsuMech.Scenarios.Uwu.UltimatePredation;

public class UltimatePredationAi(bool lpdu = false, bool kr = false) : IScenarioAi<UltimatePredationState>
{
    public static UltimatePredationAi Lpdu => new(lpdu: true);
    public static UltimatePredationAi Kr => new(kr: true);

    public string Name => kr ? "KR" : lpdu ? "EU · LPDU" : "NAUR";
    public string Group => kr ? "KR" : lpdu ? "EU" : "NA";

    private UltimatePredationState state = null!;

    // Resolves this run's three safe-spot tie-breaks unconditionally, so LastState always has
    // them ready to broadcast even when the host runs no bots itself. Idempotent, so calling this
    // before a real bot's own Run never re-rolls.
    public void ResolveSafeSpots(UltimatePredationState state)
    {
        // Mirrors Run's own first line -- DeleteUnsafeFirstSet/DeleteUnsafeSecondSet read the
        // instance field (not a parameter), and this is called on a fresh, throwaway
        // UltimatePredationAi() instance whose field was never otherwise set.
        this.state = state;
        PickDodgeRoute();
    }

    public void Run(UltimatePredationState state, SimWorld world)
    {
        this.state = state;

        var ai = new AiManager(world);
        PickDodgeRoute();
        var safeCardinal = state.ResolvedSafeCardinal!.Value;
        var safeFirstSet = state.ResolvedSafeFirstSet!.Value;
        var safeSecondSet = state.ResolvedSafeSecondSet!.Value;

        ai.Move(0.5f, () => AiMove.All(Vector2.Zero), jitter: 1.5f);
        ai.Move(15f, () => AiMove.All(safeCardinal.Position2), jitter: 0.25f);
        ai.Move(19f, () => AiMove.All(safeFirstSet.Position2), jitter: 0.125f);
        ai.Move(20.5f, () => AiMove.All(safeSecondSet.Position2), jitter: 0);
        if (kr)
        {
            SpendTheAftermathSouth(ai);
            return;
        }
        ai.Move(26f, PostDodges, jitter: 0.25f);
        ai.Move(37.5f, EruptionBaits1, jitter: 0.25f);
        ai.Move(39.25f, EruptionBaits2, jitter: 0.25f);
        ai.Move(41.45f, EruptionBaits3, jitter: 0.25f);
        ai.Move(43.25f, EruptionBaits4, jitter: 0.25f);
        ai.Move(45.35f, () => AiMove.All(new(0, -8.9f)), jitter: 0.25f);
        ai.Move(54f, () => AiMove.All(new(0, -18)), jitter: 0.25f);
        ai.Move(55.75f, UltimaLandslideDodge, jitter: 0.125f);
        ai.Move(58f, () => AiMove.All(new(0, -18)), jitter: 0.25f);
        ai.Move(60f, PartySplit, jitter: 0.25f);
        ai.Move(73.5f, PartySplitFeatherRain, jitter: 0.5f);
        ai.Move(77f, PartySplit, jitter: 0.25f);
    }

    private void SpendTheAftermathSouth(AiManager ai)
    {
        ai.Move(26f, PartySouthOfUltimaRangedFurtherOut, jitter: 0.25f);
        ai.Move(37.5f, () => RangedBaitTogether(new(0f, 16.5f)), jitter: 0.25f);
        ai.Move(39.25f, () => RangedBaitTogether(new(-9f, 12f)), jitter: 0.25f);
        ai.Move(41.45f, () => RangedBaitTogether(new(-14.5f, 4f)), jitter: 0.25f);
        ai.Move(43.25f, () => RangedBaitTogether(new(-14f, -5f)), jitter: 0.25f);
        ai.Move(45.35f, PartyDueSouthRangedBackThroughTheCentre, jitter: 0.25f);
        ai.Move(47.4f, () => AiMove.All(new(0f, 8.9f)), jitter: 0.25f);
        ai.Move(54f, () => AiMove.All(new(0f, 18f)), jitter: 0.25f);
        ai.Move(55.75f, DodgeTheLandslideSouthOnTitansSide, jitter: 0.125f);
        ai.Move(58f, () => AiMove.All(new(0f, 18f)), jitter: 0.25f);
        ai.Move(60f, () => PartySouthWestMainTankSouthEast(new(-5f, 14f), new(5f, 12f)), jitter: 0.25f);
        ai.Move(73.5f, () => PartySouthWestMainTankSouthEast(new(-5f, 7.5f), new(5f, 7.5f)), jitter: 0.5f);
        ai.Move(77f, () => PartySouthWestMainTankSouthEast(new(-5f, 14f), new(5f, 12f)), jitter: 0.25f);
    }

    private static IAiMove PartySouthOfUltimaRangedFurtherOut() => AiMove.Create(
        new(1.5f, 7.8f),
        new(0f, 6f),
        new(0f, 6f),
        new(0f, 6f),
        new(0f, 6f),
        new(0f, 6f),
        new(0f, 14f),
        new(0f, 14f)
    ).NaturalOrder();

    private static IAiMove PartyDueSouthRangedBackThroughTheCentre()
    {
        Vector2 party = new(0f, 8.9f), centre = new(-2f, -2f);
        return AiMove.Create(party, party, party, party, party, party, centre, centre).NaturalOrder();
    }

    private static IAiMove RangedBaitTogether(Vector2 spot) => AiMove.Create(
        null, null, null, null, null, null,
        spot + new Vector2(-0.4f, 0f),
        spot + new Vector2(0.4f, 0f)
    ).NaturalOrder();

    private IAiMove DodgeTheLandslideSouthOnTitansSide() =>
        AiMove.All(new(state.ScenarioObjects.Titan!.Position.X < 0f ? -3.75f : 3.75f, 17.5f));

    private static IAiMove PartySouthWestMainTankSouthEast(Vector2 party, Vector2 mainTank) => AiMove.Create(
        mainTank, party, party, party, party, party, party, party
    ).NaturalOrder();

    // Resolved once on the real run and cached on `state`; a peer's replayed Run reads the
    // cached value instead of rolling, landing on the same spot as the host's real bots.
    private void PickDodgeRoute()
    {
        if (state.ResolvedSafeCardinal is not null) return;

        var routes = SafeCardinals().SelectMany(RoutesFrom).ToList();
        if (routes.Count == 0) throw new Exception("[UltimatePredationAi.PickDodgeRoute] Was not able to find a safe position.");

        var shortest = routes.Min(route => route.Run);
        var chosen = state.Rng.NextObj(routes.Where(route => route.Run < shortest + SimilarRun).ToArray());
        state.ResolvedSafeCardinal = chosen.Cardinal;
        state.ResolvedSafeFirstSet = chosen.FirstSet;
        state.ResolvedSafeSecondSet = chosen.SecondSet;
    }

    private const float SimilarRun = 1.5f;

    private readonly record struct DodgeRoute(Placement Cardinal, Placement FirstSet, Placement SecondSet)
    {
        public float Run => Vector2.Distance(FirstSet.Position2, SecondSet.Position2);
    }

    private List<Placement> SafeCardinals()
    {
        var cardinals = new List<SafePosition>
        {
            new(new(0, 0, -18), Geometry.LookAtCenterRotation[DirectionEnum.N]),
            new(new(0, 0, 18), Geometry.LookAtCenterRotation[DirectionEnum.S]),
            new(new(-18, 0, 0), Geometry.LookAtCenterRotation[DirectionEnum.W]),
            new(new(18, 0, 0), Geometry.LookAtCenterRotation[DirectionEnum.E]),
        };

        var finder = new CharacterFind<SafePosition>(cardinals);

        var unsafeGaruda = finder.InsideCircle(state.GarudaPlacement.Position, Geometry.WickedTornadoOuterRadius);
        var unsafeTitan = finder.InsideCircle(state.TitanPlacement.Position, 10); // Arbitrary value, just to be sure we're not next to Titan

        cardinals.RemoveAll(x => unsafeGaruda.Contains(x) || unsafeTitan.Contains(x));
        return cardinals.Select(x => x.Placement()).ToList();
    }

    private IEnumerable<DodgeRoute> RoutesFrom(Placement cardinal)
    {
        foreach (var firstLeft in new[] { true, false })
            foreach (var secondLeft in new[] { true, false })
            {
                var first = SafeSpotsToOneSide(cardinal, 4, firstLeft, DeleteUnsafeFirstSet);
                var second = SafeSpotsToOneSide(cardinal, 6, secondLeft, DeleteUnsafeSecondSet);
                if (first.Count == 0 || second.Count == 0) continue;
                var crossing = firstLeft != secondLeft;
                yield return new(cardinal, (crossing ? CloseToTheCardinalOffTheEdge(first) : InTheMiddle(first)).Placement(), InTheMiddle(second).Placement());
            }
    }

    private static SafePosition CloseToTheCardinalOffTheEdge(List<SafePosition> spots) => spots[spots.Count > 2 ? 1 : spots.Count / 2];

    private static SafePosition InTheMiddle(List<SafePosition> spots) => spots[spots.Count / 2];

    private static List<SafePosition> SafeSpotsToOneSide(Placement cardinal, float finalOffset, bool left, Action<List<SafePosition>> deleteUnsafe)
    {
        const int Steps = 10;
        var stepDistance = finalOffset / Steps * (left ? -1 : 1);
        var spots = Enumerable.Range(1, Steps + 1)
            .Select(x => SafePosition.FromPlacement(cardinal.MoveRight(x * stepDistance)))
            .ToList();
        deleteUnsafe(spots);
        return spots;
    }

    private void DeleteUnsafeFirstSet(List<SafePosition> list)
    {
        var finder = new CharacterFind<SafePosition>(list);

        var unsafeIfrit = finder.InsideActionAoe(ActionId.CrimsonCyclone, state.IfritPlacement);

        var unsafeLandslides = new List<IReadOnlyList<SafePosition>>();

        foreach (var rotation in Geometry.TitanLandslideOffsets)
        {
            var landslide = finder.InsideActionAoe(ActionId.LandslideLine, new(state.TitanPlacement.Position, state.TitanPlacement.Rotation + rotation));
            unsafeLandslides.Add(landslide);
        }

        var unsafeTitan = unsafeLandslides.SelectMany(x => x);

        list.RemoveAll(x => unsafeIfrit.Contains(x) || unsafeTitan.Contains(x));
    }

    private void DeleteUnsafeSecondSet(List<SafePosition> list)
    {
        var finder = new CharacterFind<SafePosition>(list);

        var unsafeUltima = finder.InsideCircle(state.UltimaPlacement.Position, 10); // ActionId.CeruleumVent has a 8 EffectRange, but for safety we do 10 here

        var unsafeIfrit = new List<IReadOnlyList<SafePosition>>
            {
                finder.InsideActionAoe(ActionId.CrimsonCycloneAwaken, Geometry.CrimsonCycloneAwakenPlacements[0]),
                finder.InsideActionAoe(ActionId.CrimsonCycloneAwaken, Geometry.CrimsonCycloneAwakenPlacements[1])
            }.SelectMany(x => x);

        var unsafeLandslides = new List<IReadOnlyList<SafePosition>>();

        foreach (var rotation in Geometry.TitanLandslideAwakenOffsets)
        {
            var landslide = finder.InsideActionAoe(ActionId.LandslideAwaken, new(state.TitanPlacement.Position, state.TitanPlacement.Rotation + rotation));
            unsafeLandslides.Add(landslide);
        }

        var unsafeTitan = unsafeLandslides.SelectMany(x => x);

        list.RemoveAll(x => unsafeUltima.Contains(x) || unsafeIfrit.Contains(x) || unsafeTitan.Contains(x));
    }

    private IAiMove PostDodges()
    {
        return AiMove.Create(
            new(-1.5f, -10),  // MT
            new(0, -8), // OT
            new(0, -8),   // H1
            new(0, -8),  // H2
            new(0, -8),   // M1
            new(0, -8), // M2
            new(0, 8),  // R1
            new(0, 8) // R2
            ).NaturalOrder();
    }

    private IAiMove EruptionBaits1()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(-4, 15),  // R1
            new(4, 15) // R2
            ).NaturalOrder();
    }

    private IAiMove EruptionBaits2()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(-10.5f, 8.5f),  // R1
            new(10.5f, 8.5f) // R2
            ).NaturalOrder();
    }

    private IAiMove EruptionBaits3()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(-15, -1),  // R1
            new(15, -1) // R2
            ).NaturalOrder();
    }

    private IAiMove EruptionBaits4()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(-13, -8.5f),  // R1
            new(13, -8.5f) // R2
            ).NaturalOrder();
    }

    private IAiMove UltimaLandslideDodge()
    {
        var positions = new Vector2[]
        {
            new(-3.75f, -17.5f),
            new(3.75f, -17.5f)
        };

        var titanPosition2 = new Vector2(state.ScenarioObjects.Titan!.Position.X, state.ScenarioObjects.Titan.Position.Z);

        var closest = positions
            .OrderBy(x => Vector2.DistanceSquared(x, titanPosition2))
            .First();

        return AiMove.All(closest);
    }

    private IAiMove PartySplit()
    {
        return AiMove.Create(
            new(5, -12f), // MT
            new(-5, -14f), // OT
            new(-5, -14f),   // H1
            new(-5, -14f),  // H2
            new(-5, -14f),   // M1
            new(-5, -14f), // M2
            new(-5, -14f),  // R1
            new(-5, -14f) // R2
            ).NaturalOrder();
    }

    private IAiMove PartySplitFeatherRain()
    {
        return AiMove.Create(
            new(5, -7.5f), // MT
            new(-5, -7.5f), // OT
            new(-5, -7.5f),   // H1
            new(-5, -7.5f),  // H2
            new(-5, -7.5f),   // M1
            new(-5, -7.5f), // M2
            new(-5, -7.5f),  // R1
            new(-5, -7.5f) // R2
            ).NaturalOrder();
    }

    private class SafePosition(Vector3 Position, float Rotation) : IPositioned
    {
        public Vector3 Position { get; } = Position;

        public float Rotation { get; } = Rotation;

        public static SafePosition FromPlacement(Placement placement)
        {
            return new(placement.Position, placement.Rotation);
        }

        public override string ToString()
        {
            return $"Position = {Position}; Rotation = {Rotation}";
        }
    }
}
