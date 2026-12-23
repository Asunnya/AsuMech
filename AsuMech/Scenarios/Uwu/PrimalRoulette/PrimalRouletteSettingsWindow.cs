using System.Linq;
using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Uwu.PrimalRoulette;

public sealed class PrimalRouletteSettingsWindow
{
    public PrimalRouletteStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own rows sit in this panel; a host assigns seats from the Multiplayer window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.Order = null;
            if (solo) Overrides.Viscous.Mine = null;
        }

        if (!SettingsGrid.Begin("##primalroulette")) return;
        DrawOrder();
        if (solo) DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.Viscous.Clear();
        }
        if (SettingsGrid.Begin("##primalrouletteplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##primalrouletteseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Viscous set:", Overrides.Viscous);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        UwuSettings.CarryRow("Viscous Aetheroplasm:", "viscous", Overrides.Viscous, editingSeat);
    }

    private void DrawOrder()
    {
        SettingsGrid.Row("Roulette order:");
        if (ImGui.RadioButton("Random##rouletteorder", Overrides.Order == null)) Overrides.Order = null;
        for (var i = 0; i < PrimalRouletteState.Orders.Length; i++)
        {
            ImGui.SameLine();
            var label = string.Join(" > ", PrimalRouletteState.Orders[i].Select(p => p.ToString()));
            if (ImGui.RadioButton($"{label}##rouletteorder{i}", Overrides.Order == i)) Overrides.Order = i;
        }
    }
}
