using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Dsr.P2Thordan;

public sealed class DsrP2ThordanSettingsWindow
{
    private static readonly string[] KnightLabels = ["As the strat", "Left", "Right"];

    public DsrP2ThordanStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) (Overrides.MeteorOnMe, Overrides.MainTankKnight) = (null, null);

        if (SettingsGrid.Begin("##dsrp2thordan"))
        {
            SettingsGrid.Row("Main tank's knight at Strength of the Ward:");
            var knight = Overrides.MainTankKnight is { } side ? (int)side + 1 : 0;
            SettingsGrid.ItemWidth(140);
            if (ImGui.Combo("##dsrknight", ref knight, KnightLabels, KnightLabels.Length))
                Overrides.MainTankKnight = knight == 0 ? null : (KnightSide)(knight - 1);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip("Facing Thordan, the knight whose tether the main tank takes; the off tank takes the other one. NAUR's plan has the main tank on the right, OCE's and LPDU's on the left.");

            SettingsGrid.Row("Meteor:");
            if (ImGui.RadioButton("Random##dsrmeteor", Overrides.MeteorOnMe != true)) Overrides.MeteorOnMe = null;
            ImGui.SameLine();
            if (ImGui.RadioButton("Always on me##dsrmeteor", Overrides.MeteorOnMe == true)) Overrides.MeteorOnMe = true;
            SettingsGrid.End();
        }
    }
}
