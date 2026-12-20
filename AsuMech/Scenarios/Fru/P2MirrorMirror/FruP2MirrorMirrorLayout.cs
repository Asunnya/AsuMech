using System;
using System.Numerics;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P2MirrorMirror;

// The directions are unit vectors from the centre to the red mirror each group baited.
public delegate Vector3 FruP2MirrorMirrorBanishSpot(PartyRole role, bool pairs, Vector3 meleeRed, Vector3 rangedRed);

// Bait angles are degrees from the line into the arena, positive towards the bait's own right.
// `towardsTheOtherRed` is +1 when the other red mirror lies on that right, -1 otherwise.
public sealed record FruP2MirrorMirrorLayout(
    string Name,
    string Group,
    Func<PartyRole, float> BlueMirrorKickBaitDegrees,
    Func<PartyRole, int, float> RedMirrorBaitDegrees,
    FruP2MirrorMirrorBanishSpot BanishSpot)
{
    private const float S = 1f / 2.358f;

    public static FruP2MirrorMirrorLayout LesBin { get; } = new("NA · LesBin", "NA",
        role => role switch
        {
            PartyRole.RegenHealer => 78,
            PartyRole.ShieldHealer => -78,
            PartyRole.PhysRangedDps => 45,
            _ => -45,
        },
        MiddlePairShiftedAwayFromTheOtherRed,
        (role, pairs, _, _) => pairs && (int)role < 4
            ? ClockSpot(role switch
            {
                PartyRole.MainTank => PartyRole.PhysRangedDps,
                PartyRole.OffTank => PartyRole.CasterDps,
                PartyRole.RegenHealer => PartyRole.MeleeDpsA,
                _ => PartyRole.MeleeDpsB,
            })
            : ClockSpot(role));

    public static FruP2MirrorMirrorLayout Lpdu { get; } = new("EU · LPDU", "EU",
        role => role switch
        {
            PartyRole.PhysRangedDps => -78,
            PartyRole.RegenHealer => -45,
            PartyRole.ShieldHealer => 45,
            _ => 78,
        },
        (role, towardsTheOtherRed) => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB
            ? MeleeFanTowardsTheRanged(role, towardsTheOtherRed)
            : RangedFanAwayFromTheMelee(role, meleeOnGroupTwoSide: towardsTheOtherRed > 0),
        (role, pairs, meleeRed, rangedRed) => pairs ? PairBetweenTheReds(role, meleeRed, rangedRed) : SpreadBetweenTheReds(role, meleeRed, rangedRed));

    private static float MiddlePairShiftedAwayFromTheOtherRed(PartyRole role, int towardsTheOtherRed)
    {
        var leftToRightFacingOut = role switch
        {
            PartyRole.MainTank or PartyRole.RegenHealer => 0,
            PartyRole.MeleeDpsA or PartyRole.PhysRangedDps => 1,
            PartyRole.MeleeDpsB or PartyRole.CasterDps => 2,
            _ => 3,
        };
        float[] degrees = towardsTheOtherRed > 0 ? [75, 0, -40, -75] : [75, 40, 0, -75];
        return degrees[leftToRightFacingOut];
    }

    private static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

    private static Vector3 ClockSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => FromSim(18, 0),
        PartyRole.OffTank => FromSim(0, 18),
        PartyRole.RegenHealer => FromSim(0, -18),
        PartyRole.ShieldHealer => FromSim(-18, 0),
        PartyRole.MeleeDpsA => FromSim(-12, -12),
        PartyRole.MeleeDpsB => FromSim(-12, 12),
        PartyRole.PhysRangedDps => FromSim(12, -12),
        _ => FromSim(12, 12),
    };

    private static float MeleeFanTowardsTheRanged(PartyRole role, int towardsRanged) => role switch
    {
        PartyRole.MainTank => towardsRanged * 80,
        PartyRole.MeleeDpsA => 0,
        PartyRole.MeleeDpsB => -towardsRanged * 45,
        _ => -towardsRanged * 85,
    };

    private static float RangedFanAwayFromTheMelee(PartyRole role, bool meleeOnGroupTwoSide) => role switch
    {
        PartyRole.PhysRangedDps => -85,
        PartyRole.CasterDps => 85,
        PartyRole.RegenHealer => meleeOnGroupTwoSide ? -50 : 0,
        _ => meleeOnGroupTwoSide ? 0 : 50,
    };

    private static Vector3 SpreadBetweenTheReds(PartyRole role, Vector3 meleeRed, Vector3 rangedRed)
    {
        var (outward, towardsMelee) = role switch
        {
            PartyRole.OffTank => (7.7f, 15.8f),
            PartyRole.MainTank => (12.7f, 9.1f),
            PartyRole.MeleeDpsB => (2f, 11.6f),
            PartyRole.MeleeDpsA => (6.3f, 5.1f),
            PartyRole.ShieldHealer => (4f, -2.7f),
            PartyRole.CasterDps => (16.1f, -4.6f),
            PartyRole.RegenHealer => (0.8f, -11f),
            _ => (7.2f, -17.8f),
        };
        return outward * Vector3.Normalize(meleeRed + rangedRed) + towardsMelee * Vector3.Normalize(meleeRed - rangedRed);
    }

    private static Vector3 PairBetweenTheReds(PartyRole role, Vector3 meleeRed, Vector3 rangedRed)
    {
        var (outward, towardsMelee) = role switch
        {
            PartyRole.OffTank or PartyRole.MeleeDpsA => (4.8f, 13.7f),
            PartyRole.MainTank or PartyRole.MeleeDpsB => (9.1f, 6.3f),
            PartyRole.ShieldHealer or PartyRole.CasterDps => (14.8f, -2.8f),
            _ => (1.9f, -6.6f),
        };
        return outward * Vector3.Normalize(meleeRed + rangedRed) + towardsMelee * Vector3.Normalize(meleeRed - rangedRed);
    }
}
