using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Uwu.P3Titan;

public sealed class UwuP3TitanSettingsWindow
{
    public UwuP3TitanStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own rows sit in this panel; a host assigns seats from the Multiplayer window.
    public void Draw()
    {
        if (PerRole.SeatsActive) return;
        if (ImGui.Button("Auto")) Overrides.FirstGaol.Mine = null;
        if (!SettingsGrid.Begin("##uwup3titan")) return;
        DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.FirstGaol.Clear();
        }
        if (SettingsGrid.Begin("##uwup3titanplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##uwup3titanseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("First gaols set:", Overrides.FirstGaol);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        UwuSettings.CarryRow("one of the first gaols:", "titangaols", Overrides.FirstGaol, editingSeat);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("The main tank is never gaoled, so this does nothing for that seat.");
    }
}
