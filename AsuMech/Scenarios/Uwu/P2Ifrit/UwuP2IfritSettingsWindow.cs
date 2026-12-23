using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Uwu.P2Ifrit;

public sealed class UwuP2IfritSettingsWindow
{
    public UwuP2IfritStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own rows sit in this panel; a host assigns seats from the Multiplayer window.
    public void Draw()
    {
        if (PerRole.SeatsActive) return;
        if (ImGui.Button("Auto")) Overrides.SearingWind.Mine = null;
        if (!SettingsGrid.Begin("##uwup2ifrit")) return;
        DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.SearingWind.Clear();
        }
        if (SettingsGrid.Begin("##uwup2ifritplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##uwup2ifritseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Searing Wind set:", Overrides.SearingWind);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.PlayerRow("Searing Wind (healer only):");
        var choice = Overrides.SearingWind.Effective(editingSeat);
        if (ImGui.RadioButton("Random##searingwind", choice is null)) Overrides.SearingWind.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("1st + 3rd Howl##searingwind", choice == SearingWindChoice.FirstAndThirdHowl)) Overrides.SearingWind.Set(editingSeat, SearingWindChoice.FirstAndThirdHowl);
        ImGui.SameLine();
        if (ImGui.RadioButton("2nd Howl##searingwind", choice == SearingWindChoice.SecondHowl)) Overrides.SearingWind.Set(editingSeat, SearingWindChoice.SecondHowl);
    }
}
