using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Game.Geometry;
using AsuMech.Learn;
using AsuMech.Learn.Toolbox;
using AsuMech.Learn.Tools;
using AsuMech.Network;
using AsuMech.Windows.Asu;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace AsuMech.Windows.Learn;

// The lesson's toolbox plan, one step at a time, top-down and north-up. Follows the running lesson
// unless the player browses; browsing never touches the simulation.
internal sealed class ToolboxViewer : Window
{
    private const float DefaultSizePx = 340f;
    // The toolbox's own "Main Boss" marker is unused when adds stand in, and authors park what they
    // don't need in a corner; an enemy past the wall anywhere else is part of the fight.
    private const float ArenaYalms = 32f;
    private const float ArenaMarginYalms = 2f;
    private const float ParkedCornerYalms = 19.5f;
    private const float PlayerIconPx = 24f;
    private const float EnemyIconPx = 28f;
    private const float OpacitySliderPx = 90f;
    private const float MinOpacity = 0.1f;
    private const float OtherRoleAlpha = 0.3f;
    private const float MinMapPx = 120f;
    private const float MaxMapLabelFraction = 0.4f;
    // The drawing keeps this much of the height; text that doesn't fit under it scrolls.
    private const float MinMapHeightFraction = 0.6f;
    // The floor is a shade off the window; its edge needs a line the eye can find.
    private const float ArenaEdgePx = 1.5f;

    private ToolboxPlan? plan;
    private LessonToolbox? link;
    private LessonDirector? subscribed;
    private int shown;
    // The plan steps the lesson links, in plan order; a plan covering a whole fight shows only this
    // mechanic's part. Empty means the lesson links none, so every step is shown.
    private List<int> own = [];
    private bool follow = true;
    private PartyRole role;
    private ActiveStep? followed;
    private Dictionary<string, string> rolls = [];

    public ToolboxViewer() : base("Toolbox###AsuMechToolbox")
    {
        Size = new Vector2(DefaultSizePx, DefaultSizePx + 120f);
        SizeCondition = ImGuiCond.FirstUseEver;
        RespectCloseHotkey = false;
    }

    public override void PreOpenCheck()
    {
        var session = LearnSession.Current;
        if (session is { Ended: false, Lesson: { } lesson } && lesson.Toolboxes.FirstOrDefault() is { } first && session.Level != LearnLevel.Exam)
        {
            if (!ReferenceEquals(subscribed, session.Director))
            {
                if (subscribed != null) subscribed.StepChanged -= OnStepChanged;
                subscribed = session.Director;
                subscribed.StepChanged += OnStepChanged;
                Open(first);
                role = session.Role;
                follow = true;
                followed = null;
            }
            IsOpen = plan != null;
        }
        else
        {
            if (subscribed != null) subscribed.StepChanged -= OnStepChanged;
            subscribed = null;
            IsOpen = false;
        }
    }

    private void Open(LessonToolbox toolbox)
    {
        link = toolbox;
        plan = ToolboxPlans.Load(toolbox.PlanId);
        own = plan is null ? [] : toolbox.AllPages.Where(i => i >= 0 && i < plan.Steps.Count).Distinct().Order().ToList();
        shown = own.Count > 0 ? own[0] : 0;
    }

    private void OnStepChanged(ActiveStep step)
    {
        if (follow) Show(step);
    }

    private void JumpToCurrent()
    {
        if (subscribed?.Current is { } step) Show(step);
    }

    private void Show(ActiveStep step)
    {
        if (link is null || step.Step is null) return;
        var id = MasteryStore.StepId(step.Step.Key);
        if (!link.Links(id) && LearnSession.Current?.Lesson?.Toolboxes.FirstOrDefault(t => t.Links(id)) is { } other && ToolboxPlans.Load(other.PlanId) != null) Open(other);
        rolls = LearnSession.Current is { } session ? StateSnapshot.Of(session.Scenario) : [];
        followed = step;
        FollowTheClock();
    }

    // One step can span several pages, and no new order comes to turn them.
    private void FollowTheClock()
    {
        if (link is null || followed?.Step is not { } step || LearnSession.Current is not { Ended: false } session) return;
        if (link.PageFor(MasteryStore.StepId(step.Key), rolls, session.World.Events.Elapsed, step.Key.Line) is { } index) shown = index;
    }

    private IDisposable? theme;

    public override void PreDraw() => theme = AsuTheme.Push();

    public override void PostDraw()
    {
        theme?.Dispose();
        theme = null;
    }

    public override void Draw()
    {
        if (plan is null) return;
        if (follow) FollowTheClock();
        var pages = own.Count > 0 ? own : Enumerable.Range(0, plan.Steps.Count).ToList();
        var page = Math.Max(0, pages.IndexOf(shown));
        shown = pages[page];
        var step = plan.Steps[shown];

        if (ImGuiComponents.IconButton("toolbox-prev", FontAwesomeIcon.ChevronLeft) && page > 0) { shown = pages[page - 1]; follow = false; }
        ImGui.SameLine();
        if (ImGuiComponents.IconButton("toolbox-next", FontAwesomeIcon.ChevronRight) && page < pages.Count - 1) { shown = pages[page + 1]; follow = false; }
        ImGui.SameLine();
        ImGui.TextUnformatted($"{page + 1}/{pages.Count}  {plan.Title(step)}");
        if (LearnSession.Current?.Lesson is { } lesson)
        {
            ImGui.SameLine();
            LessonVoteButtons.Draw(lesson, $"#{shown + 1} {plan.Title(step)}", LessonFeedback.Toolbox);
        }
        if (!follow)
        {
            ImGui.SameLine();
            using (AsuTheme.PushAccentButton())
                if (ImGui.SmallButton("Follow the run")) { follow = true; JumpToCurrent(); }
        }
        var config = Plugin.Config;
        using (AsuTheme.PushPill())
            if (Pills.Toggle("Markers##waymarks", config.ToolboxShowWaymarks)) { config.ToolboxShowWaymarks = !config.ToolboxShowWaymarks; config.Save(); }
        ImGui.SameLine();
        ImGui.SetNextItemWidth(OpacitySliderPx * ImGuiHelpers.GlobalScale);
        var opacity = config.ToolboxOpacity * 100f;
        if (ImGui.SliderFloat("Marker opacity", ref opacity, MinOpacity * 100f, 100f, "%.0f%%") || ImGui.IsItemDeactivatedAfterEdit())
        {
            config.ToolboxOpacity = Math.Clamp(opacity / 100f, MinOpacity, 1f);
            if (ImGui.IsItemDeactivatedAfterEdit()) config.Save();
        }

        // Labels that fit beside an object stay on the map; sentences go under it, where they wrap
        // instead of running past the arena's edge.
        var avail = ImGui.GetContentRegionAvail();
        var objects = step.Objects.Where(o => o.Hidden != true).ToList();
        var texts = objects.Where(o => o.Kind == "text" && o.Label.Trim().Length > 0 && !plan.Footer.Contains(o.Label.Trim())).ToList();
        var captions = texts.Where(o => !FitsOnMap(o.Label, avail.X)).Select(o => o.Label.Trim()).ToList();
        // Some authors write every step in its note rather than on the drawing, so the whole note shows.
        var noteLines = step.Note.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var note = noteLines.Count > 0 ? string.Join('\n', noteLines) : null;
        var below = captions.Concat(note is null ? Array.Empty<string>() : [note])
            .Sum(t => ImGui.CalcTextSize(t, false, avail.X).Y + ImGui.GetStyle().ItemSpacing.Y);
        var size = Math.Max(MinMapPx * ImGuiHelpers.GlobalScale, MapSize(avail, below));
        var origin = ImGui.GetCursorScreenPos();
        var centre = origin + new Vector2(size * 0.5f);
        var draw = ImGui.GetWindowDrawList();
        draw.PushClipRect(origin, origin + new Vector2(size), true);
        // The run's own fence while one is up, the zone's floor before that; the view spans the
        // floor plus a margin for objects authored past its edge.
        var arena = LearnSession.Current is { Ended: false } live ? live.World.ArenaShape ?? live.Scenario.Phase.Zone.Arena : null;
        var px = size / ArenaYalms;
        switch (arena)
        {
            case SquareArena square:
                px = size / (square.HalfWidth * 2f + ArenaMarginYalms * 2f);
                var half = new Vector2(square.HalfWidth * px);
                draw.AddRectFilled(centre - half, centre + half, AsuTheme.U32(AsuTheme.Element));
                draw.AddRect(centre - half, centre + half, AsuTheme.U32(AsuTheme.Muted), 0f, ImDrawFlags.None, ArenaEdgePx);
                break;
            case CircleArena circle:
                px = size / (circle.Radius * 2f + ArenaMarginYalms * 2f);
                draw.AddCircleFilled(centre, circle.Radius * px, AsuTheme.U32(AsuTheme.Element));
                draw.AddCircle(centre, circle.Radius * px, AsuTheme.U32(AsuTheme.Muted), 64, ArenaEdgePx);
                break;
            default:
                draw.AddCircleFilled(centre, size * 0.5f, AsuTheme.U32(AsuTheme.Element));
                draw.AddCircle(centre, size * 0.5f, AsuTheme.U32(AsuTheme.Muted), 64, ArenaEdgePx);
                break;
        }
        draw.AddText(new Vector2(centre.X - 4f, origin.Y), AsuTheme.U32(AsuTheme.Muted), "N");

        Vector2 At(ToolboxObject o) => centre + new Vector2(o.X, o.Z) * px;
        foreach (var o in objects.Where(o => o.Kind == "zone")) DrawZone(draw, o, At(o), px);
        foreach (var o in objects.Where(o => o.Kind == "tether")) DrawTether(draw, o, At(o), px);
        foreach (var o in objects.Where(o => o.Kind == "arrow")) DrawArrow(draw, o, At(o), px);
        if (config.ToolboxShowWaymarks)
            foreach (var o in objects.Where(o => o.Kind == "waymark")) DrawWaymark(draw, o, At(o), config.ToolboxOpacity);
        var hasAdds = objects.Any(o => o.Kind == "add");
        foreach (var o in objects.Where(o => o.Kind is "boss" or "add"))
        {
            if (IsParked(o) || (o.Kind == "boss" && hasAdds && o.Label == "Main Boss")) continue;
            DrawEnemy(draw, o, At(o), centre, size * 0.5f, px);
        }
        foreach (var o in objects.Where(o => o.Kind == "player")) DrawPlayer(draw, o, At(o));
        foreach (var o in texts.Where(o => FitsOnMap(o.Label, avail.X)))
        {
            var label = o.Label.Trim();
            var w = ImGui.CalcTextSize(label).X;
            var at = At(o) - new Vector2(w * 0.5f, ImGui.GetTextLineHeight() * 0.5f);
            at.X = Math.Clamp(at.X, origin.X, origin.X + size - w);
            draw.AddText(at, AsuTheme.U32(AsuTheme.Text), label);
        }
        draw.PopClipRect();
        ImGui.Dummy(new Vector2(size));

        if (below <= 0f) return;
        if (ImGui.BeginChild("##toolboxtext", ImGui.GetContentRegionAvail()))
            using (AsuTheme.PushTextColor(AsuTheme.Muted))
                foreach (var text in note is null ? captions : [.. captions, note])
                    ImGui.TextWrapped(text);
        ImGui.EndChild();
    }

    internal static float MapSize(Vector2 available, float textHeight)
        => Math.Min(available.X, Math.Max(available.Y - textHeight, available.Y * MinMapHeightFraction));

    private static bool FitsOnMap(string label, float width)
        => !label.Contains('\n') && ImGui.CalcTextSize(label.Trim()).X <= width * MaxMapLabelFraction;

    internal static bool IsParked(ToolboxObject o) => Math.Abs(o.X) > ParkedCornerYalms && Math.Abs(o.Z) > ParkedCornerYalms;

    // A boss standing outside the drawing shows at its edge, on the side it is on.
    internal static Vector2 OnMap(Vector2 at, Vector2 centre, float halfMap, float margin)
    {
        var half = Math.Max(0f, halfMap - margin);
        return new Vector2(Math.Clamp(at.X, centre.X - half, centre.X + half), Math.Clamp(at.Y, centre.Y - half, centre.Y + half));
    }

    private static void DrawEnemy(ImDrawListPtr draw, ToolboxObject o, Vector2 at, Vector2 centre, float halfMap, float px)
    {
        var hitbox = Math.Max(4f, o.Width * 0.5f * px);
        draw.AddCircle(at, hitbox, AsuTheme.U32(AsuTheme.Bad with { W = 0.6f }), 32, 1.5f);
        var r = EnemyIconPx * 0.5f * ImGuiHelpers.GlobalScale;
        at = OnMap(at, centre, halfMap, r + ImGui.GetTextLineHeight() + 2f);
        if (JobIcons.Enemy(o.Kind == "boss") is { } icon)
            draw.AddImage(icon.Handle, at - new Vector2(r), at + new Vector2(r));
        else
            draw.AddCircleFilled(at, r * 0.5f, AsuTheme.U32(AsuTheme.Bad));
        var w = ImGui.CalcTextSize(o.Label).X;
        var left = Math.Clamp(at.X - w * 0.5f, centre.X - halfMap, Math.Max(centre.X - halfMap, centre.X + halfMap - w));
        draw.AddText(new Vector2(left, at.Y + r + 2f), AsuTheme.U32(AsuTheme.Muted), o.Label);
    }

    // Which seat a player without a job icon is: as the lesson maps it, else as the author wrote it.
    internal static string SeatLabel(ToolboxObject o, IReadOnlyDictionary<string, string>? roleMap)
        => roleMap?.FirstOrDefault(kv => kv.Value == o.Key).Key is { } seat && Enum.TryParse<PartyRole>(seat, out var mapped)
            ? Scenarios.SettingsGrid.RoleLabel(mapped)
            : o.Job is { Length: > 0 } ? o.Job : o.Label;

    private void DrawPlayer(ImDrawListPtr draw, ToolboxObject o, Vector2 at)
    {
        var mine = link != null && link.RoleMap.TryGetValue(role.ToString(), out var slot) && slot == o.Key;
        var alpha = mine ? 1f : OtherRoleAlpha;
        var r = PlayerIconPx * 0.5f * ImGuiHelpers.GlobalScale;
        if (JobIcons.Get(o.Job) is { } icon)
            draw.AddImage(icon.Handle, at - new Vector2(r), at + new Vector2(r), Vector2.Zero, Vector2.One, AsuTheme.U32(Vector4.One with { W = alpha }));
        else
        {
            draw.AddCircleFilled(at, r, AsuTheme.U32((mine ? AsuTheme.Accent : AsuTheme.Text) with { W = alpha }));
            var label = SeatLabel(o, link?.RoleMap);
            draw.AddText(at - ImGui.CalcTextSize(label) * 0.5f, AsuTheme.U32(AsuTheme.Element), label);
        }
        if (mine) draw.AddCircle(at, r + 2f, AsuTheme.U32(AsuTheme.Accent), 24, 2f);
        if (o.Buffs is { Count: > 0 })
            draw.AddCircle(at, r + 5f, AsuTheme.U32(AsuTheme.WaymarkYellow with { W = alpha }), 24, 1.5f);
    }

    private static void DrawZone(ImDrawListPtr draw, ToolboxObject o, Vector2 at, float px)
    {
        var fill = AsuTheme.U32(ParseColor(o.Color, AsuTheme.Bad) with { W = 0.22f });
        var edge = AsuTheme.U32(ParseColor(o.Color, AsuTheme.Bad) with { W = 0.7f });
        if (o.Shape == "circle")
        {
            var r = o.Width * 0.5f * px;
            if (o.NoFill != true) draw.AddCircleFilled(at, r, fill, 48);
            draw.AddCircle(at, r, edge, 48, 1.5f);
            return;
        }
        var half = new Vector2(o.Width, o.Height) * 0.5f * px;
        var rot = o.Rotation * MathF.PI / 180f;
        if (o.Shape == "donut")
        {
            // Both sites' donut: the inner radius is half the outer. A stroke is centred on its radius.
            draw.AddCircle(at, half.X * 0.75f, fill, 48, half.X * 0.5f);
            draw.AddCircle(at, half.X, edge, 48, 1.5f);
            draw.AddCircle(at, half.X * 0.5f, edge, 48, 1.5f);
            return;
        }
        if (o.Shape == "cone")
        {
            // A wedge whose apex sits at the top of its unrotated box and whose base is the bottom edge.
            Vector2 P(float sx, float sy)
            {
                var p = new Vector2(half.X * sx, half.Y * sy);
                return at + new Vector2(p.X * MathF.Cos(rot) - p.Y * MathF.Sin(rot), p.X * MathF.Sin(rot) + p.Y * MathF.Cos(rot));
            }
            draw.AddTriangleFilled(P(0, -1), P(1, 1), P(-1, 1), fill);
            draw.AddTriangle(P(0, -1), P(1, 1), P(-1, 1), edge, 1.5f);
            return;
        }
        Vector2 Corner(float sx, float sy)
        {
            var p = new Vector2(half.X * sx, half.Y * sy);
            return at + new Vector2(p.X * MathF.Cos(rot) - p.Y * MathF.Sin(rot), p.X * MathF.Sin(rot) + p.Y * MathF.Cos(rot));
        }
        if (o.NoFill != true) draw.AddQuadFilled(Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1), fill);
        draw.AddQuad(Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1), edge, 1.5f);
    }

    // A toolbox tether is a thin rotated rectangle; its long axis is the line.
    private static void DrawTether(ImDrawListPtr draw, ToolboxObject o, Vector2 at, float px)
    {
        var rot = o.Rotation * MathF.PI / 180f;
        var axis = new Vector2(-MathF.Sin(rot), MathF.Cos(rot)) * o.Height * 0.5f * px;
        draw.AddLine(at - axis, at + axis, AsuTheme.U32(ParseColor(o.Color, AsuTheme.Bad)), 2f);
    }

    // Rotation is clockwise from north, the way the board turned the icon.
    private static void DrawArrow(ImDrawListPtr draw, ToolboxObject o, Vector2 at, float px)
    {
        var rot = o.Rotation * MathF.PI / 180f;
        var dir = new Vector2(MathF.Sin(rot), -MathF.Cos(rot));
        var half = dir * o.Height * 0.5f * px;
        var tip = at + half;
        var head = Math.Max(4f, o.Height * 0.3f * px);
        var side = new Vector2(-dir.Y, dir.X) * head * 0.6f;
        var color = AsuTheme.U32(ParseColor(o.Color, AsuTheme.Text));
        draw.AddLine(at - half, tip - dir * head * 0.5f, color, 2f);
        draw.AddTriangleFilled(tip, tip - dir * head + side, tip - dir * head - side, color);
    }

    private static void DrawWaymark(ImDrawListPtr draw, ToolboxObject o, Vector2 at, float opacity)
    {
        var label = o.Label.Replace("Waymark ", "");
        var color = AsuTheme.U32((label switch
        {
            "A" or "1" => AsuTheme.WaymarkRed, "B" or "2" => AsuTheme.WaymarkYellow,
            "C" or "3" => AsuTheme.WaymarkBlue, _ => AsuTheme.WaymarkPurple,
        }) with { W = opacity });
        if (o.Shape == "circle") draw.AddCircle(at, 5f, color, 16, 1.5f);
        else draw.AddRect(at - new Vector2(5f), at + new Vector2(5f), color, 0f, ImDrawFlags.None, 1.5f);
        draw.AddText(at + new Vector2(6f, -7f), color, label);
    }

    // Plans write colours the way a page does: "#cc0000", "rgb(212, 107, 0)" or by name.
    internal static Vector4 ParseColor(string? css, Vector4 fallback)
    {
        var text = css?.Trim() ?? "";
        if (text.StartsWith("rgb", StringComparison.OrdinalIgnoreCase))
        {
            var parts = text[(text.IndexOf('(') + 1)..].TrimEnd(')').Split(',');
            return parts.Length >= 3 && byte.TryParse(parts[0], out var r) && byte.TryParse(parts[1], out var g) && byte.TryParse(parts[2], out var b)
                ? new Vector4(r / 255f, g / 255f, b / 255f, 1f) : fallback;
        }
        if (text.Length == 7 && text[0] == '#')
            return uint.TryParse(text[1..], System.Globalization.NumberStyles.HexNumber, null, out var hex)
                ? new Vector4((hex >> 16 & 0xFF) / 255f, (hex >> 8 & 0xFF) / 255f, (hex & 0xFF) / 255f, 1f) : fallback;
        var named = System.Drawing.Color.FromName(text);
        return named.IsKnownColor && named.A > 0 ? new Vector4(named.R / 255f, named.G / 255f, named.B / 255f, 1f) : fallback;
    }
}
