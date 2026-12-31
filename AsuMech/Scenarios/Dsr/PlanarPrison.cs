using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Dsr.P1Knights;
using AsuMech.Scenarios.Legacy;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using static AsuMech.Scenarios.Dsr.DsrConstants;

namespace AsuMech.Scenarios.Dsr;

// Grinnaux's prison and what Charibert does to those inside it: P1 ends on it and P4 plays it again.
internal sealed class PlanarPrison(SimWorld world, DamageSolver damage)
{
    private const float BrightwingDamage = 0.5f;
    private const float BrightwingHalfAngle = MathF.PI / 12f;
    private const float LightResistanceDownSeconds = 17.96f;
    private const float SkyblindSeconds = 5f;
    private const float SkyblindRadius = 3f;
    // Despawning an effect's caster cuts its VFX short.
    private const float EffectCarrierLinger = 3f;
    // UNVERIFIED: not measured; picked inside what the strat's spacing allows.
    private const float Radius = 9f;

    private readonly List<SimEnemy> helpers = [];
    private SimEventObject? circle;
    private bool locked;

    public void SpawnCircle() =>
        circle = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.PlanarPrison,
            Placement = new Placement(DsrP1KnightsState.PrisonCentre, MathF.PI / 2f),
        });

    public void SetCircleState(ushort state) => circle?.SetState(state);

    public void DespawnCircle() => circle?.Despawn();

    public void Imprison(SimEnemy? grinnaux)
    {
        if (grinnaux == null) return;
        foreach (var member in world.Party.ActiveMembers().ToList())
        {
            world.Tether(grinnaux, member, TetherId.PlanarPrison, 2f);
            member.AddStatus(StatusId.Stun, 1f);
            member.AddStatus(StatusId.PlanarImprisonment);
            if (FlatDistance(member.Position, DsrP1KnightsState.PrisonCentre) > Radius - 2f)
                member.CarryTo(DsrP1KnightsState.PrisonCentre + new Vector3(0f, 0f, 1f));
        }
    }

    public void Lock() => locked = true;

    public void Release()
    {
        locked = false;
        foreach (var member in world.Party.ActiveMembers().ToList())
            member.RemoveStatus(StatusId.PlanarImprisonment);
    }

    public void Tick()
    {
        if (!locked) return;
        foreach (var member in world.Party.ActiveMembers().ToList())
            if (FlatDistance(member.Position, DsrP1KnightsState.PrisonCentre) > Radius)
                member.Die("Left the Planar Prison");
    }

    public void Brightwing(SimEnemy? charibert)
    {
        if (charibert == null) return;
        var origin = charibert.Position;
        var baited = world.Party.Find.ClosestN(origin, 2).ToList();
        var struck = new HashSet<SimCharacter>();
        foreach (var bait in baited)
        {
            var rotation = MathF.Atan2(bait.Position.X - origin.X, bait.Position.Z - origin.Z);
            var wing = SpawnHelper(origin, rotation);
            PlayEffect(wing, ActionId.Brightwing, rotation, bait.GameObjectId);
            world.Events.Add(2f, () => wing?.Despawn());
            foreach (var hit in world.Party.Find.InsideActionAoe(ActionId.Brightwing, new Placement(origin, rotation), size: BrightwingHalfAngle))
            {
                if (!struck.Add(hit) || hit.HasStatus(StatusId.LightResistanceDown))
                {
                    damage.ApplyDamage(hit, 1f, ActionId.Brightwing, "took a second Brightwing", lethal: true);
                    continue;
                }
                damage.ApplyDamage(hit, BrightwingDamage, ActionId.Brightwing, "Brightwing", false);
                hit.AddStatus(StatusId.LightResistanceDown, LightResistanceDownSeconds);
                hit.AddStatus(StatusId.Skyblind, SkyblindSeconds);
            }
        }
        foreach (var marked in struck)
            world.Events.Add(SkyblindSeconds + 0.48f, () => DropSkyblind(marked));
    }

    public void Clear()
    {
        locked = false;
        circle?.Despawn();
        foreach (var helper in helpers) helper.Despawn();
        helpers.Clear();
    }

    private void DropSkyblind(SimCharacter marked)
    {
        if (!marked.IsAlive()) return;
        var at = marked.Position;
        var caster = SpawnHelper(at);
        caster?.NativeCast(ActionId.Skyblind, ActionType.Action, 0f, 2.5f, false, position: at);
        world.Events.Add(2.5f, () =>
        {
            PlayEffect(caster, ActionId.Skyblind, at: at);
            foreach (var hit in world.Party.Find.InsideCircle(at, SkyblindRadius).ToList())
                damage.ApplyDamage(hit, 1f, ActionId.Skyblind, "stood on a Skyblind puddle", lethal: true);
            world.Events.Add(EffectCarrierLinger, () => caster?.Despawn());
        });
    }

    private SimEnemy? SpawnHelper(Vector3 position, float rotation = 0f)
    {
        var helper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Dummy,
            NameId: BNpcNameId.Dummy,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper,
            Placement: new Placement(position, rotation)));
        if (helper != null) helpers.Add(helper);
        return helper;
    }

    private static void PlayEffect(SimEnemy? caster, uint actionId, float? rotation = null, GameObjectId? target = null, Vector3? at = null) =>
        caster?.NativeActionEffect(actionId, 1.1f, (ushort)actionId, 0, ActionType.Action, 0,
            rotation: rotation, position: at ?? caster.Position, animationTargetId: target ?? caster.GameObjectId);

    private static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
}
