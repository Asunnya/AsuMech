using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Umad.P5Forsaken;

// Set 1 leaves pools in the middle and on one corner, set 2 on two corners, set 3 on the last corner
// and one cardinal, set 4 on two cardinals. Where the first of each goes depends on the puddle's bait.
public sealed class UmadP5ForsakenState
{
    public const int Sets = 4;

    // Clockwise of the puddle's bait, or on it / counter-clockwise of it.
    public bool FirstCornerAhead { get; }
    public bool FirstCardinalAhead { get; }
    // Which of the three left over, clockwise from north.
    public int LastCorner { get; }
    public int CleanCardinal { get; }
    public IReadOnlyList<PartyRole> StackTargets { get; } = [];
    public IReadOnlyList<PartyRole> PuddleBaits { get; } = [];

    public UmadP5ForsakenState(Rng rng, UmadP5ForsakenStateOverrides overrides)
    {
        // Every roll is drawn, picked or not, so a pick leaves the seed's others alone.
        var firstCornerAhead = rng.NextBool();
        var firstCardinalAhead = rng.NextBool();
        FirstCornerAhead = overrides.FirstCornerAhead ?? firstCornerAhead;
        FirstCardinalAhead = overrides.FirstCardinalAhead ?? firstCardinalAhead;
        LastCorner = rng.NextInt(3);
        CleanCardinal = rng.NextInt(3);
        var stackTargets = Enumerable.Range(0, Sets).Select(_ => rng.NextRole()).ToList();
        StackTargets = stackTargets.Select(rolled => overrides.StackTarget ?? rolled).ToList();
        PuddleBaits = Enumerable.Range(0, Sets).Select(_ => rng.NextRole()).ToList();
    }

    private UmadP5ForsakenState() { }

    // The strats read none of the rolls.
    public static UmadP5ForsakenState FromNetworkReplay() => new();
}
