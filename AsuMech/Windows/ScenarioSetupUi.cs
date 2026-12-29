using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AsuMech.Windows;

// The setup rows (role, region, strat, waymarks) over the shared ScenarioPicker, drawn inside a
// SettingsGrid by both main windows.
internal static class ScenarioSetupUi
{
    private const float DropdownWidth = 180f;

    // Index 0 = Auto (null override); indices 1..8 map to (PartyRole)(idx - 1).
    internal static readonly string[] RoleLabels = ["Auto", "MT", "OT", "H1", "H2", "M1", "M2", "R1", "R2"];

    internal static void DrawRoleSelector(ScenarioPicker picker)
    {
        var idx = picker.RoleOverride is { } role ? (int)role + 1 : 0;
        SettingsGrid.Row("Role:");
        ImGui.SetNextItemWidth(DropdownWidth * ImGuiHelpers.GlobalScale);
        if (ImGui.Combo("##role", ref idx, RoleLabels, RoleLabels.Length))
            picker.ChooseRole(idx == 0 ? null : (PartyRole)(idx - 1));
    }

    // Hidden unless the scenario offers a choice. Grouped scenarios get a region-button row above a
    // dropdown filtered to that region.
    internal static void DrawStratSelector(ScenarioPicker picker, bool guest)
    {
        if (picker.Scenario is not { } scenario) return;
        var strats = scenario.AiStrats;
        var groups = ScenarioPicker.StratGroups(scenario);
        if (groups.Count == 0 && strats.Count <= 1) return;
        ImGui.BeginDisabled(guest);
        if (groups.Count > 0)
            DrawGroupedStratSelector(picker, strats, groups);
        else
        {
            var labels = new string[strats.Count];
            for (var i = 0; i < strats.Count; i++) labels[i] = strats[i].Name;
            SettingsGrid.Row("Strategy:");
            ImGui.SetNextItemWidth(DropdownWidth * ImGuiHelpers.GlobalScale);
            var strat = picker.Strat;
            if (ImGui.Combo("##strat", ref strat, labels, labels.Length)) picker.SelectStrat(strat);
        }
        ImGui.EndDisabled();
        if (guest && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip("Only the host's selection is used in multiplayer.");
    }

    private static void DrawGroupedStratSelector(ScenarioPicker picker, IReadOnlyList<IScenarioAi> strats, IReadOnlyList<string> groups)
    {
        SettingsGrid.Row("Region:");
        for (var i = 0; i < groups.Count; i++)
        {
            if (i > 0) ImGui.SameLine();
            var group = groups[i];
            var selected = picker.StratGroup == group;
            if (selected) ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetColorU32(ImGuiCol.ButtonActive));
            ImGui.PushID($"region{i}");
            if (ImGui.Button(group)) picker.SelectGroup(group);
            ImGui.PopID();
            if (selected) ImGui.PopStyleColor();
        }

        var filtered = picker.RegionStrats();
        SettingsGrid.Row("Strategy:");
        if (filtered.Count == 0)
        {
            ImGui.TextDisabled("(no strats for this region yet)");
            return;
        }

        var localIdx = filtered.IndexOf(picker.Strat);
        var labels = new string[filtered.Count];
        for (var i = 0; i < filtered.Count; i++) labels[i] = strats[filtered[i]].Name;
        ImGui.SetNextItemWidth(DropdownWidth * ImGuiHelpers.GlobalScale);
        if (ImGui.Combo("##strat", ref localIdx, labels, labels.Length))
            picker.SelectStrat(filtered[localIdx]);
    }

    // Changing it while a scenario is loaded re-places the markers immediately.
    internal static void DrawWaymarkSelector(ScenarioPicker picker, bool guest)
    {
        if (picker.Scenario is not { } scenario) return;
        var zone = scenario.Phase.Zone;
        var presets = ZoneWaymarks.For(zone);
        if (guest && presets.Count <= 1) return;

        var labels = new string[presets.Count];
        for (var i = 0; i < presets.Count; i++) labels[i] = presets[i].Name;

        SettingsGrid.Row("Waymarks:");
        ImGui.BeginDisabled(guest);
        ImGui.SetNextItemWidth(DropdownWidth * ImGuiHelpers.GlobalScale);
        var waymark = picker.Waymark;
        if (ImGui.Combo("##waymarks", ref waymark, labels, labels.Length)) Choose(picker, waymark);
        ImGui.SameLine();
        if (ImGui.Button("Paste##waymarks")) Import(picker, zone);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Adds the waymark preset in your clipboard (JSON, as waymark preset plugins copy it) to this arena's list.");
        if (ZoneWaymarks.IsImported(zone, picker.Waymark))
        {
            ImGui.SameLine();
            if (ImGui.Button("Remove##waymarks")) Remove(picker, zone);
        }
        ImGui.EndDisabled();
        if (importError.Length > 0) ImGui.TextDisabled(importError);
    }

    private static string importError = "";

    private static void Choose(ScenarioPicker picker, int index)
    {
        picker.SelectWaymark(index);
        var zone = picker.Scenario!.Phase.Zone;
        Plugin.Practice.UseWaymarks(zone, index);
        var presets = ZoneWaymarks.For(zone);
        if (Plugin.Game.World.Map.IsInInstance && index >= 0 && index < presets.Count)
            Plugin.Game.World.PlacePlayerWaymarks(presets[index].Markers, picked: index > 0);
    }

    private static void Import(ScenarioPicker picker, IZone zone)
    {
        var json = ImGui.GetClipboardText() ?? "";
        if (WaymarkPresetImport.Parse(json, zone.Origin, out var error) is null)
        {
            importError = error;
            return;
        }
        importError = "";
        Plugin.Config.ImportedWaymarks.Add(new ImportedWaymarks { Territory = zone.TerritoryId, Json = json });
        Plugin.Config.Save();
        Choose(picker, ZoneWaymarks.For(zone).Count - 1);
    }

    private static void Remove(ScenarioPicker picker, IZone zone)
    {
        var nth = picker.Waymark - zone.WaymarkPresets.Count;
        var mine = Plugin.Config.ImportedWaymarks.Where(w => w.Territory == zone.TerritoryId).ToList();
        if (nth < 0 || nth >= mine.Count) return;
        Plugin.Config.ImportedWaymarks.Remove(mine[nth]);
        Plugin.Config.Save();
        Choose(picker, 0);
    }

    internal static void DrawSetupGrid(ScenarioPicker picker, bool inSession, bool guest)
    {
        if (!SettingsGrid.Begin("##scenario-setup-grid")) return;
        if (!inSession) DrawRoleSelector(picker);
        DrawStratSelector(picker, guest);
        DrawWaymarkSelector(picker, guest);
        SettingsGrid.End();
    }
}
