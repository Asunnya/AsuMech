using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Umad.P1TeleTrouncing;

// Each role to its 7s Tele-portent spot, then its 10s one (from the real resolve at 7.32s), the
// Confetti-3 NW/SE stack/spread spot, then its fixed ring/outside spot (28.44s). During the
// chase window Confused players chase their nearest ally through the scenario's own tick and
// Sleep players don't move. After the chase releases, MysteryFormation puts every role on its
// fixed strat spot unless a real Thunder line covers it, then FaceGaze turns each bot in place.
// Reads state directly (the truth), not Kefka's orbs.
public sealed class UmadP1TeleTrouncingAi(UmadP1TeleTrouncingAi.Formation formation = UmadP1TeleTrouncingAi.Formation.Markers) : IScenarioAi<UmadP1TeleTrouncingState>
{
    public enum Formation { Markers, ClockwiseShift, NumberMarkerBox, Kr }

    public static UmadP1TeleTrouncingAi Lpdu => new(Formation.ClockwiseShift);
    public static UmadP1TeleTrouncingAi Yan => new(Formation.NumberMarkerBox);
    public static UmadP1TeleTrouncingAi Kr => new(Formation.Kr);

    private bool ArrowsBoxTheNumberMarkers => formation is Formation.NumberMarkerBox or Formation.Kr;

    public string Name => formation switch { Formation.ClockwiseShift => "EU · LPDU", Formation.NumberMarkerBox => "Yan", Formation.Kr => "KR · 09STOP", _ => "Tele-trouncing" };
    public string Group => formation switch { Formation.ClockwiseShift => "EU", Formation.NumberMarkerBox => "JP", Formation.Kr => "KR", _ => "NA" };

    private static readonly Vector2 ConfettiStackSupportSpot = new(-6f, -6f);
    private static readonly Vector2 ConfettiSpreadSupportSpot = new(-4f, -4f);
    private static readonly Vector2 ConfettiStackDpsSpot = new(6f, 6f);
    private static readonly Vector2 ConfettiSpreadDpsSpot = new(4f, 4f);

    // Read off the WTFDIG fixed-tether picture: inside sits just past the boss ring.
    private const float RingRadius = 7.5f;
    private const float OutsideRadius = 15f;

    public void Run(UmadP1TeleTrouncingState state, SimWorld world)
    {
        var ai = new AiManager(world);

        ai.Move(7.5f, () => Spots(state, first: true), jitter: 0.5f, arrivalTime: 14.3f);
        ai.Move(14.4f, () => Spots(state, first: false), jitter: 0.5f, arrivalTime: 17.3f);
        // No arrivalTime: this move starts on the arrow the role just placed, and deferring the
        // walk kept it parked there past the arrow's 3.0s grace.
        ai.Move(17.5f, () => ConfettiSpots(state), jitter: formation == Formation.Kr ? 0.15f : 0.5f);
        // After the 22.78s Confetti knockback lands (23.5s) and finishes sliding (0.75s): an earlier
        // MoveTo cancels the slide, or plans the walk from the spot before it.
        ai.Move(24.3f, () => TetherSpots(state), jitter: ArrowsBoxTheNumberMarkers ? 0.1f : 0.5f, arrivalTime: 27.5f);

        // Mystery Magic: lines 41.26s, gaze 41.36s, Flagrant Fire 42.06s. One move, then an
        // in-place turn.
        if (formation == Formation.Kr && state.ChosenLastMysteryMagic == KrLastMysteryMagic.Flexible)
        {
            ai.Move(AfterSleepEnds, GatherSupportsWestDpsEast, jitter: 0.4f);
            ai.Move(37.6f, () => state.FireIsStack ? EachGroupStacksOnItsSide(state) : EachGroupSpreadsOnItsSide(state), jitter: 0.4f, arrivalTime: 39.8f);
        }
        else
        {
            ai.Move(formation == Formation.Markers ? 34.6f : AfterSleepEnds, () => MysteryFormation(state), jitter: 0.4f, arrivalTime: 39.5f);
        }
        world.Events.Add(40.9f, () => FaceGaze(state, world));
    }

    // Must match UmadP1TeleTrouncingScenario.ThunderAnchors: half-width 5, length 40 forward
    // from the anchor, mirrored by state.ThunderOrientation; (i + ThunderRealOffset) even = real.
    private const float LineHalfWidth = 5f;
    private const float LineLength = 40f;
    private static readonly float LineBaseRotation = UmadP1TeleTrouncingScenario.ThunderAnchors[0].Rotation;
    private static readonly Vector2[] LineAnchors = DeriveLineAnchors();

    private static Vector2[] DeriveLineAnchors()
    {
        var anchors = UmadP1TeleTrouncingScenario.ThunderAnchors;
        var result = new Vector2[anchors.Length];
        for (var i = 0; i < anchors.Length; i++)
            result[i] = new Vector2(anchors[i].Position.X, anchors[i].Position.Z);
        return result;
    }

    // Signed distance to the nearest real line edge (< 0 = inside); fakes are ignored.
    private static float LineClearance(Vector2 q, int realOffset, float orientation)
    {
        var min = float.PositiveInfinity;
        for (var i = 0; i < 4; i++)
        {
            if ((i + realOffset) % 2 != 0) continue; // fake line -- harmless
            var anchor = new Vector2(LineAnchors[i].X * orientation, LineAnchors[i].Y);
            var rot = LineBaseRotation * orientation;
            var fwd = new Vector2(MathF.Sin(rot), MathF.Cos(rot));
            var right = new Vector2(MathF.Cos(rot), -MathF.Sin(rot));
            var rel = q - anchor;
            var along = Vector2.Dot(rel, fwd);
            if (along < 0f || along > LineLength) continue;
            min = MathF.Min(min, MathF.Abs(Vector2.Dot(rel, right)) - LineHalfWidth);
        }
        return min;
    }

    // Static strat: every role owns one spot and holds it unless a real line covers it. Spread ->
    // the 8 Diamond Waymark spots; Stack -> DPS and supports on opposite corners.

    private static readonly Vector2 Marker1 = new(-6f, -6f);  // MeleeDpsA
    private static readonly Vector2 Marker2 = new(6f, -6f);   // MainTank
    private static readonly Vector2 Marker3 = new(6f, 6f);    // OffTank
    private static readonly Vector2 Marker4 = new(-6f, 6f);   // MeleeDpsB
    private const float SpreadWallRadius = 18f;               // just inside the r=20 arena wall
    private static readonly Vector2 NorthSpot = new(0f, -SpreadWallRadius);  // PhysRangedDps
    private static readonly Vector2 WestSpot = new(-SpreadWallRadius, 0f);   // CasterDps
    private static readonly Vector2 SouthSpot = new(0f, SpreadWallRadius);   // RegenHealer
    private static readonly Vector2 EastSpot = new(SpreadWallRadius, 0f);    // ShieldHealer

    private static readonly (PartyRole Role, Vector2 Spot)[] RangedSpread =
    [
        (PartyRole.PhysRangedDps, NorthSpot), (PartyRole.CasterDps, WestSpot),
        (PartyRole.RegenHealer, SouthSpot), (PartyRole.ShieldHealer, EastSpot),
    ];
    private static readonly (PartyRole Role, Vector2 Marker)[] MeleeSpread =
    [
        (PartyRole.MeleeDpsA, Marker1), (PartyRole.MainTank, Marker2),
        (PartyRole.OffTank, Marker3), (PartyRole.MeleeDpsB, Marker4),
    ];
    private static readonly float[] BothWays = [1f, -1f];

    private const float SpreadLineMargin = 1.5f;
    private const float SpreadSeparation = 6f;      // > the 5y Flagrant Fire III spread radius
    private const float MarkerNudgeMax = 2f;        // clipped marker: nudge this far, else relocate

    private IAiMove MysteryFormation(UmadP1TeleTrouncingState state) => formation switch
    {
        Formation.ClockwiseShift => state.FireIsStack ? StackNorthSouth(state) : SpreadFormation(state, ShiftedFarSpread(state), NearBossSpread, keepSharedCardinalsApart: true),
        Formation.Kr => state.FireIsStack ? StackCentreAndSouth(state) : SpreadFormation(state, YanFarSpread, NearBossSpread, keepSharedCardinalsApart: false),
        Formation.NumberMarkerBox => state.FireIsStack ? StackFormation(state) : SpreadFormation(state, YanFarSpread, YanMarkerSpread, keepSharedCardinalsApart: false),
        _ => state.FireIsStack ? StackFormation(state) : SpreadFormation(state, RangedSpread, MeleeSpread, keepSharedCardinalsApart: false),
    };

    private static readonly (PartyRole Role, Vector2 Spot)[] YanFarSpread =
    [
        (PartyRole.PhysRangedDps, WestSpot), (PartyRole.CasterDps, NorthSpot),
        (PartyRole.RegenHealer, SouthSpot), (PartyRole.ShieldHealer, EastSpot),
    ];
    private const float YanMarker = 7.4f;
    private static readonly (PartyRole Role, Vector2 Marker)[] YanMarkerSpread =
    [
        (PartyRole.MeleeDpsA, new(-YanMarker, -YanMarker)), (PartyRole.MeleeDpsB, new(YanMarker, -YanMarker)),
        (PartyRole.OffTank, new(YanMarker, YanMarker)), (PartyRole.MainTank, new(-YanMarker, YanMarker)),
    ];

    private const float AfterSleepEnds = 35.2f;
    private const float NearBossOffset = 5f;
    private const float NorthSouthStackRadius = 6f;

    private static readonly (PartyRole Role, Vector2 Marker)[] NearBossSpread =
    [
        (PartyRole.MeleeDpsA, new(-NearBossOffset, -NearBossOffset)), (PartyRole.MeleeDpsB, new(NearBossOffset, -NearBossOffset)),
        (PartyRole.OffTank, new(NearBossOffset, NearBossOffset)), (PartyRole.MainTank, new(-NearBossOffset, NearBossOffset)),
    ];

    private static (PartyRole Role, Vector2 Spot)[] ShiftedFarSpread(UmadP1TeleTrouncingState state) =>
        new (PartyRole Role, Vector2 Spot)[]
        {
            (PartyRole.PhysRangedDps, OneCardinalClockwiseIfTeleported(state, PartyRole.PhysRangedDps, NorthSpot)),
            (PartyRole.CasterDps, OneCardinalClockwiseIfTeleported(state, PartyRole.CasterDps, WestSpot)),
            (PartyRole.RegenHealer, OneCardinalClockwiseIfTeleported(state, PartyRole.RegenHealer, SouthSpot)),
            (PartyRole.ShieldHealer, OneCardinalClockwiseIfTeleported(state, PartyRole.ShieldHealer, EastSpot)),
        }.OrderBy(far => Teleported(state, far.Role)).ToArray();

    private static Vector2 SlideAlongWallClearOf(Vector2 spot, List<Vector2> taken, int off, float o)
    {
        if (!taken.Exists(t => Vector2.Distance(t, spot) < SpreadSeparation)) return spot;
        var bearing = MathF.Atan2(spot.X, -spot.Y);
        foreach (var radius in new[] { spot.Length(), 15f, 12f })
            for (var step = 1; step <= 18; step++)
                foreach (var sign in BothWays)
                {
                    var b = bearing + sign * step * MathF.PI / 36f;
                    var q = new Vector2(MathF.Sin(b), -MathF.Cos(b)) * radius;
                    if (LineClearance(q, off, o) < SpreadLineMargin) continue;
                    if (taken.Exists(t => Vector2.Distance(t, q) < SpreadSeparation)) continue;
                    return q;
                }
        return NearestSafeSpread(off, o, taken);
    }

    private const float KrGatherX = 9.6f;
    private const float KrSupportsStackZ = 13f;

    private static IAiMove GatherSupportsWestDpsEast() => SupportsAndDps(new(-KrGatherX, 0f), new(KrGatherX, 0f));

    private static IAiMove SupportsAndDps(Vector2? supports, Vector2? dps)
        => AiMove.Create(supports, supports, supports, supports, dps, dps, dps, dps).NaturalOrder();

    private static IAiMove StackCentreAndSouth(UmadP1TeleTrouncingState state)
        => SupportsAndDps(SlideNorthSouthClearOfLines(new(0f, KrSupportsStackZ), state), SlideNorthSouthClearOfLines(Vector2.Zero, state));

    private static Vector2 SlideNorthSouthClearOfLines(Vector2 spot, UmadP1TeleTrouncingState state)
    {
        for (var step = 0f; step <= 6f; step += 0.25f)
            foreach (var sign in BothWays)
            {
                var q = spot + new Vector2(0f, step * sign);
                if (LineClearance(q, state.ThunderRealOffset, state.ThunderOrientation) >= SpreadLineMargin) return q;
            }
        return spot;
    }

    private static IAiMove EachGroupStacksOnItsSide(UmadP1TeleTrouncingState state)
        => SupportsAndDps(NearestClear(state, new(-KrGatherX, 0f), new(-1f, 0f), []), NearestClear(state, new(KrGatherX, 0f), new(1f, 0f), []));

    private static readonly (PartyRole Role, Vector2 Spot)[] TanksAndRangedNorthHealersAndMeleeSouth =
    [
        (PartyRole.MainTank, new(-5f, -6f)), (PartyRole.OffTank, new(-12f, -8f)), (PartyRole.RegenHealer, new(-5f, 6f)), (PartyRole.ShieldHealer, new(-12f, 8f)),
        (PartyRole.PhysRangedDps, new(5f, -6f)), (PartyRole.CasterDps, new(12f, -8f)), (PartyRole.MeleeDpsA, new(5f, 6f)), (PartyRole.MeleeDpsB, new(12f, 8f)),
    ];

    private static IAiMove EachGroupSpreadsOnItsSide(UmadP1TeleTrouncingState state)
    {
        var coords = new Vector2?[8];
        var taken = new List<Vector2>();
        foreach (var (role, spot) in TanksAndRangedNorthHealersAndMeleeSouth)
        {
            var side = new Vector2(MathF.Sign(spot.X), 0f);
            var clear = NearestClear(state, spot, side + new Vector2(0f, MathF.Sign(spot.Y)), taken) ?? NearestClear(state, spot, side, taken) ?? spot;
            coords[(int)role] = clear;
            taken.Add(clear);
        }
        return AiMove.Create(coords).NaturalOrder();
    }

    private const float QuarterEdge = 3f;

    private static Vector2? NearestClear(UmadP1TeleTrouncingState state, Vector2 from, Vector2 quarter, List<Vector2> taken)
    {
        Vector2? best = null;
        var bestDistance = float.MaxValue;
        for (var x = -18f; x <= 18f; x += 0.5f)
            for (var z = -18f; z <= 18f; z += 0.5f)
            {
                var q = new Vector2(x, z);
                if (q.Length() > 18.5f || quarter.X != 0f && x * quarter.X < QuarterEdge || quarter.Y != 0f && z * quarter.Y < QuarterEdge) continue;
                if (LineClearance(q, state.ThunderRealOffset, state.ThunderOrientation) < SpreadLineMargin) continue;
                if (taken.Exists(t => Vector2.Distance(t, q) < SpreadSeparation)) continue;
                var distance = Vector2.Distance(q, from);
                if (distance >= bestDistance - 1e-3f) continue;
                bestDistance = distance;
                best = q;
            }
        return best;
    }

    private static bool Teleported(UmadP1TeleTrouncingState state, PartyRole role)
        => UmadP1TeleTrouncingState.IsDps(role) == state.DpsGetsConfused;

    private static Vector2 OneCardinalClockwiseIfTeleported(UmadP1TeleTrouncingState state, PartyRole role, Vector2 spot)
        => Teleported(state, role) ? new Vector2(-spot.Y, spot.X) : spot;

    private static IAiMove StackNorthSouth(UmadP1TeleTrouncingState state)
    {
        var off = state.ThunderRealOffset;
        var o = state.ThunderOrientation;
        var dpsSpot = StackCorner(new Vector2(0f, -1f), off, o, NorthSouthStackRadius);
        var supportsSpot = StackCorner(new Vector2(0f, 1f), off, o, NorthSouthStackRadius);
        var coords = new Vector2?[8];
        foreach (var role in state.Debuffs.Keys)
            coords[(int)role] = UmadP1TeleTrouncingState.IsDps(role) ? dpsSpot : supportsSpot;
        return AiMove.Create(coords).NaturalOrder();
    }

    // DPS stack NW (Diamond WM1), supports SE (WM3); a covered corner slides further out along
    // the same diagonal.
    private static readonly Vector2 NwCorner = Vector2.Normalize(new Vector2(-1f, -1f));
    private static readonly Vector2 SeCorner = Vector2.Normalize(new Vector2(1f, 1f));
    private const float StackCornerRadius = 8.485f; // Diamond WM1/WM3 distance from centre

    private static IAiMove StackFormation(UmadP1TeleTrouncingState state)
    {
        var off = state.ThunderRealOffset;
        var o = state.ThunderOrientation;
        var dpsSpot = StackCorner(NwCorner, off, o);
        var supportsSpot = StackCorner(SeCorner, off, o);

        var coords = new Vector2?[8];
        foreach (var role in state.Debuffs.Keys)
            coords[(int)role] = UmadP1TeleTrouncingState.IsDps(role) ? dpsSpot : supportsSpot;
        return AiMove.Create(coords).NaturalOrder();
    }

    // The corner if clear; else a small perpendicular nudge (a line can run right along the
    // diagonal), then further out along the diagonal.
    private static Vector2 StackCorner(Vector2 dir, int off, float o, float radius = StackCornerRadius)
    {
        var spot = dir * radius;
        if (LineClearance(spot, off, o) >= 2f) return spot;
        var perp = new Vector2(-dir.Y, dir.X);
        foreach (var sign in BothWays)
            for (var n = 1f; n <= 4f; n += 1f)
            {
                var q = spot + perp * (n * sign);
                if (LineClearance(q, off, o) >= 2f) return q;
            }
        for (var r = radius + 1f; r <= 17f; r += 0.5f)
            if (LineClearance(dir * r, off, o) >= 2f) return dir * r;
        return spot;
    }

    private static IAiMove SpreadFormation(UmadP1TeleTrouncingState state,
        IReadOnlyList<(PartyRole Role, Vector2 Spot)> rangedSpread, IReadOnlyList<(PartyRole Role, Vector2 Marker)> meleeSpread,
        bool keepSharedCardinalsApart)
    {
        var off = state.ThunderRealOffset;
        var o = state.ThunderOrientation;
        var crossNorth = CrossAxisNorth(o);
        var coords = new Vector2?[8];
        var taken = new List<Vector2>();

        foreach (var (role, cardinal) in rangedSpread)
        {
            var spot = SlideAlongWall(cardinal, off, o);
            if (keepSharedCardinalsApart) spot = SlideAlongWallClearOf(spot, taken, off, o);
            coords[(int)role] = spot;
            taken.Add(spot);
        }

        // Melee/tanks hold their marker or step just off it; a properly covered marker relocates
        // toward centre once every other spot is fixed.
        var displaced = new List<PartyRole>();
        foreach (var (role, marker) in meleeSpread)
        {
            if (ClearNearMarker(marker, off, o, crossNorth, taken) is { } spot)
            {
                coords[(int)role] = spot;
                taken.Add(spot);
            }
            else
            {
                displaced.Add(role);
            }
        }
        foreach (var role in displaced)
        {
            var spot = NearestSafeSpread(off, o, taken);
            coords[(int)role] = spot;
            taken.Add(spot);
        }

        return AiMove.Create(coords).NaturalOrder();
    }

    // The marker, or a step across the lines (up to MarkerNudgeMax) clear of every taken spot;
    // null when properly covered.
    private static Vector2? ClearNearMarker(Vector2 marker, int off, float o, Vector2 crossNorth, List<Vector2> taken)
    {
        for (var step = 0f; step <= MarkerNudgeMax; step += 1f)
            foreach (var sign in BothWays)
            {
                var q = marker + crossNorth * (step * sign);
                if (LineClearance(q, off, o) < SpreadLineMargin) continue;
                if (taken.Exists(t => Vector2.Distance(t, q) < SpreadSeparation)) continue;
                return q;
            }
        return null;
    }

    // Toward the source on an inverted gaze, away on a normal one. A human's SimPlayer slot is
    // skipped (Face writes the real local player's rotation); a bot-driven one turns like a bot.
    private static void FaceGaze(UmadP1TeleTrouncingState state, SimWorld world)
    {
        var source3 = state.GazeInverted
            ? UmadP1TeleTrouncingScenario.GazeSourceInverted
            : UmadP1TeleTrouncingScenario.GazeSourceNormal;
        var source = new Vector2(source3.X, source3.Z);

        for (var i = 0; i < 8; i++)
        {
            if (world.Party.Get(i) is not { } member || !member.IsAlive()) continue;
            if (member is SimPlayer && !DebugBotControl.Enabled) continue;
            var p = new Vector2(member.Position.X, member.Position.Z);
            var faceToward = state.GazeInverted ? source : 2f * p - source;
            member.Face(new Vector3(faceToward.X, 0f, faceToward.Y));
        }
    }

    // Unit vector along the Thunder-line normal, pointing to the "north" side (negative Z).
    private static Vector2 CrossAxisNorth(float orientation)
    {
        var rot = LineBaseRotation * orientation;
        var right = new Vector2(MathF.Cos(rot), -MathF.Sin(rot));
        return right.Y < 0f ? right : -right;
    }

    // The closest point to arena centre clearing every real line and every taken spot.
    private static Vector2 NearestSafeSpread(int realOffset, float orientation, List<Vector2> taken)
    {
        for (var r = 0f; r <= 16f; r += 1f)
            for (var deg = 0; deg < 360; deg += 15)
            {
                var th = deg * MathF.PI / 180f;
                var q = new Vector2(MathF.Sin(th) * r, MathF.Cos(th) * r);
                if (LineClearance(q, realOffset, orientation) < SpreadLineMargin) continue;
                if (taken.Exists(t => Vector2.Distance(t, q) < SpreadSeparation)) continue;
                return q;
            }
        return Vector2.Zero;
    }

    // Slid along its wall, then pulled inward if that isn't enough.
    private static Vector2 SlideAlongWall(Vector2 cardinal, int realOffset, float orientation)
    {
        if (LineClearance(cardinal, realOffset, orientation) >= SpreadLineMargin) return cardinal;
        var outward = Vector2.Normalize(cardinal);
        var tangent = new Vector2(-outward.Y, outward.X);
        for (var t = 1.5f; t <= 16f; t += 1.5f)
            foreach (var sign in BothWays)
            {
                var q = cardinal + tangent * (t * sign);
                if (q.Length() <= 19.5f && LineClearance(q, realOffset, orientation) >= SpreadLineMargin)
                    return q;
            }
        for (var pull = 2f; pull <= 12f; pull += 2f)
        {
            var q = cardinal - outward * pull;
            if (LineClearance(q, realOffset, orientation) >= SpreadLineMargin) return q;
        }
        return cardinal;
    }

    // SpotsInExpiryOrder, not Spots: which direction expires at 7s is a coin flip.
    private IAiMove Spots(UmadP1TeleTrouncingState state, bool first)
    {
        if (ArrowsBoxTheNumberMarkers) return ArrowsAroundTheNumberMarkers(state, first);
        var coords = new Vector2?[8];
        foreach (var role in state.Debuffs.Keys)
        {
            var (at7, at10) = state.SpotsInExpiryOrder(role);
            coords[(int)role] = first ? at7 : at10;
        }
        return AiMove.Create(coords).NaturalOrder();
    }

    private const float BoxInner = 6f;
    private const float BoxOuter = 12.8f;

    private static (Vector2 First, Vector2 Second) OuterPair(TelePortentDirection direction) => direction switch
    {
        TelePortentDirection.Down => (new(-BoxOuter, -BoxOuter), new(-BoxOuter, -BoxInner)),
        TelePortentDirection.Left => (new(BoxOuter, -BoxOuter), new(BoxInner, -BoxOuter)),
        TelePortentDirection.Up => (new(BoxOuter, BoxOuter), new(BoxOuter, BoxInner)),
        _ => (new(-BoxOuter, BoxOuter), new(-BoxInner, BoxOuter)),
    };

    private static Vector2 InnerSpot(TelePortentDirection direction, TelePortentDirection other) => (direction, other) switch
    {
        (TelePortentDirection.Left, TelePortentDirection.Up) => new(-BoxInner, -BoxOuter),
        (TelePortentDirection.Up, TelePortentDirection.Left) => new(-BoxInner, -BoxInner),
        (TelePortentDirection.Right, TelePortentDirection.Up) => new(BoxInner, -BoxInner),
        (TelePortentDirection.Up, _) => new(BoxOuter, -BoxInner),
        (TelePortentDirection.Down, TelePortentDirection.Left) => new(-BoxOuter, BoxInner),
        (TelePortentDirection.Left, _) => new(-BoxInner, BoxInner),
        (TelePortentDirection.Down, _) => new(BoxInner, BoxInner),
        _ => new(BoxInner, BoxOuter),
    };

    private static IAiMove ArrowsAroundTheNumberMarkers(UmadP1TeleTrouncingState state, bool first)
    {
        var coords = new Vector2?[8];
        foreach (var role in state.Debuffs.Keys)
        {
            var (at7, at10) = state.ExpiryDirections(role);
            coords[(int)role] = at7 == at10
                ? first ? OuterPair(at7).First : OuterPair(at7).Second
                : first ? InnerSpot(at7, at10) : InnerSpot(at10, at7);
        }
        return AiMove.Create(coords).NaturalOrder();
    }

    private static readonly Vector2 YanConfettiHolderWest = new(-6.6f, 0f);
    private static readonly Vector2 YanConfettiStackWest = new(-3.8f, 0f);

    private const float KrConfettiHolderZ = 9.1f;
    private const float KrConfettiStackZ = 6.6f;

    private static IAiMove ConfettiSupportsNorthDpsSouth(UmadP1TeleTrouncingState state)
    {
        var coords = new Vector2?[8];
        foreach (var role in state.Debuffs.Keys)
        {
            var z = role == state.ConfettiStackDps || role == state.ConfettiStackSupport ? KrConfettiHolderZ : KrConfettiStackZ;
            coords[(int)role] = new Vector2(0f, UmadP1TeleTrouncingState.IsDps(role) ? z : -z);
        }
        return AiMove.Create(coords).NaturalOrder();
    }

    private static IAiMove ConfettiSupportsWestDpsEast(UmadP1TeleTrouncingState state)
    {
        var coords = new Vector2?[8];
        foreach (var role in state.Debuffs.Keys)
        {
            var holds = role == state.ConfettiStackDps || role == state.ConfettiStackSupport;
            var west = holds ? YanConfettiHolderWest : YanConfettiStackWest;
            coords[(int)role] = UmadP1TeleTrouncingState.IsDps(role) ? -west : west;
        }
        return AiMove.Create(coords).NaturalOrder();
    }

    private const float YanInsideBox = 4.4f;
    private const float YanOutsideBox = 9.4f;
    private static readonly Vector2?[] YanTetherSpots =
    [
        new(-YanInsideBox, -YanInsideBox), new(YanInsideBox, -YanInsideBox), new(-YanOutsideBox, YanOutsideBox), new(YanOutsideBox, YanOutsideBox),
        new(-YanInsideBox, YanInsideBox), new(YanInsideBox, YanInsideBox), new(-YanOutsideBox, -YanOutsideBox), new(YanOutsideBox, -YanOutsideBox),
    ];

    private IAiMove ConfettiSpots(UmadP1TeleTrouncingState state)
    {
        if (formation == Formation.Kr) return ConfettiSupportsNorthDpsSouth(state);
        if (formation == Formation.NumberMarkerBox) return ConfettiSupportsWestDpsEast(state);
        var coords = new Vector2?[8];
        foreach (var role in state.Debuffs.Keys)
        {
            var isDps = UmadP1TeleTrouncingState.IsDps(role);
            var isStack = role == (isDps ? state.ConfettiStackDps : state.ConfettiStackSupport);
            coords[(int)role] = (isDps, isStack) switch
            {
                (false, true) => ConfettiStackSupportSpot,
                (false, false) => ConfettiSpreadSupportSpot,
                (true, true) => ConfettiStackDpsSpot,
                (true, false) => ConfettiSpreadDpsSpot,
            };
        }
        return AiMove.Create(coords).NaturalOrder();
    }

    // Fixed by role identity per the strategy guide, independent of the run's arrow scramble
    // and Confused/Sleep roll. Up=North, Right=East, Down=South, Left=West.
    private static readonly Vector2 PhysRangedDpsSpot = CardinalVec(TelePortentDirection.Up) * OutsideRadius;
    private static readonly Vector2 MainTankSpot = CardinalVec(TelePortentDirection.Up) * RingRadius;
    private static readonly Vector2 ShieldHealerSpot = CardinalVec(TelePortentDirection.Right) * OutsideRadius;
    private static readonly Vector2 MeleeDpsBSpot = CardinalVec(TelePortentDirection.Right) * RingRadius;
    private static readonly Vector2 RegenHealerSpot = CardinalVec(TelePortentDirection.Down) * OutsideRadius;
    private static readonly Vector2 MeleeDpsASpot = CardinalVec(TelePortentDirection.Down) * RingRadius;
    private static readonly Vector2 CasterDpsSpot = CardinalVec(TelePortentDirection.Left) * OutsideRadius;
    private static readonly Vector2 OffTankSpot = CardinalVec(TelePortentDirection.Left) * RingRadius;

    private IAiMove TetherSpots(UmadP1TeleTrouncingState state)
    {
        if (ArrowsBoxTheNumberMarkers) return AiMove.Create(YanTetherSpots).NaturalOrder();
        var coords = new Vector2?[8];
        foreach (var role in state.Debuffs.Keys)
        {
            coords[(int)role] = role switch
            {
                PartyRole.PhysRangedDps => PhysRangedDpsSpot,
                PartyRole.MainTank => MainTankSpot,
                PartyRole.ShieldHealer => ShieldHealerSpot,
                PartyRole.MeleeDpsB => MeleeDpsBSpot,
                PartyRole.RegenHealer => RegenHealerSpot,
                PartyRole.MeleeDpsA => MeleeDpsASpot,
                PartyRole.CasterDps => CasterDpsSpot,
                PartyRole.OffTank => OffTankSpot,
                _ => Vector2.Zero,
            };
        }
        return AiMove.Create(coords).NaturalOrder();
    }

    private static Vector2 CardinalVec(TelePortentDirection cardinal) => cardinal switch
    {
        TelePortentDirection.Up => new Vector2(0f, -1f),
        TelePortentDirection.Down => new Vector2(0f, 1f),
        TelePortentDirection.Right => new Vector2(1f, 0f),
        TelePortentDirection.Left => new Vector2(-1f, 0f),
        _ => Vector2.Zero,
    };
}
