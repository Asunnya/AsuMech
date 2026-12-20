using System;
using System.Numerics;
using static AsuMech.Scenarios.Fru.P2DiamondDust.FruP2DiamondDustState;

namespace AsuMech.Scenarios.Fru.P2DiamondDust;

// Octants clockwise along the rim from where a light party is knocked back to.
public readonly record struct FruP2DiamondDustRimWalk(float Start, float PerPuddle, float ToPreIce);

// How a light party walks the rim for Sinbound Holy, read from how many octants clockwise of it
// the Frozen Mirror stands. Both pre-ice spots are 17 from the centre; each strat keeps its own
// arithmetic because the ice slides that start there amplify a difference in float rounding.
public sealed record FruP2DiamondDustRim(
    string Name,
    string Group,
    Func<int, FruP2DiamondDustRimWalk> WalkByOctantsClockwiseToShiva,
    Func<float, Vector3> PreIceSpotAtOctant,
    bool SlidesBackOnceTheEarlyPuddlesFade)
{
    private const float WidestOctantsBetweenPuddles = 0.625f;
    private const float HolyRimRadius = 18f;
    private const float PreIceRadius = 17f;

    public static FruP2DiamondDustRim PartnerSwap { get; } = new("NA · Partner Swap", "NA", AwayFromShiva,
        octant => Point(octant, HolyRimRadius) * (PreIceRadius / HolyRimRadius), SlidesBackOnceTheEarlyPuddlesFade: false);

    public static FruP2DiamondDustRim Lpdu { get; } = new("EU · LPDU", "EU", ClockwiseUnlessShivaIsNext,
        octant => Point(octant, PreIceRadius), SlidesBackOnceTheEarlyPuddlesFade: true);

    private static FruP2DiamondDustRimWalk AwayFromShiva(int octantsClockwiseToShiva) => octantsClockwiseToShiva switch
    {
        0 or 4 => new(1f / 3, 0.5f, 2.5f),
        1 or 2 or 3 => new(0, -0.5f, -2),
        _ => new(0, 0.5f, 2),
    };

    private static FruP2DiamondDustRimWalk ClockwiseUnlessShivaIsNext(int octantsClockwiseToShiva)
    {
        var whole = octantsClockwiseToShiva switch
        {
            1 => -2,
            2 or 5 or 6 => 2,
            _ => 3,
        };
        return new(0, Math.Sign(whole) * MathF.Min(MathF.Abs(whole) / (float)HolyWaves, WidestOctantsBetweenPuddles), whole);
    }
}
