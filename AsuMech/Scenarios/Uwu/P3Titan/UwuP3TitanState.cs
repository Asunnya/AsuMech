using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Multiplayer;

using AsuMech.Scenarios;

namespace AsuMech.Scenarios.Uwu.P3Titan;

// First-jump positions are authored with Titan east and rotated by FromJumpFrame.
public sealed class UwuP3TitanState
{
    public const float JumpRadius = 14f;
    public const float FirstShrinkRadius = 15.0f;
    public const float SecondShrinkRadius = 11.5f;
    public const float LandslideHalfWidth = 3f;
    public const float WeightRadius = 6f;
    public const float BuryRadius = 3f;
    public const float BurstRadius = 5f;

    public static readonly float[] LandslideOffsets = [0f, 45f, -45f, 135f, -135f];
    public static readonly float[] AwakenedLandslideOffsets = [22.5f, -22.5f, 90f, -90f, 180f];
    public static readonly float[] LateBombBearings = [45f, 135f, 225f, 315f];

    public readonly record struct Hazard(Vector2 Origin, float Bearing, float Size, float At, bool IsLane);

    public readonly record struct AwakenedLandslideCast(Vector2 Origin, float Rotation, float SecondHitAt);

    public float FirstJumpBearing { get; }
    public float SecondJumpBearing { get; }
    public int SafeSide { get; }
    public IReadOnlyList<PartyRole> GaolTargets { get; private set; }
    public PartyRole JailedHealer { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> WeightTargets { get; }
    public int LateBombStart { get; }
    // Both gaol-window Landslides aim here; never a gaol target.
    public PartyRole GaolWindowLandslideTarget { get; }
    // Awakened Landslides at 76s and 134s; the 104.84s one takes the jailed healer.
    public IReadOnlyList<PartyRole> AwakenedLandslideTargets { get; }

    public List<Hazard> Hazards { get; } = [];
    public Vector3 TitanPosition { get; set; }
    public AwakenedLandslideCast? AwakenedLandslide { get; set; }
    public HashSet<PartyRole> Jailed { get; } = [];
    public LivePlan LivePlan { get; private init; } = LivePlan.Own();

    public UwuP3TitanState(Rng rng, UwuP3TitanStateOverrides? overrides = null, PartyRole? player = null)
    {
        FirstJumpBearing = 90f * rng.Next(4);
        SecondJumpBearing = (FirstJumpBearing + 90f * (1 + rng.Next(3))) % 360f;
        SafeSide = rng.Next(2) == 0 ? 1 : -1;
        var everyone = Enum.GetValues<PartyRole>();
        var gaolable = everyone.Where(r => r != PartyRole.MainTank).ToArray();
        var gaolTargets = rng.Shuffle(gaolable).Take(3).ToList();
        if (overrides is not null && player is { } me)
            overrides.FirstGaol.SeatInto(gaolTargets, me, rng, allowed: r => r != PartyRole.MainTank);
        GaolTargets = gaolTargets.OrderBy(r => (int)r).ToList();
        JailedHealer = rng.Next(2) == 0 ? PartyRole.RegenHealer : PartyRole.ShieldHealer;
        WeightTargets = new[] { 4, 4, 2, 2, 2, 2, 2 }
            .Select(count => rng.Shuffle(everyone).Take(count).ToList())
            .ToList();
        LateBombStart = rng.Next(4);
        var notJailed = everyone.Where(r => !GaolTargets.Contains(r)).ToArray();
        GaolWindowLandslideTarget = notJailed[rng.Next(notJailed.Length)];
        AwakenedLandslideTargets = [everyone[rng.Next(everyone.Length)], everyone[rng.Next(everyone.Length)]];
    }

    // The first jailed is the one nearest Titan.
    public void JailInOrder(PartyRole[] priority) =>
        GaolTargets = GaolTargets.OrderBy(role => Array.IndexOf(priority, role)).ToList();

    private UwuP3TitanState(int firstJumpCardinal, int secondJumpCardinal, bool safeSideRight, IReadOnlyList<PartyRole> gaolTargets, PartyRole jailedHealer)
    {
        FirstJumpBearing = firstJumpCardinal * 90f;
        SecondJumpBearing = secondJumpCardinal * 90f;
        SafeSide = safeSideRight ? 1 : -1;
        GaolTargets = gaolTargets;
        JailedHealer = jailedHealer;
        WeightTargets = [];
        AwakenedLandslideTargets = [];
        LivePlan = LivePlan.FromHost();
    }

    // The Weights', Landslides' and late bombs' rolls are the host's alone: the Ai reads what they
    // put on the floor, in the LivePlan's steps.
    public static UwuP3TitanState? FromNetworkReplay(
        int firstJumpCardinal, int secondJumpCardinal, bool safeSideRight, IReadOnlyList<PartyRole>? gaolTargets, PartyRole jailedHealer)
    {
        if (firstJumpCardinal is < 0 or > 3 || secondJumpCardinal is < 0 or > 3 || firstJumpCardinal == secondJumpCardinal) return null;
        if (gaolTargets is not { Count: 3 } || gaolTargets.Distinct().Count() != 3
            || gaolTargets.Any(r => !Enum.IsDefined(r) || r == PartyRole.MainTank)) return null;
        if (jailedHealer is not (PartyRole.RegenHealer or PartyRole.ShieldHealer)) return null;
        return new(firstJumpCardinal, secondJumpCardinal, safeSideRight, gaolTargets, jailedHealer);
    }

    public IReadOnlyList<Vector3> UpheavalBombs =>
    [
        FromJumpFrame(new Vector3(-11f, 0f, 11f)),
        FromJumpFrame(new Vector3(-11f, 0f, -11f)),
        FromJumpFrame(new Vector3(-5f, 0f, 5f)),
        FromJumpFrame(new Vector3(-5f, 0f, -5f)),
        FromJumpFrame(new Vector3(-12f, 0f, -5f * SafeSide)),
    ];

    // Gaol line on the waymarks along Titan's axis, numbered from Titan's side.
    public Vector2 GaolSpot(int order) => FromJumpFrame(order switch
    {
        0 => new Vector2(6.7f, 0.5f * SafeSide),
        1 => new Vector2(0f, 1.0f * SafeSide),
        _ => new Vector2(-7.0f, 1.2f * SafeSide),
    });

    public Vector3 SixthBomb => FromJumpFrame(new Vector3(-12f, 0f, 5f * SafeSide));

    public Vector3 LateBomb(int order) => AtBearing(LateBombBearings[(LateBombStart + order) % 4], 3f * MathF.Sqrt(2f));

    public Vector2 FromJumpFrame(Vector2 eastFrame)
    {
        var rad = (FirstJumpBearing - 90f) * MathF.PI / 180f;
        var (sin, cos) = MathF.SinCos(rad);
        return new Vector2(eastFrame.X * cos - eastFrame.Y * sin, eastFrame.X * sin + eastFrame.Y * cos);
    }

    public Vector3 FromJumpFrame(Vector3 eastFrame)
    {
        var flat = FromJumpFrame(new Vector2(eastFrame.X, eastFrame.Z));
        return new Vector3(flat.X, eastFrame.Y, flat.Y);
    }

    // Compass degrees: 0 = north (-Z), 90 = east (+X).
    public static Vector3 AtBearing(float bearingDegrees, float radius)
    {
        var rad = bearingDegrees * MathF.PI / 180f;
        return new Vector3(radius * MathF.Sin(rad), 0f, -radius * MathF.Cos(rad));
    }

    public static float BearingOf(Vector2 direction) => (MathF.Atan2(direction.X, -direction.Y) * 180f / MathF.PI + 360f) % 360f;

    public static int CardinalOf(float bearing) => (int)MathF.Round(bearing / 90f) % 4;

    public static float FacingCentre(Vector3 from) => MathF.Atan2(-from.X, -from.Z);

    public static float Facing(Vector3 from, Vector3 to) => MathF.Atan2(to.X - from.X, to.Z - from.Z);
}
