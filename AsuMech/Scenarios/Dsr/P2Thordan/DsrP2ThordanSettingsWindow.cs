using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Dsr.P2Thordan;

public sealed class DsrP2ThordanSettingsWindow
{
    private static readonly string[] KnightLabels = ["As the strat", "Left", "Right"];

    public DsrP2ThordanStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own meteor sits in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.MainTankKnight = null;
            if (solo) Overrides.Meteor.Mine = null;
        }

        if (SettingsGrid.Begin("##dsrp2thordan"))
        {
            SettingsGrid.Row("Main tank's knight at Strength of the Ward:");
            var knight = Overrides.MainTankKnight is { } side ? (int)side + 1 : 0;
            SettingsGrid.ItemWidth(140);
            if (ImGui.Combo("##dsrknight", ref knight, KnightLabels, KnightLabels.Length))
                Overrides.MainTankKnight = knight == 0 ? null : (KnightSide)(knight - 1);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip("Facing Thordan, the knight whose tether the main tank takes; the off tank takes the other one. NAUR's plan has the main tank on the right, OCE's and LPDU's on the left.");

            if (solo) DrawMeteor("Meteor:", "Always on me");
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) Overrides.Meteor.Clear();
        if (SettingsGrid.Begin("##dsrp2thordanplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp2seat", editingSeat);
            DrawMeteor("meteor:", "Always");
            SettingsGrid.ForcedRecapRow("Meteors set:", Overrides.Meteor);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawMeteor(string label, string always)
    {
        var forced = Overrides.Meteor.Effective(editingSeat) == true;
        SettingsGrid.Row(label);
        if (ImGui.RadioButton("Random##dsrmeteor", !forced)) Overrides.Meteor.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{always}##dsrmeteor", forced)) Overrides.Meteor.Set(editingSeat, true);
    }
}
