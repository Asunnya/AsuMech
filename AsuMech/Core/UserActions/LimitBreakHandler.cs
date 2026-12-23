using AsuMech.Core.Game;
using System.Linq;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AsuMech.Core.UserActions;

// Sends the party the server's limit break ActorControls: one as the cast starts, one when it
// resolves, which empties the gauge. A cast interrupted before the slidecast window never
// resolves, so it costs nothing. What the limit break does is an ordinary JobActions row.
internal sealed class LimitBreakHandler : IUserActionHandler
{
    private const uint LimitBreakCategory = 9;

    public static bool IsLimitBreak(uint actionId)
        => Natives.Data.Action(actionId)?.ActionCategory == LimitBreakCategory;

    // level 1-3; 0 when the job has none at that level.
    public static uint ActionId(uint classJob, int level)
    {
        if (Natives.Data.ClassJob(classJob) is not { } job) return 0;
        return level switch
        {
            1 => job.LimitBreak1,
            2 => job.LimitBreak2,
            3 => job.LimitBreak3,
            _ => 0,
        };
    }

    private static void StartCast(SimParty party, SimCharacter user, uint actionId)
    {
        foreach (var member in party.AllMembers()) member.ActorControl.LimitBreakCast(actionId, member == user);
    }

    // The client's handler empties the HUD gauge; Spend only keeps FilledBars in step.
    internal static void Resolve(SimParty party, SimCharacter user, uint actionId)
    {
        foreach (var member in party.AllMembers()) ShowResolve(party, user, actionId, member);
        party.LimitBreak.Spend();
    }

    internal static void ShowResolve(SimParty party, SimCharacter user, uint actionId, SimCharacter to)
        => to.ActorControl.LimitBreakResolve(actionId, to == user, Group((user as ISimPartyMember)?.Role, party.LimitBreak.FilledBars));

    // The server's 0x48 p3. Only tank LB1-3, physical-DPS LB3 and magic LB3 were observed; the
    // non-tank LB1/LB2 values are UNVERIFIED.
    private static uint Group(PartyRole? role, int level) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => level == 1 ? 18u : 37u,
        PartyRole.RegenHealer or PartyRole.ShieldHealer or PartyRole.CasterDps => 80u,
        _ => 36u,
    };

    // Toward the enemy it was used on, else the way the player faced; scenario-local.
    private static LimitBreakAim AimOf(SimWorld world, SimCharacter player)
    {
        var (targetId, location) = Natives.PlayerInput.LastLimitBreakAim;
        var aim = new Placement(player.Position, player.Rotation);
        if (world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && (ulong)e.GameObjectId == targetId) is { } target)
            aim = aim.Face(target.Position);
        return new LimitBreakAim(aim.Position, aim.Rotation, location is { } at ? world.Coordinates.ToLocal(at) : null);
    }

    public void OnCastStart(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action || !IsLimitBreak(actionId)) return;
        if (Plugin.Game?.World.Party is not { Player: { } player } party) return;
        StartCast(party, player, actionId);
    }

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action || !IsLimitBreak(actionId)) return;
        if (Plugin.Game?.World.Party is not { Player: { } player } party) return;
        Resolve(party, player, actionId);
        party.LimitBreak.Land(actionId, AimOf(Plugin.Game.World, player));
        DiagnosticLog.Info($"[LimitBreak] {Natives.Data.ActionName(actionId)} ({actionId}) resolved -- the gauge is spent.");
    }
}
