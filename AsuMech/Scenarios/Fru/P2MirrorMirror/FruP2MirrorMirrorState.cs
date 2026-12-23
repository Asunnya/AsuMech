using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P2MirrorMirror;

// Hallowed Ray on anyone; the blue mirror on any spoke, the two reds 90° apart on two others;
// Banish as pairs or spreads.
//
// Simplification: retail's tank drags the Usurper away from the blue mirror for the kicks; here
// she walks there herself.
public sealed class FruP2MirrorMirrorState
{
    public const float MirrorRadius = 20f;
    public const float BossDistance = 7.5f;
    private const int ClearRedSpots = 6;

    public int BlueOctant { get; }
    public int FirstRedOctant { get; }
    public PartyRole RayTarget { get; }
    public bool Pairs { get; }
    public bool SupportPairs { get; }

    public FruP2MirrorMirrorState(Rng rng, FruP2MirrorMirrorStateOverrides overrides)
    {
        var blue = rng.Next(8);
        var red = rng.Next(ClearRedSpots);
        var rayTarget = (PartyRole)rng.Next(8);
        var pairs = rng.NextBool();
        var supportPairs = rng.NextBool();
        BlueOctant = overrides.BlueOctant ?? blue;
        var reds = Enumerable.Range(0, 8).Where(r => RedsClearOfBlue(r, BlueOctant)).ToArray();
        FirstRedOctant = overrides.FirstRedOctant is { } forced && RedsClearOfBlue(forced, BlueOctant) ? forced : reds[red];
        RayTarget = overrides.RayTarget ?? rayTarget;
        Pairs = overrides.Pairs ?? pairs;
        SupportPairs = overrides.SupportPairs ?? supportPairs;
    }

    // A peer's shadow of the host's roll (see IMultiplayerReplayable): only what the Ai reads.
    private FruP2MirrorMirrorState(int blueOctant, int firstRedOctant, PartyRole rayTarget, bool pairs)
    {
        BlueOctant = blueOctant;
        FirstRedOctant = firstRedOctant;
        RayTarget = rayTarget;
        Pairs = pairs;
    }

    public static FruP2MirrorMirrorState? FromNetworkReplay(int blueOctant, int firstRedOctant, PartyRole rayTarget, bool pairs)
        => blueOctant is >= 0 and < 8 && firstRedOctant is >= 0 and < 8 && RedsClearOfBlue(firstRedOctant, blueOctant) && Enum.IsDefined(rayTarget)
            ? new(blueOctant, firstRedOctant, rayTarget, pairs)
            : null;

    private static bool RedsClearOfBlue(int first, int blue) => first != blue && (first + 2) % 8 != blue;

    public int[] RedOctants => [FirstRedOctant, (FirstRedOctant + 2) % 8];

    public Vector3 Blue => Point(BlueOctant, MirrorRadius);
    public Vector3 BossSpot => Point(BlueOctant + 4, BossDistance);

    // Octants clockwise from north.
    public static Vector3 Point(float octant, float radius)
        => new(MathF.Sin(octant * MathF.PI / 4) * radius, 0, -MathF.Cos(octant * MathF.PI / 4) * radius);
}
