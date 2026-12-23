using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AsuMech.Scenarios.Umad.P2Trines;

// Seven trines sit at fixed spots; three land first, then one, then the middle one with the last two.
public sealed class UmadP2TrinesState
{
    public const int Middle = 0;

    public bool CleaveWest { get; }
    // The middle trine comes either way round; the outer six never change.
    public bool MiddleLoneEast { get; }
    public IReadOnlyList<int> FirstSet { get; }
    public int SecondSet { get; }
    public IReadOnlyList<int> ThirdSet { get; }

    public UmadP2TrinesState(Rng rng, UmadP2TrinesStateOverrides? overrides = null)
    {
        overrides ??= new UmadP2TrinesStateOverrides();
        var cleaveWest = rng.NextBool();
        var outer = rng.Shuffle(1, 2, 3, 4, 5, 6).ToList();
        var middleLoneEast = rng.NextBool();
        CleaveWest = overrides.CleaveWest ?? cleaveWest;
        MiddleLoneEast = overrides.MiddleLoneEast ?? middleLoneEast;
        if (overrides.FirstSet is { Length: 3 } pinned && pinned.All(i => i is >= 1 and <= 6) && pinned.Distinct().Count() == 3)
            outer = [.. pinned, .. outer.Except(pinned)];
        FirstSet = outer.Take(3).ToList();
        SecondSet = outer[3];
        ThirdSet = [Middle, outer[4], outer[5]];
    }

    private UmadP2TrinesState(bool cleaveWest, bool middleLoneEast, IReadOnlyList<int> outer)
    {
        CleaveWest = cleaveWest;
        MiddleLoneEast = middleLoneEast;
        FirstSet = outer.Take(3).ToList();
        SecondSet = outer[3];
        ThirdSet = [Middle, outer[4], outer[5]];
    }

    public static UmadP2TrinesState? FromNetworkReplay(bool cleaveWest, bool middleLoneEast, IReadOnlyList<int>? outer)
        => outer is { Count: 6 } && outer.All(i => i is >= 1 and <= 6) && outer.Distinct().Count() == 6
            ? new(cleaveWest, middleLoneEast, outer)
            : null;

    public bool LoneEast(int trine) => trine == Middle ? MiddleLoneEast : UmadP2TrinesScenario.Trines[trine].LoneEast;

    public IEnumerable<Vector2> Circles(int trine) => UmadP2TrinesScenario.Circles(UmadP2TrinesScenario.Trines[trine].Centre, LoneEast(trine));

    public IReadOnlyList<int> Set(int index) => index switch
    {
        0 => FirstSet,
        1 => [SecondSet],
        _ => ThirdSet,
    };
}
