using System.Linq;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.M11s.OrbitalOmen;

public sealed class M11sOrbitalOmenSettingsWindow
{
    private static readonly string[] PatternLabels =
        ["Random", .. M11sOrbitalOmenState.Patterns.Select(p => string.Join(" ", p.Select(pair => $"({pair.North},{pair.East})")))];

    private static readonly string[] KrWallLabels = ["First time: T2 invulns both lines", "Second time: tanks share and swap"];

    public M11sOrbitalOmenStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.Pattern = null;
            Overrides.KrSecondOmen = false;
        }

        if (SettingsGrid.Begin("##m11sorbital"))
        {
            SettingsGrid.Row("Line pairs (x, z) in order:");
            var selected = (Overrides.Pattern ?? -1) + 1;
            SettingsGrid.ItemWidth(260);
            ImGui.Combo("##m11spattern", ref selected, PatternLabels, PatternLabels.Length);
            Overrides.Pattern = selected == 0 ? null : selected - 1;

            SettingsGrid.Row("KR Great Wall of Fire:");
            var wall = Overrides.KrSecondOmen ? 1 : 0;
            SettingsGrid.ItemWidth(260);
            ImGui.Combo("##m11skrwall", ref wall, KrWallLabels, KrWallLabels.Length);
            Overrides.KrSecondOmen = wall == 1;
            SettingsGrid.End();
        }
    }
}
