using AsuMech.Core.Native.Implementations;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AsuMech.Core.UserActions.Jobs;

// Samurai's Sen (Setsu/Getsu/Ka bitfield), Ogi Namikiri's Kaeshi and Meikyo Shisui's stacks. Sen count
// drives the Iaijutsu button (1→Higanbana, 2→Tenka Goken, 3→Midare Setsugekka) via GetAdjustedActionId;
// the other Kaeshi come from a status each Iaijutsu grants. Kenki, statuses, and Meditation stay in the
// JobActions data table.
//
// This is the reference example for a per-job state handler: gate on job, switch on the executed
// action id, write the gauge struct through a JobGaugeEdit, and combo-gate anything the sheet marks a combo
// bonus (read PRE-advance combo via PlayerCombo — so state handlers run before ActionEffectHandler).
internal sealed unsafe class SamuraiStateHandler : IUserActionHandler
{
    private const ushort MeikyoShisui = 1233;

    // Whether Meikyo Shisui gives this weaponskill the bonus its combo would.
    public static bool MeikyoCompletes(uint actionId)
        => actionId is (>= 7478 and <= 7482) or 7484 or 7485 && Plugin.Game?.Player?.HasStatus(MeikyoShisui) == true;

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action) return;
        if (PlayerJob.Current != JobId.Samurai) return;
        GrantSen(actionId);
        // Last, as the combo bonuses read the stack this spends. Enpi and Iaijutsu leave it alone.
        if (actionId is (>= 7477 and <= 7485) or 25780 or 36963) Plugin.Game?.Player?.AddStatus(MeikyoShisui, 0f, -1);
    }

    private static void GrantSen(uint actionId)
    {
        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;

        switch (actionId)
        {
            // Sen generators — only on a valid combo finisher (off-combo grants no Sen):
            case 7480 when PlayerCombo.GetsBonus(actionId): jgm->Samurai.SenFlags |= SenFlags.Setsu; break;   // Yukikaze
            case 7481 when PlayerCombo.GetsBonus(actionId): jgm->Samurai.SenFlags |= SenFlags.Getsu; break;   // Gekko
            case 7482 when PlayerCombo.GetsBonus(actionId): jgm->Samurai.SenFlags |= SenFlags.Ka;    break;   // Kasha
            case 7484 when PlayerCombo.GetsBonus(actionId): jgm->Samurai.SenFlags |= SenFlags.Getsu; break;   // Mangetsu (AoE)
            case 7485 when PlayerCombo.GetsBonus(actionId): jgm->Samurai.SenFlags |= SenFlags.Ka;    break;   // Oka (AoE)
            // Iaijutsu — consume all Sen: Higanbana, Tenka Goken, Midare Setsugekka, Tendo Goken, Tendo Setsugekka
            case 7489 or 7488 or 7487 or 36965 or 36966: jgm->Samurai.SenFlags = SenFlags.None; break;
            case 25781: jgm->Samurai.Kaeshi = KaeshiAction.Namikiri; break;   // Ogi Namikiri (no Sen)
            case 7495: jgm->Samurai.SenFlags = SenFlags.None; break;          // Hagakure (converts Sen → Kenki)
            case 25782: jgm->Samurai.Kaeshi = default; break;                 // Kaeshi: Namikiri
        }
    }
}
