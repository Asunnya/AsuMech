using System.Collections.Generic;
using AsuMech.Core;
using AsuMech.Core.Game;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Top.TopConstants;

namespace AsuMech.Scenarios.Top;

// The real fight's gimmick casters: 9020 helpers the engine builds from their spawn packet, which
// gives an action timeline a draw object to run on. A plain 9020 loads no model, so its hit effect
// never plays; it only stands in for a helper the engine dropped. The engine builds a packet actor
// a few frames late, so a pool is spawned well ahead of its first cast.
public sealed class TopHelpers
{
    private readonly SimWorld world;
    private readonly EnemySpawnConfig plain;
    private readonly string tag;
    private readonly List<SimEnemy?> helpers = [];
    private readonly List<Placement> placements = [];
    private int next;

    public TopHelpers(SimWorld world, uint nameId, int count, string tag)
    {
        this.world = world;
        this.tag = tag;
        plain = new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OmegaHelper,
            NameId: nameId,
            Level: 1,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper);
        for (var i = 0; i < count; i++)
        {
            helpers.Add(world.SpawnEnemy(plain with { NpcSpawnTemplate = TopRealPackets.HelperNpcSpawn })
                ?? world.SpawnEnemy(plain));
            placements.Add(default);
        }
        world.Events.Add(1f, RespawnDropped);
        world.Events.Add(2f, RespawnDropped);
    }

    // The engine drops part of a pool now and then; asked again, it builds the rest.
    private void RespawnDropped()
    {
        for (var i = 0; i < helpers.Count; i++)
        {
            if (helpers[i] is { PacketSpawnFailed: false, IsActive: true }) continue;
            helpers[i]?.Despawn();
            helpers[i] = world.SpawnEnemy(plain with { NpcSpawnTemplate = TopRealPackets.HelperNpcSpawn, Placement = placements[i] });
        }
    }

    // Round-robin past any helper still casting or playing its last hit, or dropped by the engine (its
    // plain stand-in plays no hit). None free, one more is spawned: moving a busy one would send its
    // pending hit off from the new spot.
    public SimEnemy? Next(Placement placement)
    {
        for (var i = 0; i < helpers.Count; i++)
        {
            var index = (next + i) % helpers.Count;
            if (helpers[index] is not { AnimationLock: false, PacketSpawnPending: false, PacketSpawnFailed: false, IsActive: true }) continue;
            next = index + 1;
            return At(index, placement);
        }
        DiagnosticLog.Warn($"[{tag}] all {helpers.Count} helpers are busy -- spawning one more.");
        var extra = world.SpawnEnemy(plain with { NpcSpawnTemplate = TopRealPackets.HelperNpcSpawn, Placement = placement });
        helpers.Add(extra);
        placements.Add(placement);
        return extra;
    }

    public SimEnemy? At(int index, Placement placement)
    {
        placements[index] = placement;
        return At(index);
    }

    // At its last placement; null while the engine is still building it.
    public SimEnemy? At(int index)
    {
        var helper = helpers[index];
        if (helper is null or { PacketSpawnFailed: true } or { IsActive: false })
        {
            helper?.Despawn();
            helper = helpers[index] = world.SpawnEnemy(plain with { Placement = placements[index] });
        }
        if (helper is { PacketSpawnPending: true })
        {
            DiagnosticLog.Warn($"[{tag}] helper {index} is still awaiting its packet actor -- skipped this frame.");
            return null;
        }
        helper?.SetPosition(placements[index]);
        return helper;
    }
}
