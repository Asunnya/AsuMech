#if DEBUG
using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using AsuMech.Core.SimObjects;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using AsuMech.Windows.Asu;

namespace AsuMech.Windows;

// The Debug tools as a searchable list with one open at a time, shared by both main windows so they drive the one DebugMenu and its hooks.
internal static class DebugSection
{
    private const string SessionDisabledReason = "Disabled in a multiplayer session.";

    // In font heights, so both windows' own sizes apply.
    private const float HeightEm = 24f;
    private const float ListWidthEm = 13f;
    private const float ListMaxShare = 0.4f;

    private static string query = "";
    private static string selected = "Seed";

    public static void Draw(ScenarioPicker picker, DebugMenu menu, bool inSession)
    {
        DebugTool[] tools =
        [
            new("Run", "Seed", "random last reuse copy clear", () => DrawSeedControl(picker)),
            new("Run", "Speed", "x1 x2 x3 x4", () => DrawSpeed(menu, inSession)),
            new("Run", "Player", "bot controls player ai", () => DrawBotControlsPlayer(inSession)),
            .. menu.Tools,
        ];
        var em = ImGui.GetFontSize();
        var height = HeightEm * em;
        var listWidth = MathF.Min(ListWidthEm * em, ImGui.GetContentRegionAvail().X * ListMaxShare);

        ImGui.BeginGroup();
        ImGui.SetNextItemWidth(listWidth);
        ImGui.InputTextWithHint("##debug-search", "Find a tool or id…", ref query, 64);
        if (ImGui.BeginChild("##debug-list", new Vector2(listWidth, height - ImGui.GetFrameHeightWithSpacing())))
            DrawList(tools);
        ImGui.EndChild();
        ImGui.EndGroup();

        ImGui.SameLine(0f, em);
        if (ImGui.BeginChild("##debug-tool", new Vector2(0f, height), false, ImGuiWindowFlags.HorizontalScrollbar) && tools.FirstOrDefault(t => t.Name == selected) is { } tool)
        {
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(tool.Name);
            ImGui.Separator();
            ImGui.PushID(tool.Name);
            tool.Draw();
            ImGui.PopID();
        }
        ImGui.EndChild();
    }

    private static void DrawList(DebugTool[] tools)
    {
        var groups = DebugTool.Find(tools, query);
        if (groups.Count == 0) ImGui.TextDisabled("Nothing found.");
        foreach (var (group, found) in groups)
        {
            ImGui.TextDisabled(group);
            foreach (var tool in found)
                if (ImGui.Selectable($"{tool.Name}##debug-pick", tool.Name == selected)) selected = tool.Name;
        }
    }

    private static void DrawSpeed(DebugMenu menu, bool inSession)
    {
        ImGui.BeginDisabled(inSession);
        ImGui.BeginGroup();
        menu.DrawSpeedControl();
        ImGui.EndGroup();
        ImGui.EndDisabled();
        if (inSession && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(SessionDisabledReason);
    }

    private static void DrawSeedControl(ScenarioPicker picker)
    {
        ImGui.SetNextItemWidth(120f * ImGuiHelpers.GlobalScale);
        var seedText = picker.SeedText;
        if (ImGui.InputTextWithHint("Seed##run-seed", "random", ref seedText, 16, ImGuiInputTextFlags.CharsDecimal))
            picker.SeedText = seedText;
        if (seedText.Length > 0)
        {
            ImGui.SameLine();
            if (ImGui.SmallButton("Clear##run-seed")) picker.SeedText = "";
        }

        // The world keeps its last run's Rng until the next start reseeds it.
        var lastText = Plugin.Game.World.Rng.Seed.ToString(CultureInfo.InvariantCulture);
        ImGui.TextUnformatted($"Last seed: {lastText}");
        ImGui.SameLine();
        if (ImGui.SmallButton("Reuse##last-seed")) picker.SeedText = lastText;
        ImGui.SameLine();
        if (ImGui.SmallButton("Copy##last-seed")) ImGui.SetClipboardText(lastText);
    }

    // In a session MultiplayerManager owns DebugBotControl.Enabled per run, so route through its
    // sticky toggle (as the Party panel does); solo nothing else writes the flag.
    private static void DrawBotControlsPlayer(bool inSession)
    {
        var mp = Plugin.Multiplayer;
        if (inSession)
        {
            var botControlled = mp.DebugBotControlled;
            ImGui.BeginDisabled(mp.Session.Started);
            if (Pills.Checkbox("Bot controls player##bot-controls-player", ref botControlled))
                mp.SetDebugBotControlled(botControlled);
            ImGui.EndDisabled();
        }
        else
        {
            var enabled = DebugBotControl.Enabled;
            if (Pills.Checkbox("Bot controls player##bot-controls-player", ref enabled))
                DebugBotControl.Enabled = enabled;
        }
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(inSession
                ? "Your seat is driven by the strat's AI. Locked once the fight starts."
                : "Your character is driven by the strat's AI, like a bot in your role.");
    }
}
#endif
