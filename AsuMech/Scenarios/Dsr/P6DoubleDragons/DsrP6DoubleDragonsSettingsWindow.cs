using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Dsr.P6DoubleDragons;

public sealed class DsrP6DoubleDragonsSettingsWindow(bool secondHalf)
{
    public DsrP6DoubleDragonsStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            if (secondHalf) Overrides.SecondWyrmsbreathSpots = KrSecondWyrmsbreath.FixedSpots;
            else Overrides.AkhMornRoute = KrAkhMornRoute.Diagonal;
        }

        if (!SettingsGrid.Begin("##dsrp6dragons")) return;
        if (secondHalf) DrawSecondWyrmsbreath();
        else DrawAkhMorn();
        SettingsGrid.End();
    }

    private void DrawAkhMorn()
    {
        SettingsGrid.Row("KR Akh Morn:");
        if (ImGui.RadioButton("Diagonal (from a corner)", Overrides.AkhMornRoute == KrAkhMornRoute.Diagonal)) Overrides.AkhMornRoute = KrAkhMornRoute.Diagonal;
        ImGui.SameLine();
        if (ImGui.RadioButton("Cross (from an edge)", Overrides.AkhMornRoute == KrAkhMornRoute.Cross)) Overrides.AkhMornRoute = KrAkhMornRoute.Cross;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Only the KR strat has both. The whole party stacks, so one choice counts for everyone.");
    }

    private void DrawSecondWyrmsbreath()
    {
        SettingsGrid.Row("KR Wyrmsbreath 2:");
        if (ImGui.RadioButton("Fixed spots", Overrides.SecondWyrmsbreathSpots == KrSecondWyrmsbreath.FixedSpots)) Overrides.SecondWyrmsbreathSpots = KrSecondWyrmsbreath.FixedSpots;
        ImGui.SameLine();
        if (ImGui.RadioButton("South 3/3", Overrides.SecondWyrmsbreathSpots == KrSecondWyrmsbreath.SouthThreeAndThree)) Overrides.SecondWyrmsbreathSpots = KrSecondWyrmsbreath.SouthThreeAndThree;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Only the KR strat has both. The spots depend on each other, so one choice counts for everyone.");
    }
}
