using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Native.Implementations;
using AsuMech.Core.Native.Implementations.Interop;
using AsuMech.Windows.Asu;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace AsuMech.Windows;

public enum SettingsPage { General, Window, Fight, Learn, Recordings, Multiplayer, Advanced }

public sealed partial class ConfigWindow : Window, IDisposable
{
    private const float DefaultWidthPx = 760f;
    private const float DefaultHeightPx = 560f;
    private const float MinWidthPx = 520f;
    private const float MinHeightPx = 340f;
    private const float AlertDotPx = 3.5f;
    private static readonly SettingsPage[] Pages = Enum.GetValues<SettingsPage>();

    private readonly Plugin plugin;
    private readonly Configuration configuration;
    private string customRelayUrl;
    private string relayPassword;
    private bool askedForLocations;
    private IDisposable? theme;

    public SettingsPage Page { get; set; } = SettingsPage.General;

    public ConfigWindow(Plugin plugin) : base("AsuMech Settings###AsuMechSettings")
    {
        // The menu stays put; only the page scrolls.
        Flags = ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
        Size = new Vector2(DefaultWidthPx, DefaultHeightPx);
        SizeCondition = ImGuiCond.FirstUseEver;

        this.plugin = plugin;
        configuration = Plugin.Config;
        customRelayUrl = configuration.RelayServerUrl;
        relayPassword = configuration.TokenForRelay(configuration.ActiveRelayUrl());
    }

    public void Dispose() => SaveAccent();

    public override void OnClose() => SaveAccent();

    public override void PreDraw()
    {
        var scale = configuration.UseNewLayout ? AsuTheme.UserScale : 1f;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(MinWidthPx, MinHeightPx) * scale,
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
        if (configuration.UseNewLayout) theme = AsuTheme.Push();
    }

    public override void PostDraw()
    {
        theme?.Dispose();
        theme = null;
    }

    public override void Draw()
    {
        DrawMenu();
        ImGui.SameLine();
        var line = ImGui.GetCursorScreenPos();
        ImGui.GetWindowDrawList().AddLine(line, line with { Y = line.Y + ImGui.GetContentRegionAvail().Y }, ImGui.GetColorU32(ImGuiCol.Separator));
        ImGui.SetCursorScreenPos(line with { X = line.X + ImGui.GetStyle().ItemSpacing.X * 2f });
        // An id per page, so each keeps its own scroll.
        if (ImGui.BeginChild($"##settings-{Page}", ImGui.GetContentRegionAvail())) DrawPage();
        ImGui.EndChild();
    }

    private void DrawMenu()
    {
        const string support = "Support AsuMech";
        var padding = ImGui.GetStyle().FramePadding;
        var width = Pages.Max(p => Flow.TextWidth(p.ToString())) + padding.X * 4f;
        width = MathF.Max(width, Flow.ButtonWidth(support));
        if (ImGui.BeginChild("##settings-menu", new Vector2(width, ImGui.GetContentRegionAvail().Y)))
        {
            foreach (var page in Pages) DrawMenuItem(page, width, padding);
            ImGui.SetCursorPosY(MathF.Max(ImGui.GetCursorPosY(), ImGui.GetWindowHeight() - ImGui.GetFrameHeight()));
            if (ImGui.Button(support, new Vector2(width, 0f))) Plugin.Support.Toggle();
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Ko-fi, Pix");
        }
        ImGui.EndChild();
    }

    private void DrawMenuItem(SettingsPage page, float width, Vector2 padding)
    {
        var at = ImGui.GetCursorScreenPos();
        var size = new Vector2(width, ImGui.GetFrameHeight());
        if (ImGui.InvisibleButton($"##menu-{page}", size)) Page = page;
        var hovered = ImGui.IsItemHovered();
        var draw = ImGui.GetWindowDrawList();
        if (page == Page || hovered)
            draw.AddRectFilled(at, at + size, ImGui.GetColorU32(page == Page ? ImGuiCol.HeaderActive : ImGuiCol.FrameBg), ImGui.GetStyle().FrameRounding);
        draw.AddText(at + padding, ImGui.GetColorU32(page == Page || hovered ? ImGuiCol.Text : ImGuiCol.TextDisabled), page.ToString());
        if (page != SettingsPage.Advanced || RunsBlocked is not { } blocked) return;
        draw.AddCircleFilled(new Vector2(at.X + size.X - padding.X, at.Y + size.Y * 0.5f), AlertDotPx * SettingsRows.Scale, AsuTheme.U32(AsuTheme.Bad));
        if (hovered) ImGui.SetTooltip(blocked);
    }

    private static string? RunsBlocked
        => !OpcodeUpdater.Downloading && ZoneControl.OpcodeRefusal is { } refusal ? $"Runs can't start: {refusal}." : null;

    private void DrawPage()
    {
        switch (Page)
        {
            case SettingsPage.General: DrawGeneral(); break;
            case SettingsPage.Window: DrawWindowPage(); break;
            case SettingsPage.Fight: DrawFight(); break;
            case SettingsPage.Learn: DrawLearn(); break;
            case SettingsPage.Recordings: DrawRecordings(); break;
            case SettingsPage.Multiplayer: DrawMultiplayer(); break;
            case SettingsPage.Advanced: DrawAdvanced(); break;
        }
    }
}
