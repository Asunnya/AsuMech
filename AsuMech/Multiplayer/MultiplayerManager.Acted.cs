using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AsuMech.Multiplayer;

public sealed partial class MultiplayerManager
{
    // ---- A player's own actions ---------------------------------------------

    // Retail's lock for most actions. The seat's character moves by its player's poses, which
    // that player's own lock already holds back.
    private const float ActionAnimationLock = 0.6f;
    private const uint NoTargetId = 0xE0000000;

    // Every client's player shows its own actions itself (UserActions); the rest of the party sees
    // them on that player's seat, as the host shows them there.
    private void OnActed(PlayerAction action)
    {
        if (!running || action.ActionType != ActionType.Action || MyClaimedRole is not { } seat) return;
        if (IsHost)
        {
            if (hostScenarioStarted) ShowAction(seat, action.Step, action.ActionId, ObjectIdOf(action.TargetId), action.CastSeconds);
        }
        else if (peerRunStarted && replay is { } r)
        {
            var ground = action.Step == PlayerActionStep.Resolved ? LimitBreakGround(action.ActionId) : null;
            _ = Send(new ActedMessage(MyPeerId, action.Step, action.ActionType, action.ActionId, r.HostActorOfObject(action.TargetId), action.CastSeconds,
                GroundX: ground?.X, GroundZ: ground?.Z));
        }
    }

    private static Vector3? LimitBreakGround(uint actionId)
        => LimitBreakHandler.IsLimitBreak(actionId) && Natives.PlayerInput.LastLimitBreakAim.Location is { } at
            ? Plugin.Game.World.Coordinates.ToLocal(at)
            : null;

    // Nothing to show for it, but the host's copy still has to resolve what only it can.
    private void OnBotActed(PlayerAction action)
    {
        if (IsHost || !running || !peerRunStarted || action.Step != PlayerActionStep.Resolved || replay is not { } r) return;
        _ = Send(new ActedMessage(MyPeerId, action.Step, action.ActionType, action.ActionId, r.HostActorOfObject(action.TargetId), 0f, ByBot: true));
    }

    // Its own seat only, a player's action only.
    private void OnPeerActed(ActedMessage acted)
    {
        if (Session.RoleOf(acted.PeerId) is not { } seat || !running || !hostScenarioStarted) return;
        if (!Enum.IsDefined(acted.Step) || acted.ActionType != ActionType.Action || !SimAssets.AllowAction(acted.ActionId, "a player's action")) return;
        if (!acted.ByBot)
        {
            ShowAction(seat, acted.Step, acted.ActionId, HostObjectOf(acted.Target), NetGuard.Clamp(acted.CastSeconds, 0f, NetGuard.MaxPlayerCastSeconds));
            // The party has one gauge, the host's, which every client shows: a peer's own client only
            // emptied its copy.
            if (acted.Step == PlayerActionStep.Resolved && LimitBreakHandler.IsLimitBreak(acted.ActionId))
            {
                Plugin.Game.World.Party.LimitBreak.Spend();
                LandLimitBreak(seat, acted);
            }
        }
        else if (acted.Step == PlayerActionStep.Resolved && LimitBreakHandler.IsLimitBreak(acted.ActionId))
            ShowBotLimitBreak(seat, acted.ActionId);
        if (acted.Step == PlayerActionStep.Resolved && Plugin.Game.World.Party.Get(seat) is ISimPartyMember caster)
            ResolveOnHost(caster, acted.ActionId, acted.Target);
    }

    // The bot's own client showed its own player's part of it already.
    private void ShowBotLimitBreak(PartyRole seat, uint actionId)
    {
        var party = Plugin.Game.World.Party;
        if (recorder is not { } r || party.Get(seat) is not { } user) return;
        foreach (var member in party.AllMembers())
            if (member == user) r.ShownBy(seat, () => LimitBreakHandler.ShowResolve(party, user, actionId, member));
            else LimitBreakHandler.ShowResolve(party, user, actionId, member);
        party.LimitBreak.Spend();
    }

    // Aimed as LimitBreakHandler does the host's own.
    private static void LandLimitBreak(PartyRole seat, ActedMessage acted)
    {
        var world = Plugin.Game.World;
        if (Plugin.Game.ActiveScenario is not IPartyLimitBreakScenario scenario || world.Party.Get(seat) is not { } user) return;
        var from = LiveEnemy(acted.Target) is { } enemy ? user.Placement().Face(enemy.Position) : user.Placement();
        Vector3? ground = acted is { GroundX: { } x, GroundZ: { } z } && NetGuard.TryPosition(x, 0f, z, out var at) ? at : null;
        scenario.OnPartyLimitBreak(seat, acted.ActionId, new LimitBreakAim(from.Position, from.Rotation, ground));
    }

    // What a peer's press does that only the host's copy can resolve: the enemies run the fight
    // on it, and the party's statuses are on it.
    private static void ResolveOnHost(ISimPartyMember caster, uint actionId, uint target)
    {
        var member = (SimCharacter)caster;
        var targetId = (ulong)(HostObjectOf(target) ?? member.GameObjectId);
        if (Esuna.CanCleanse(caster.ClassJob))
            JobActions.ApplyDispel(member, actionId, targetId);
        if (actionId == Enmity.ProvokeActionId && Enmity.KnowsProvoke(caster.ClassJob) && LiveEnemy(target) is not null)
            JobActions.ApplyProvoke(member, actionId, targetId);
        if (LiveEnemy(target) is { } enemy)
        {
            if (Interrupts.KnownBy(caster.ClassJob, actionId)) enemy.Interrupt(member);
            enemy.NoteAttack(member);
        }
    }

    private static SimEnemy? LiveEnemy(uint actor)
        => PacketActor.IsSpawned(actor)
            ? Plugin.Game.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && e.EntityId == actor)
            : null;

    // As the server shows a seat's own action to the party: its cast bar, the cast's cancel, the
    // action. The seat's own client has shown it already (PacketRecorder.ShownBy).
    private void ShowAction(PartyRole seat, PlayerActionStep step, uint actionId, GameObjectId? target, float castSeconds)
    {
        if (recorder is not { } r || Plugin.Game.World.Party.Get(seat) is not { } member) return;
        r.ShownBy(seat, () =>
        {
            switch (step)
            {
                case PlayerActionStep.CastStarted:
                    member.Casting.NativeCast(actionId, ActionType.Action, 0f, castSeconds, interruptible: true, targetId: target);
                    break;
                case PlayerActionStep.Resolved:
                    var at = target ?? member.GameObjectId;
                    var animationLock = AutoAttackHandler.IsAutoAttack(actionId) ? AutoAttackHandler.SwingLock : ActionAnimationLock;
                    member.Casting.NativeActionEffect(actionId, animationLock, (ushort)actionId, 0, ActionType.Action, 0,
                        animationTargetId: at, targets: [new ActionEffectTarget(at)]);
                    break;
                case PlayerActionStep.Interrupted:
                    member.Casting.Cancel(CastCancelReason.Silent);
                    break;
            }
        });
    }

    // A peer's target, named as the host's packets name actors.
    private static GameObjectId? HostObjectOf(uint actor)
    {
        if (PacketActor.IsSeat(actor, out var role)) return Plugin.Game.World.Party.Get(role)?.GameObjectId;
        if (!PacketActor.IsSpawned(actor)) return null;
        return Plugin.Game.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.EntityId == actor)?.GameObjectId;
    }

    private static GameObjectId? ObjectIdOf(ulong id)
        => (uint)id is 0 or NoTargetId ? null : new GameObjectId { ObjectId = (uint)id, Type = (byte)(id >> 32) };
}
