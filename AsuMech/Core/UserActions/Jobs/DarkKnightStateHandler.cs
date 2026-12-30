using System;
using AsuMech.Core.Native.Implementations;
using AsuMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AsuMech.Core.UserActions.Jobs;

// Dark Knight's Darkside, a countdown on the gauge rather than a status, and the Blood that
// weaponskills and spells give under Blood Weapon.
internal sealed unsafe class DarkKnightStateHandler : IUserActionHandler
{
    private const uint FloodOfDarkness = 16466, EdgeOfDarkness = 16467, FloodOfShadow = 16469, EdgeOfShadow = 16470;
    private const ushort BloodWeapon = 742;
    private const float DarksideSeconds = 30f, DarksideMaxSeconds = 60f;
    private const int BloodPerHit = 10;

    private static readonly IActionPredicate Gcd = new AnyGcdPredicate();

    private float darksideLeft;

    public void OnScenarioStart() => darksideLeft = 0f;

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action || PlayerJob.Current != JobId.DarkKnight) return;
        if (actionId is FloodOfDarkness or EdgeOfDarkness or FloodOfShadow or EdgeOfShadow)
            SetDarkside(MathF.Min(DarksideMaxSeconds, darksideLeft + DarksideSeconds));

        if (Plugin.Game?.Player is not { } player || !player.HasStatus(BloodWeapon) || !Gcd.Matches(actionId)) return;
        player.AddStatus(BloodWeapon, 0f, -1);
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) JobActions.DrkBlood.Add(edit.Gauge, BloodPerHit);
    }

    public void OnTick(float deltaSeconds)
    {
        if (darksideLeft <= 0f || PlayerJob.Current != JobId.DarkKnight) return;
        SetDarkside(MathF.Max(0f, darksideLeft - deltaSeconds));
    }

    private void SetDarkside(float seconds)
    {
        darksideLeft = seconds;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) edit.Gauge->DarkKnight.DarksideTimer = (ushort)(seconds * 1000f);
    }
}
