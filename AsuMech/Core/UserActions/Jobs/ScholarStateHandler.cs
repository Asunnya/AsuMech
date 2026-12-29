using System.Linq;
using AsuMech.Core.Native.Implementations;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AsuMech.Core.UserActions.Jobs;

// Scholar's fairy: always out unless Dissipation sent her away, turned into Seraph for a while by
// Summon Seraph. She is never spawned, so the client refuses every action that needs her and this
// answers for it. What her orders do is in the JobActions data table.
internal sealed unsafe class ScholarStateHandler : IUserActionHandler
{
    private const uint WhisperingDawn = 16537, FeyIllumination = 16538, FeyBlessing = 16543;
    private const uint SummonSeraph = 16545, Consolation = 16546;
    private const uint Dissipation = 3587, Seraphism = 37014;
    private const uint Aetherpact = 7437, DissolveUnion = 7869;
    private const uint EnergyDrain = 167, SacredSoil = 188, Lustrate = 189, Indomitability = 3583, Excogitation = 7434;
    private const ushort DissipationStatus = 791, FeyUnionStatus = 1223;

    private const float SeraphSeconds = 22f;
    private const float UnionSeconds = 60f, UnionTickSeconds = 3f;
    private const int FairyPerAetherflow = 10, UnionCost = 10;
    private const float UnionRange = 30f;

    private static float seraphLeft;
    private SimCharacter? unionTarget;
    private float unionTickIn;

    public static bool SeraphOut => seraphLeft > 0f;

    public void OnScenarioStart()
    {
        seraphLeft = 0f;
        unionTarget = null;
    }

    public void OnAction(ActionType actionType, uint actionId, ulong targetId)
    {
        if (actionType != ActionType.Action || PlayerJob.Current != JobId.Scholar) return;
        switch (actionId)
        {
            case EnergyDrain or SacredSoil or Lustrate or Indomitability or Excogitation when !FairyGone:
                AddFairyGauge(FairyPerAetherflow);
                break;
            case Aetherpact:
                EndUnion();
                unionTarget = Plugin.Game?.World.Party.ActiveMembers().FirstOrDefault(m => (ulong)m.GameObjectId == targetId) ?? Plugin.Game?.Player;
                unionTarget?.AddStatusParam(FeyUnionStatus, 0, UnionSeconds);
                unionTickIn = 0f;
                break;
            case SummonSeraph:
                EndUnion();
                SetSeraph(SeraphSeconds);
                break;
            case DissolveUnion or Dissipation or WhisperingDawn or FeyIllumination or FeyBlessing:
                EndUnion();
                break;
        }
    }

    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.Scholar) return;
        if (seraphLeft > 0f) SetSeraph(System.MathF.Max(0f, seraphLeft - deltaSeconds));
        TickUnion(deltaSeconds);
    }

    public uint? AdjustActionId(uint actionId)
    {
        if (PlayerJob.Current != JobId.Scholar) return null;
        return actionId switch
        {
            SummonSeraph when SeraphOut => Consolation,
            Aetherpact when unionTarget != null => DissolveUnion,
            _ => null,
        };
    }

    public uint? AdjustActionStatus(ActionType actionType, uint actionId, bool checkRecast)
    {
        if (actionType != ActionType.Action || PlayerJob.Current != JobId.Scholar) return null;
        // The client asks about the button's own action, not the one it was swapped to.
        actionId = AdjustActionId(actionId) ?? actionId;
        if (!Usable(actionId)) return null;
        if (Plugin.ObjectTable.LocalPlayer?.Level < Natives.Data.Action(actionId)?.ClassJobLevel) return null;
        var am = ActionManager.Instance();
        if (am == null) return null;
        return checkRecast && am->IsRecastTimerActive(ActionType.Action, actionId) ? null : 0u;
    }

    private bool Usable(uint actionId) => actionId switch
    {
        WhisperingDawn or FeyIllumination or Seraphism => !FairyGone,
        FeyBlessing or SummonSeraph or Dissipation => !FairyGone && !SeraphOut,
        Aetherpact => !FairyGone && !SeraphOut && FairyGauge >= UnionCost,
        DissolveUnion => unionTarget != null,
        Consolation => SeraphOut,
        _ => false,
    };

    private static bool FairyGone => Plugin.Game?.Player?.HasStatus(DissipationStatus) == true;

    private static int FairyGauge
    {
        get
        {
            var jgm = JobGaugeManager.Instance();
            return jgm == null ? 0 : JobActions.SchFairy.Read(jgm);
        }
    }

    private static void AddFairyGauge(int amount)
    {
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) JobActions.SchFairy.Add(edit.Gauge, amount);
    }

    private static void SetSeraph(float seconds)
    {
        seraphLeft = seconds;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) edit.Gauge->Scholar.SeraphTimer = (short)(seconds * 1000f);
    }

    private void TickUnion(float deltaSeconds)
    {
        if (unionTarget is not { } target) return;
        if (!target.IsAlive() || !target.HasStatus(FeyUnionStatus) || OutOfUnionRange(target))
        {
            EndUnion();
            return;
        }
        unionTickIn -= deltaSeconds;
        if (unionTickIn > 0f) return;
        unionTickIn += UnionTickSeconds;
        if (FairyGauge < UnionCost) EndUnion();
        else AddFairyGauge(-UnionCost);
    }

    private static bool OutOfUnionRange(SimCharacter target)
        => Plugin.Game?.Player is { } player && System.Numerics.Vector3.Distance(player.Position, target.Position) > UnionRange;

    private void EndUnion()
    {
        unionTarget?.RemoveStatus(FeyUnionStatus);
        unionTarget = null;
    }
}
