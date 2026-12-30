using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;

using AsuMech.Scenarios;

namespace AsuMech.Scenarios.Uwu.P2Ifrit;

// AI positions are authored with C1 south and rotated by FromReference.
public sealed class UwuP2IfritState
{
    public const float EdgeRadius = 19.5f;
    public const float OpenerSafeSpotRadius = 17f;
    private const float ReferenceNailBearing = 180f;

    public const float CrimsonCycloneHalfWidth = 9f;
    public const float AwakenedCrossHalfWidth = 5f;
    public static readonly float[] FinalDashHits = [126.41f, 127.83f, 129.22f, 130.64f];
    private const float AwakenedCrossAfterDash = 2.15f;

    public static readonly Vector2 IfritAtNailsReference = new(-6f, -3f);
    public static readonly Vector2 IfritAtCornerReference = new(-8.5f, -8.5f);

    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] Dps = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    public readonly record struct Lane(float Bearing, float HalfWidth, float At);

    // False on a peer, whose copy has no nails to order.
    private readonly bool holdsTheNails;

    public float OpenerBearing { get; }
    public IReadOnlyList<Vector3> RadiantPlumes { get; }
    public Vector3 OpenerSafeSpot { get; }
    public float NailBearing { get; }
    public IReadOnlyList<float> NailKillBearings { get; private set; }
    public PartyRole FettersDps { get; }
    public PartyRole HowlFirst { get; }
    public PartyRole HowlSecond { get; }
    public PartyRole HowlThird { get; }
    public IReadOnlyList<PartyRole> FlamingCrushTargets { get; }
    public int AwakenedDash { get; }
    public IReadOnlyList<Lane> AwakenedCrossLanes { get; private set; }
    public IReadOnlyList<Lane> FinalLanes { get; private set; }
    // Where the MT holds him after the nails, and after the last dashes.
    public Vector2 IfritCornerSpot { get; set; }
    public Vector3 IfritFinalSpot { get; set; } = new(-8f, 0f, 0f);
    public LivePlan LivePlan { get; private init; } = LivePlan.Own();

    public UwuP2IfritState(Rng rng, SimParty party, UwuP2IfritStateOverrides overrides)
    {
        OpenerBearing = 90f * rng.Next(4);
        var northSouthPlume = rng.Next(2) == 0 ? 0f : 180f;
        var eastWestPlume = rng.Next(2) == 0 ? 90f : 270f;
        var plumes = new List<Vector3>();
        for (var bearing = 45f; bearing < 360f; bearing += 90f) plumes.Add(AtBearing(bearing, 11f * MathF.Sqrt(2f)));
        for (var bearing = 0f; bearing < 360f; bearing += 90f) plumes.Add(AtBearing(bearing, 7f));
        plumes.Add(AtBearing(northSouthPlume, 18f));
        plumes.Add(AtBearing(eastWestPlume, 18f));
        RadiantPlumes = plumes;
        var besideDash = OpenerBearing % 180f == 0f ? eastWestPlume : northSouthPlume;
        OpenerSafeSpot = AtBearing(besideDash + 180f, OpenerSafeSpotRadius);

        NailBearing = 90f * rng.Next(4);
        holdsTheNails = true;
        IfritCornerSpot = FromReference(IfritAtCornerReference);

        FettersDps = Dps[rng.Next(Dps.Length)];
        HowlFirst = Healers[rng.Next(Healers.Length)];
        HowlSecond = Healers[rng.Next(Healers.Length)];
        foreach (var (healer, choice) in overrides.SearingWind.Resolve(party.PlayerRole).Where(s => Healers.Contains(s.Role)))
        {
            if (choice == SearingWindChoice.FirstAndThirdHowl) HowlFirst = healer;
            HowlSecond = choice == SearingWindChoice.SecondHowl ? healer : OtherHealer(healer);
        }
        HowlThird = OtherHealer(HowlSecond);
        FlamingCrushTargets = [Dps[rng.Next(Dps.Length)], Dps[rng.Next(Dps.Length)]];

        AwakenedDash = rng.Next(4);
        OrderNails(225f, 0f, 135f, 90f);
    }

    // Seen from the close pair, the left nail of each pair dies first instead of the right one.
    public void KillTheLeftNailsFirst()
    {
        if (!holdsTheNails) return;
        OrderNails(0f, 225f, 90f, 135f);
    }

    // Offsets from NailBearing; the Ifrits dash in the order the nails died.
    [MemberNotNull(nameof(NailKillBearings), nameof(AwakenedCrossLanes), nameof(FinalLanes))]
    private void OrderNails(params float[] offsets)
    {
        NailKillBearings = offsets.Select(offset => Normalize(NailBearing + offset)).ToList();
        var lanes = NailKillBearings.Select((bearing, i) => new Lane(bearing, CrimsonCycloneHalfWidth, FinalDashHits[i])).ToList();
        var awakenedBearing = NailKillBearings[AwakenedDash];
        var crossAt = FinalDashHits[AwakenedDash] + AwakenedCrossAfterDash;
        AwakenedCrossLanes =
        [
            new Lane(Normalize(awakenedBearing - 45f), AwakenedCrossHalfWidth, crossAt),
            new Lane(Normalize(awakenedBearing + 45f), AwakenedCrossHalfWidth, crossAt),
        ];
        lanes.AddRange(AwakenedCrossLanes);
        FinalLanes = lanes.OrderBy(l => l.At).ToList();
    }

    private UwuP2IfritState(int openerSafeCardinal, int nailCardinal, PartyRole howlFirst, PartyRole howlSecond)
    {
        OpenerSafeSpot = AtBearing(openerSafeCardinal * 90f, OpenerSafeSpotRadius);
        NailBearing = nailCardinal * 90f;
        HowlFirst = howlFirst;
        HowlSecond = howlSecond;
        HowlThird = OtherHealer(howlSecond);
        RadiantPlumes = [];
        NailKillBearings = [];
        FlamingCrushTargets = [];
        AwakenedCrossLanes = FinalLanes = [];
        LivePlan = LivePlan.FromHost();
    }

    // The final dashes' lanes stay the host's: only the LivePlan's steps read them.
    public static UwuP2IfritState? FromNetworkReplay(int openerSafeCardinal, int nailCardinal, PartyRole howlFirst, PartyRole howlSecond)
        => openerSafeCardinal is >= 0 and <= 3 && nailCardinal is >= 0 and <= 3 && Healers.Contains(howlFirst) && Healers.Contains(howlSecond)
            ? new(openerSafeCardinal, nailCardinal, howlFirst, howlSecond)
            : null;

    private static PartyRole OtherHealer(PartyRole healer) =>
        healer == PartyRole.RegenHealer ? PartyRole.ShieldHealer : PartyRole.RegenHealer;

    public Vector2 FromReference(Vector2 reference)
    {
        var rad = (NailBearing - ReferenceNailBearing) * MathF.PI / 180f;
        var (sin, cos) = MathF.SinCos(rad);
        return new Vector2(reference.X * cos - reference.Y * sin, reference.X * sin + reference.Y * cos);
    }

    public Vector3 FromReference(Vector3 reference)
    {
        var flat = FromReference(new Vector2(reference.X, reference.Z));
        return new Vector3(flat.X, reference.Y, flat.Y);
    }

    public static Vector3 NailSpot(float bearing) => AtBearing(bearing, bearing % 90f == 0f ? 10f : 7f * MathF.Sqrt(2f));

    public static Vector3 EdgeSpot(float bearing) => AtBearing(bearing, EdgeRadius);

    // Compass degrees: 0 = north (-Z), 90 = east (+X).
    public static Vector3 AtBearing(float bearingDegrees, float radius)
    {
        var rad = bearingDegrees * MathF.PI / 180f;
        return new Vector3(radius * MathF.Sin(rad), 0f, -radius * MathF.Cos(rad));
    }

    public static int CardinalOf(float bearing) => (int)MathF.Round(Normalize(bearing) / 90f) % 4;

    public static int CardinalOf(Vector3 point) => CardinalOf(MathF.Atan2(point.X, -point.Z) * 180f / MathF.PI);

    public static float FacingCentre(Vector3 from) => MathF.Atan2(-from.X, -from.Z);

    public static float Facing(Vector3 from, Vector3 to) => MathF.Atan2(to.X - from.X, to.Z - from.Z);

    public static float Normalize(float bearing) => (bearing % 360f + 360f) % 360f;
}
