using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Dsr.P3Nidhogg;

public sealed class DsrP3NidhoggSettingsWindow
{
    public DsrP3NidhoggStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own debuff sits in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        if (PerRole.SeatsActive) return;
        if (ImGui.Button("Auto"))
        {
            Overrides.PlayerLine.Mine = null;
            Overrides.PlayerArrow.Mine = null;
        }

        if (SettingsGrid.Begin("##dsrp3nidhogg"))
        {
            DrawPlayerRows("My debuff:", "My arrow:");
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.PlayerLine.Clear();
            Overrides.PlayerArrow.Clear();
        }
        if (SettingsGrid.Begin("##dsrp3nidhoggplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp3seat", editingSeat);
            DrawPlayerRows("debuff:", "arrow:");
            SettingsGrid.ForcedRecapRow("Debuffs set:", Overrides.PlayerLine);
            SettingsGrid.ForcedRecapRow("Arrows set:", Overrides.PlayerArrow);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows(string lineLabel, string arrowLabel)
    {
        var line = Overrides.PlayerLine.Effective(editingSeat);
        SettingsGrid.Row(lineLabel);
        if (ImGui.RadioButton("Random##dsrline", line == null)) Overrides.PlayerLine.Set(editingSeat, null);
        for (var n = 1; n <= DsrP3NidhoggState.Dives; n++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Ordinal(n)} in Line##dsrline", line == n)) Overrides.PlayerLine.Set(editingSeat, n);
        }

        var arrow = Overrides.PlayerArrow.Effective(editingSeat);
        SettingsGrid.Row(arrowLabel);
        if (ImGui.RadioButton("Random##dsrarrow", arrow == null)) Overrides.PlayerArrow.Set(editingSeat, null);
        foreach (var kind in new[] { DiveArrow.Circle, DiveArrow.Up, DiveArrow.Down })
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{kind}##dsrarrow", arrow == kind)) Overrides.PlayerArrow.Set(editingSeat, kind);
        }
    }

    private static string Ordinal(int line) => line switch { 1 => "First", 2 => "Second", _ => "Third" };
}
