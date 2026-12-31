using System;
using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Top.P2LimitlessSynergy;

public sealed class TopP2LimitlessSynergySettingsWindow
{
    public TopP2LimitlessSynergyStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            ResetAll();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##limitless"))
        {
            DrawBlades();
            Overrides.ArrowClock = ClockRow("Arrow clone:", "arrow", Overrides.ArrowClock);
            Overrides.ShieldClock = ClockRow("Shield clone:", "shield", Overrides.ShieldClock);
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) ResetPerPlayer();
        if (SettingsGrid.Begin("##limitlessplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##limitlessseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Tethers set:", Overrides.Tether);
            SettingsGrid.ForcedRecapRow("Arrows set:", Overrides.Arrow);
            SettingsGrid.ForcedRecapRow("Meteors set:", Overrides.Prey);
            SettingsGrid.ForcedRecapRow("Beyond Defense set:", Overrides.BeyondDefense);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        YesNoRow("starts with a tether:", "tether", Overrides.Tether);
        YesNoRow("arrow:", "arrowon", Overrides.Arrow);
        YesNoRow("meteor:", "prey", Overrides.Prey);
        YesNoRow("Beyond Defense:", "beyond", Overrides.BeyondDefense);
    }

    private void ResetAll()
    {
        Overrides.Blades = null;
        Overrides.ArrowClock = null;
        Overrides.ShieldClock = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.Tether.Clear();
        Overrides.Arrow.Clear();
        Overrides.Prey.Clear();
        Overrides.BeyondDefense.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.Tether.Mine = null;
        Overrides.Arrow.Mine = null;
        Overrides.Prey.Mine = null;
        Overrides.BeyondDefense.Mine = null;
    }

    private void DrawBlades()
    {
        SettingsGrid.Row("Omega-M's sword clone:");
        if (ImGui.RadioButton("Auto##blades", Overrides.Blades == null)) Overrides.Blades = null;
        foreach (var corner in Enum.GetValues<BladeCorner>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{corner}##blades", Overrides.Blades == corner)) Overrides.Blades = corner;
        }
    }

    private static int? ClockRow(string label, string id, int? value)
    {
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto##{id}", value == null)) value = null;
        for (var clock = 1; clock <= 12; clock++)
        {
            if (clock != 7) ImGui.SameLine();
            if (ImGui.RadioButton($"{clock}##{id}", value == clock)) value = clock;
        }
        return value;
    }

    private void YesNoRow(string label, string id, PerRoleSetting<bool> setting)
    {
        var value = setting.Effective(editingSeat);
        SettingsGrid.PlayerRow(label);
        if (ImGui.RadioButton($"Auto##{id}", value == null)) setting.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"Yes##{id}", value == true)) setting.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton($"No##{id}", value == false)) setting.Set(editingSeat, false);
    }
}
