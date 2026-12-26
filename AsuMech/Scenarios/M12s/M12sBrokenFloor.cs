using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Geometry;

namespace AsuMech.Scenarios.M12s;

// The floor Act 3 breaks: whole, then only four platforms, then whole but for holes where the other
// four squares fell, until Curtain Call mends it.
public sealed class M12sBrokenFloor(bool cardinalPlatforms) : IArenaShape
{
    public enum Stage { Whole, Platforms, Holes }

    private const float SquareHalf = 5f;
    private const float RouteMargin = 0.5f;

    private static readonly Vector2[] Cardinals = [new(0f, -10f), new(15f, 0f), new(0f, 10f), new(-15f, 0f)];
    private static readonly Vector2[] Intercardinals = [new(15f, -10f), new(15f, 10f), new(-15f, 10f), new(-15f, -10f)];

    private static readonly Vector2[] Crossings =
    [
        new(-7.5f, -7.5f), new(7.5f, -7.5f), new(7.5f, 7.5f), new(-7.5f, 7.5f),
        new(-7.5f, 0f), new(7.5f, 0f), new(0f, 0f), new(0f, -7.5f), new(0f, 7.5f),
    ];

    public Stage Now { get; set; } = Stage.Whole;

    public IReadOnlyList<Vector2> Platforms => cardinalPlatforms ? Cardinals : Intercardinals;
    public IReadOnlyList<Vector2> Holes => cardinalPlatforms ? Intercardinals : Cardinals;

    public bool IsOutside(Vector3 p) => !IsFloor(Now, new Vector2(p.X, p.Z));

    public bool IsFloor(Stage stage, Vector2 p)
    {
        if (MathF.Abs(p.X) > M12sConstants.Geometry.P1HalfWidth || MathF.Abs(p.Y) > M12sConstants.Geometry.P1HalfDepth) return false;
        return stage switch
        {
            Stage.Platforms => OnSquare(Platforms, p, 0f),
            Stage.Holes => !OnSquare(Holes, p, 0f),
            _ => true,
        };
    }

    // The shortest walk from `from` to `to` that keeps off the holes; its stops, `to` last.
    public IReadOnlyList<Vector2> RouteAroundTheHoles(Vector2 from, Vector2 to, params Vector2[] moreCrossings)
    {
        var nodes = new List<Vector2> { from };
        nodes.AddRange(Crossings);
        nodes.AddRange(moreCrossings);
        nodes.Add(to);
        var distance = nodes.Select(_ => float.MaxValue).ToArray();
        var previous = nodes.Select(_ => -1).ToArray();
        var done = new bool[nodes.Count];
        distance[0] = 0f;
        for (var round = 0; round < nodes.Count; round++)
        {
            var current = Enumerable.Range(0, nodes.Count).Where(i => !done[i]).OrderBy(i => distance[i]).First();
            if (distance[current] == float.MaxValue) break;
            done[current] = true;
            for (var next = 0; next < nodes.Count; next++)
            {
                if (done[next] || !StaysOnTheFloor(nodes[current], nodes[next])) continue;
                var through = distance[current] + Vector2.Distance(nodes[current], nodes[next]);
                if (through >= distance[next]) continue;
                distance[next] = through;
                previous[next] = current;
            }
        }
        var path = new List<Vector2>();
        for (var at = nodes.Count - 1; at > 0 && previous[at] >= 0; at = previous[at]) path.Insert(0, nodes[at]);
        return path.Count > 0 ? path : [to];
    }

    private bool StaysOnTheFloor(Vector2 from, Vector2 to)
    {
        var steps = (int)MathF.Ceiling(Vector2.Distance(from, to) / 0.25f) + 1;
        return Enumerable.Range(0, steps + 1).Select(i => Vector2.Lerp(from, to, (float)i / steps))
            .All(p => IsFloor(Stage.Whole, p) && !OnSquare(Holes, p, RouteMargin));
    }

    private static bool OnSquare(IReadOnlyList<Vector2> squares, Vector2 p, float margin)
        => squares.Any(c => MathF.Abs(p.X - c.X) <= SquareHalf + margin && MathF.Abs(p.Y - c.Y) <= SquareHalf + margin);
}
