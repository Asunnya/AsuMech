using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Geometry;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Ucob.UcobConstants;

namespace AsuMech.Scenarios.Ucob;

// What each Earth Shaker leaves under its target: harmless at first, then Sludge and Heavy on whoever
// stands in it, and the next damage tick kills them. Stepping out in time takes both away.
public sealed class UcobEarthShakerPuddles(SimWorld world)
{
    public const float Radius = 4f;
    public const float Appears = 1.09f;
    public const float HarmlessFor = 1.65f;
    private const float Fades = 8.68f;
    private const float Gone = 9f;
    private const float TickSeconds = 3f; // UNVERIFIED
    private const int HeavyPercent = 50;

    private sealed record Puddle(Vector2 At, float HurtsAt, CircleObstacle Obstacle);

    private readonly List<Puddle> puddles = [];
    private readonly List<SimEventObject> eobjs = [];
    private readonly HashSet<SimCharacter> sludged = [];
    // Damage ticks run on their own clock, whenever the puddles appear.
    private float nextTick = world.Rng.Fork("ucob damage tick").NextSingle() * TickSeconds;

    // From the moment the cones go off.
    public void Drop(IReadOnlyList<Vector2> spots) => world.Events.Add(Appears, () =>
    {
        foreach (var at in spots) Appear(at);
    });

    private void Appear(Vector2 at)
    {
        var eobj = UcobSim.SpawnEObj(world, EObjId.EarthShakerPuddle, at);
        if (eobj != null) eobjs.Add(eobj);
        var puddle = new Puddle(at, world.Events.Elapsed + HarmlessFor, world.Obstacles.Add(new CircleObstacle(at, Radius)));
        puddles.Add(puddle);
        world.Events.Add(Fades, () =>
        {
            world.Obstacles.Remove(puddle.Obstacle);
            puddles.Remove(puddle);
            eobj?.FadeOut();
        });
        world.Events.Add(Gone, () => eobj?.Despawn());
    }

    public void Tick(float now)
    {
        foreach (var member in world.Party.ActiveMembers().ToList()) Wade(member, now);
        if (now < nextTick) return;
        while (nextTick <= now) nextTick += TickSeconds;
        foreach (var member in sludged.Where(m => m.IsAlive()).ToList())
            member.Die(ActionId.EarthShaker, "stood in an Earth Shaker puddle (step out before it starts to hurt)");
    }

    private void Wade(SimCharacter member, float now)
    {
        var inside = member.IsAlive() && puddles.Any(p => now >= p.HurtsAt && Vector2.Distance(UcobSim.Flat(member.Position), p.At) <= Radius);
        if (inside && sludged.Add(member))
        {
            member.AddStatus(StatusId.Sludge);
            member.AddStatusParam(StatusId.Heavy, HeavyPercent);
        }
        else if (!inside && sludged.Remove(member)) Clean(member);
    }

    private static void Clean(SimCharacter member)
    {
        member.RemoveStatus(StatusId.Sludge);
        member.RemoveStatus(StatusId.Heavy);
    }

    // A bot-controlled peer steers round the puddles its own client shows.
    public static void AddPeerObstacles(ObstacleField obstacles, IEnumerable<SimEventObject> shown)
    {
        foreach (var puddle in shown.Where(e => e.IsActive && e.EObjRowId == EObjId.EarthShakerPuddle))
            obstacles.Add(new CircleObstacle(new Vector2(puddle.Position.X, puddle.Position.Z), Radius));
    }

    public void Clear()
    {
        foreach (var member in sludged) Clean(member);
        sludged.Clear();
        foreach (var puddle in puddles) world.Obstacles.Remove(puddle.Obstacle);
        puddles.Clear();
        foreach (var eobj in eobjs) eobj.Despawn();
        eobjs.Clear();
    }
}
