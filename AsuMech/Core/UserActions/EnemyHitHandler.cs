using System.Linq;
using AsuMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AsuMech.Core.UserActions;

// Tells an enemy the player's action landed on it (SimEnemy.Attacked); auto-attacks report from
// AutoAttackHandler.
internal sealed class EnemyHitHandler : IUserActionHandler
{
    // What a hit does to the fight (a doll turning on who hit it) isn't the player's rotation.
    public bool RunsWhenDisabled => true;

    public void OnAction(ActionType actionType, uint actionId, ulong targetId)
    {
        if (actionType != ActionType.Action || Plugin.Game is not { Player: { } player } game) return;
        if (game.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && (ulong)e.GameObjectId == targetId) is not { } enemy) return;
        enemy.NoteAttack(player);
    }
}
