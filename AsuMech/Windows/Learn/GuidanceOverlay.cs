using System;
using System.Numerics;
using AsuMech.Learn;
using AsuMech.Windows.Asu;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace AsuMech.Windows.Learn;

// Draws the lesson over the game: the target ring and the arrow to it in world space, the step's
// text (top centre unless the player dragged it), and the result of the last step. Its own look, so nothing here
// reads as a telegraph.
internal sealed class GuidanceOverlay : Window
{
    private const float RingRadiusPx = 14f;
    private const float RingThicknessPx = 3f;
    private const float ArrowThicknessPx = 3f;
    private const float ArrowHeadPx = 10f;
    private const float PanelWidthPx = 440f;
    private const float PanelTopPx = 90f;
    private const float PanelMaxWidthFraction = 0.6f;
    private static readonly TimeSpan ResultDuration = TimeSpan.FromSeconds(2.5);

    private (string Text, Vector4 Color, DateTime Until)? result;
    private LessonDirector? subscribed;

    public GuidanceOverlay() : base("##AsuMechGuidance")
    {
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar
                | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoSavedSettings
                | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNavFocus;
        RespectCloseHotkey = false;
        ShowCloseButton = false;
        DisableWindowSounds = true;
        IsOpen = true;
    }

    public override void PreOpenCheck()
    {
        var session = LearnSession.Current;
        session?.Tick(ImGui.GetIO().DeltaTime);
        StepDrillRunner.Instance?.Tick(ImGui.GetIO().DeltaTime);
        if (session is { Ended: false } && session.Level != LearnLevel.Exam)
        {
            Subscribe(session.Director);
            IsOpen = true;
        }
        else
        {
            Subscribe(null);
            IsOpen = false;
        }
    }

    private void Subscribe(LessonDirector? director)
    {
        if (ReferenceEquals(subscribed, director)) return;
        if (subscribed != null) subscribed.StepResolved -= OnResolved;
        subscribed = director;
        if (director != null) director.StepResolved += OnResolved;
    }

    private void OnResolved(ActiveStep step, StepResult r)
    {
        var (text, color) = r switch
        {
            StepResult.OnTime => ("In place", AsuTheme.Ok),
            StepResult.Late => ("Late", AsuTheme.Accent),
            StepResult.WrongPlace => ("Wrong place", AsuTheme.Bad),
            _ => ("Mechanic failed", AsuTheme.Bad),
        };
        result = ($"{step.Title}: {text}", color, DateTime.UtcNow + ResultDuration);
    }

    public override void PreDraw()
    {
        Position = Vector2.Zero;
        Size = ImGui.GetIO().DisplaySize;
        PositionCondition = SizeCondition = ImGuiCond.Always;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
    }

    public override void PostDraw() => ImGui.PopStyleVar();

    public override void Draw()
    {
        if (LearnSession.Current is not { Ended: false } session) return;
        var draw = ImGui.GetWindowDrawList();
        if (session.Director.Current is { } step && step.HintVisible(session.World.Events.Elapsed)) DrawStep(draw, session, step);
        DrawPanel(draw, session);
    }

    private static void DrawStep(ImDrawListPtr draw, LearnSession session, ActiveStep step)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var eval = step.Evaluation;
        var color = eval.Result switch
        {
            StepResult.OnTime => AsuTheme.Ok,
            StepResult.Late => AsuTheme.Accent,
            StepResult.WrongPlace or StepResult.MechanicFailed => AsuTheme.Bad,
            _ => eval.Within ? AsuTheme.Ok : AsuTheme.Accent,
        };
        var u32 = AsuTheme.U32(color);
        var targetWorld = session.World.Coordinates.ToGlobal(eval.Target);
        if (!Plugin.GameGui.WorldToScreen(targetWorld, out var target)) return;

        // The tolerance ring, in world units projected along X so it sits on the ground.
        var edgeWorld = targetWorld + new Vector3(eval.Tolerance, 0f, 0f);
        var ringPx = Plugin.GameGui.WorldToScreen(edgeWorld, out var edge) ? Math.Max(RingRadiusPx * scale, Vector2.Distance(target, edge)) : RingRadiusPx * scale;
        draw.AddCircle(target, ringPx, u32, 48, RingThicknessPx * scale);
        draw.AddCircleFilled(target, RingThicknessPx * scale, u32);

        if (eval.Result == null && eval.Deadline > 0f)
        {
            var now = session.World.Events.Elapsed;
            var span = eval.Deadline - step.Order.IssuedAt;
            var left = span > 0f ? Math.Clamp((eval.Deadline - now) / span, 0f, 1f) : 0f;
            draw.PathArcTo(target, ringPx + RingThicknessPx * 1.5f * scale, -MathF.PI / 2f, -MathF.PI / 2f + MathF.Tau * left, 48);
            draw.PathStroke(AsuTheme.U32(AsuTheme.Text), ImDrawFlags.None, RingThicknessPx * 0.6f * scale);
        }

        if (eval.Within || session.World.Party.Player is not { } player) return;
        var playerWorld = session.World.Coordinates.ToGlobal(player.Position);
        if (!Plugin.GameGui.WorldToScreen(playerWorld, out var feet)) return;
        var dir = target - feet;
        var len = dir.Length();
        if (len < ringPx * 2f) return;
        dir /= len;
        var end = target - dir * (ringPx + ArrowHeadPx * scale);
        draw.AddLine(feet, end, u32, ArrowThicknessPx * scale);
        var normal = new Vector2(-dir.Y, dir.X);
        var tip = target - dir * ringPx;
        draw.AddTriangleFilled(tip, end + normal * ArrowHeadPx * 0.6f * scale, end - normal * ArrowHeadPx * 0.6f * scale, u32);
    }

    private void DrawPanel(ImDrawListPtr draw, LearnSession session)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var width = PanelWidthPx * scale;
        var padding = new Vector2(14f, 10f) * scale;
        var offset = new Vector2(Plugin.Config.GuidancePanelOffsetX, Plugin.Config.GuidancePanelOffsetY);
        var y = PanelTopPx * scale + offset.Y;
        var step = session.Director.Current;
        var collapsed = Plugin.Config.GuidanceTextCollapsed;
        var lines = new System.Collections.Generic.List<(string Text, Vector4 Color)>();
        if (step != null)
        {
            lines.Add((step.Title, AsuTheme.Text));
            if (!collapsed)
            {
                if (step.Cue is { } cue) lines.Add(($"Watch for: {cue}", AsuTheme.Muted));
                if (step.HintVisible(session.World.Events.Elapsed)) { if (step.Rule is { } rule) lines.Add((rule, AsuTheme.Text)); }
                else lines.Add((step.ShowAt == float.MaxValue ? "Mastered: no hint." : "Hint coming…", AsuTheme.Muted));
            }
        }
        else
            lines.Add((session.Lesson is null ? "No lesson for this strat: watching the strat play." : "Waiting for the next step…", AsuTheme.Muted));
        if (result is { } r && DateTime.UtcNow < r.Until) lines.Add((r.Text, r.Color));

        // Grows to the longest line up to the width cap, then wraps; the right padding leaves room for the move and fold buttons.
        var button = ImGui.GetFrameHeight();
        var gap = 4f * scale;
        var right = padding.X + button * 2f + gap * 2f;
        var maxWidth = ImGui.GetIO().DisplaySize.X * PanelMaxWidthFraction;
        foreach (var (text, _) in lines)
            width = Math.Min(maxWidth, Math.Max(width, ImGui.CalcTextSize(text).X + padding.X + right));
        var x = (ImGui.GetIO().DisplaySize.X - width) * 0.5f + offset.X;
        var wrap = width - padding.X - right;
        var spacing = ImGui.GetTextLineHeightWithSpacing() - ImGui.GetTextLineHeight();
        var height = padding.Y * 2 - spacing;
        foreach (var (text, _) in lines) height += ImGui.CalcTextSize(text, false, wrap).Y + spacing;
        // Kept on screen whatever the saved offset, so a smaller resolution can't lose the panel.
        var display = ImGui.GetIO().DisplaySize;
        var clampedX = Math.Clamp(x, 0f, Math.Max(0f, display.X - width));
        var clampedY = Math.Clamp(y, 0f, Math.Max(0f, display.Y - height));
        offset += new Vector2(clampedX - x, clampedY - y);
        (x, y) = (clampedX, clampedY);
        draw.AddRectFilled(new Vector2(x, y), new Vector2(x + width, y + height), AsuTheme.U32(AsuTheme.Window with { W = 0.92f }), 8f * scale);
        draw.AddRect(new Vector2(x, y), new Vector2(x + width, y + height), AsuTheme.U32(AsuTheme.Line), 8f * scale);
        var cursor = new Vector2(x, y) + padding;
        var font = ImGui.GetFont();
        foreach (var (text, color) in lines)
        {
            draw.AddText(font, ImGui.GetFontSize(), cursor, AsuTheme.U32(color), text, wrap);
            cursor.Y += ImGui.CalcTextSize(text, false, wrap).Y + spacing;
        }
        DrawPanelButtons(new Vector2(x + width - padding.X * 0.5f - button * 2f - gap, y + (padding.Y - gap)), gap, collapsed, offset);
    }

    // Their own small window: the overlay takes no input, so clicks reach the game everywhere else.
    private static void DrawPanelButtons(Vector2 at, float gap, bool collapsed, Vector2 offset)
    {
        ImGui.SetNextWindowPos(at, ImGuiCond.Always);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.AlwaysAutoResize
            | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (ImGui.Begin("##AsuMechGuidanceFold", flags))
        {
            ImGuiComponents.IconButton("move", FontAwesomeIcon.ArrowsAlt);
            if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left, 0f))
            {
                offset += ImGui.GetIO().MouseDelta;
                Plugin.Config.GuidancePanelOffsetX = offset.X;
                Plugin.Config.GuidancePanelOffsetY = offset.Y;
            }
            if (ImGui.IsItemDeactivated()) Plugin.Config.Save();
            if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            {
                Plugin.Config.GuidancePanelOffsetX = Plugin.Config.GuidancePanelOffsetY = 0f;
                Plugin.Config.Save();
            }
            if (ImGui.IsItemHovered() && !ImGui.IsItemActive()) ImGui.SetTooltip("Drag to move the panel · right-click to put it back");
            ImGui.SameLine(0f, gap);
            if (ImGuiComponents.IconButton("fold", collapsed ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronUp))
            {
                Plugin.Config.GuidanceTextCollapsed = !collapsed;
                Plugin.Config.Save();
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(collapsed ? "Show the step's text" : "Show only the step's title");
        }
        ImGui.End();
        ImGui.PopStyleVar();
    }
}
