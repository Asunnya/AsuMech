using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Uwu.UltimateAnnihilation;

public sealed class UltimateAnnihilationSettingsWindow
{
    public UltimateAnnihilationStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own rows sit in this panel; a host assigns seats from the Multiplayer window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.IfritCorner = IfritCorner.Random;
            Overrides.UltimaPushedBelowHalf = false;
            if (solo) Overrides.SearingWind.Mine = null;
            if (solo) Overrides.FlamingCrush.Mine = null;
        }

        if (!SettingsGrid.Begin("##ultimateannihilation")) return;
        DrawIfritCorner();
        DrawUltimaHp();
        if (solo) DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.SearingWind.Clear();
            Overrides.FlamingCrush.Clear();
        }
        if (SettingsGrid.Begin("##ultimateannihilationplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##ultimateannihilationseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Searing Wind set:", Overrides.SearingWind);
            SettingsGrid.ForcedRecapRow("Flaming Crush set:", Overrides.FlamingCrush);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        UwuSettings.CarryRow("Searing Wind (healer only):", "searingwind", Overrides.SearingWind, editingSeat);
        UwuSettings.CarryRow("Flaming Crush (DPS only):", "flamingcrush", Overrides.FlamingCrush, editingSeat);
    }

    private void DrawIfritCorner()
    {
        var v = Overrides.IfritCorner;
        SettingsGrid.Row("Ifrit:");
        if (ImGui.RadioButton("Random##ifritcorner", v == IfritCorner.Random)) Overrides.IfritCorner = IfritCorner.Random;
        ImGui.SameLine();
        if (ImGui.RadioButton("South-east##ifritcorner", v == IfritCorner.SouthEast)) Overrides.IfritCorner = IfritCorner.SouthEast;
        ImGui.SameLine();
        if (ImGui.RadioButton("South-west##ifritcorner", v == IfritCorner.SouthWest)) Overrides.IfritCorner = IfritCorner.SouthWest;
    }

    private void DrawUltimaHp()
    {
        var v = Overrides.UltimaPushedBelowHalf;
        SettingsGrid.Row("Ultima HP after Homing Lasers:");
        if (ImGui.RadioButton("Above 50%##ultimahp", !v)) Overrides.UltimaPushedBelowHalf = false;
        ImGui.SameLine();
        if (ImGui.RadioButton("Pushed below 50%##ultimahp", v)) Overrides.UltimaPushedBelowHalf = true;
    }
}
