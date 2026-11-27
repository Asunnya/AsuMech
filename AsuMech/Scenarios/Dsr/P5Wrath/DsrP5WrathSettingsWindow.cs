using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Dsr.P5Wrath;

public sealed class DsrP5WrathSettingsWindow
{
    public DsrP5WrathStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##dsrp5wrath")) return;
        SettingsGrid.Row("Opener:");
        var skip = Overrides.SkipOpener;
        if (ImGui.Checkbox("Skip to Wrath of the Heavens##dsrp5wrathskip", ref skip)) Overrides.SkipOpener = skip;
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Leaves out Thordan's arrival and the autos on the tank; the run opens a few seconds before Wrath of the Heavens.");
        SettingsGrid.End();
    }
}
