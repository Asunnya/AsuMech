using System;
using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Uwu;

internal static class UwuSettings
{
    // A mechanic a seat asks to carry; on Random the fight's own roll decides.
    public static void CarryRow(string label, string id, PerRoleSetting<bool> setting, PartyRole seat)
    {
        SettingsGrid.PlayerRow(label);
        var wanted = setting.Effective(seat) == true;
        if (ImGui.RadioButton($"Random##{id}", !wanted)) setting.Set(seat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{(PerRole.SeatsActive ? "This player" : "Me")}##{id}", wanted)) setting.Set(seat, true);
    }

    // Puts every seat that asked among the rolled targets, each in the place of one that didn't.
    public static void SeatInto(this PerRoleSetting<bool> setting, List<PartyRole> targets, PartyRole localRole, Rng rng, Func<PartyRole, bool>? allowed = null)
    {
        var asked = setting.Resolve(localRole).Where(s => s.Value && allowed?.Invoke(s.Role) != false).Select(s => s.Role).ToList();
        foreach (var role in asked.Where(r => !targets.Contains(r)))
        {
            var replaceable = Enumerable.Range(0, targets.Count).Where(i => !asked.Contains(targets[i])).ToList();
            if (replaceable.Count == 0) return;
            targets[replaceable[rng.Next(replaceable.Count)]] = role;
        }
    }

    // The one seat that asked, or null for the fight's own roll.
    public static PartyRole? Asked(this PerRoleSetting<bool> setting, PartyRole localRole, Func<PartyRole, bool> allowed)
        => setting.Resolve(localRole).Where(s => s.Value && allowed(s.Role)).Select(s => (PartyRole?)s.Role).FirstOrDefault();
}
