using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.EnemyActions;
using AsuMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AsuMech.Core.SimObjects;

// The fork's own scenarios (DSR, M9S and its UWU phases) still script casts and effects by hand;
// upstream scenarios describe theirs as EnemyActions instead.
public sealed partial class SimEnemy
{
    public void NativeCast(uint actionId, ActionType actionType, float omenDelay, float castTime, bool interruptible, float? rotation = null, Vector3? position = null, GameObjectId? targetId = null, GameObjectId? ballistaId = null)
        => Casting.NativeCast(actionId, actionType, omenDelay, castTime, interruptible, rotation, position, targetId, ballistaId);

    public void NativeActionEffect(uint actionId, float animationLock, ushort spellId, byte animationVariaton, ActionType actionType, byte flags, float? rotation = null, Vector3? position = null, GameObjectId? animationTargetId = null, GameObjectId? actionTargetId = null, GameObjectId? ballistaId = null)
        => Casting.NativeActionEffect(actionId, animationLock, spellId, animationVariaton, actionType, flags, rotation, position, animationTargetId,
            actionTargetId is { } target ? [new ActionEffectTarget(target)] : null, ballistaId);

    // One effect whose hit plays on every listed target.
    public void NativeActionEffect(uint actionId, float animationLock, ActionType actionType, IEnumerable<GameObjectId> actionTargetIds, float? rotation = null, Vector3? position = null, GameObjectId? animationTargetId = null)
        => Casting.NativeActionEffect(actionId, animationLock, (ushort)actionId, 0, actionType, 0, rotation, position, animationTargetId,
            actionTargetIds.Select(id => new ActionEffectTarget(id)).ToList());

    // A bar of `castSeconds` (the sheet's when null) whose effect lands as it ends, with no mechanics.
    public void LegacyCast(uint actionId, Vector3? targetLocation = null, float? castSeconds = null, SimCharacter? target = null,
        float omenDelay = 0f, float omenRotate = 0f, byte animationVariation = 0, float animationLock = 0.6f)
    {
        var action = new EnemyAction(actionId)
        {
            Cast = new() { AnimationLock = animationLock, OmenDelay = omenDelay, CastSecondsOverride = castSeconds, Rotation = omenRotate },
        };
        actions.Start(action, targetLocation is { } at ? (CastTarget)at : target, animationVariation);
    }

    public static SpawnVisibility LegacyVisibility(bool helper, bool visible) =>
        helper ? SpawnVisibility.InvisibleHelper : visible ? SpawnVisibility.Visible : SpawnVisibility.HiddenUntilShown;

    public bool IsMoving => Motion.Destination != null;

    private ModelSight? sight;
    private float sightRange;
    private bool heldVisible;

    // Writes the DrawObject flag directly; a model still streaming in shows itself once loaded,
    // so a hidden enemy is re-checked every tick.
    public void SetVisible(bool visible) => SetSight(visible ? ModelSight.Shown : ModelSight.Hidden);

    // Only while the player this client controls stands within `range`.
    public void SetVisibleWithin(float range) => SetSight(ModelSight.NearOwnPlayer, range);

    // Stops following the player's distance, as drawn now.
    public void HoldVisibility() => SetSight(ModelSight.Held);

    internal void SetSight(ModelSight wished, float range = 0f)
    {
        if (sight == wished && sightRange == range) return;
        heldVisible = Visible;
        sight = wished;
        sightRange = range;
        Proxy?.SetSight(wished, range);
    }

    public bool Visible => sight switch
    {
        ModelSight.Hidden => false,
        ModelSight.Shown => true,
        ModelSight.NearOwnPlayer => world.Party.Player is not { } player || Vector3.Distance(Position, player.Position) <= sightRange,
        ModelSight.Held => heldVisible,
        _ => SpawnConfig.Visibility == SpawnVisibility.Visible,
    };

    internal void ApplySight()
    {
        if (sight is null || Proxy is not { HasDrawObject: true } drawn) return;
        var visible = Visible;
        if (drawn.IsDrawObjectVisible != visible) drawn.IsDrawObjectVisible = visible;
    }

    // For adds whose HP bar the sim drains on a timer; the bar shows a fraction of the spawn's max HP.
    public void SetHealth(uint maxHealth, float fraction)
    {
        if (Proxy is not { Exists: true } chara) return;
        SendHealth((uint)MathF.Ceiling(chara.MaxHealth * Math.Clamp(fraction, 0f, 1f)));
    }
}
