using System;
using System.Numerics;
using AsuMech.Windows.Asu;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AsuMech.Windows;

// One setting per row: its name and what it does on the left, its control flush right.
internal static class SettingsRows
{
    private const float RowPaddingPx = 7f;
    private const float NoteGapPx = 2f;
    private const float ColumnGapPx = 16f;
    private const float NestedIndentPx = 20f;
    private const float NarrowestTextPx = 150f;

    public static float Scale => Plugin.Config.UseNewLayout ? AsuTheme.Scale : ImGuiHelpers.GlobalScale;

    public static void Section(string title)
    {
        ImGui.Dummy(new Vector2(0f, RowPaddingPx * Scale));
        ImGui.TextDisabled(title);
    }

    public static IDisposable Nested()
    {
        var indent = NestedIndentPx * Scale;
        ImGui.Indent(indent);
        return new Unindent(indent);
    }

    // Clicking the name flips it too, as on a checkbox. True when it changed.
    public static bool Switch(string label, ref bool value, string? note = null, string? tag = null, string? tooltip = null)
    {
        var on = value;
        var id = $"##{label}";
        var changed = false;
        var width = Plugin.Config.UseNewLayout ? Pills.Width(id) : ImGui.GetFrameHeight();
        var textClicked = Row(label, width, () => changed = Pills.Checkbox(id, ref on), note, tag, tooltip);
        if (textClicked && !changed)
        {
            on = !on;
            changed = true;
        }
        value = on;
        return changed;
    }

    public static bool Radio(string label, bool picked, string? note = null, string? tag = null)
    {
        var clicked = false;
        var textClicked = Row(label, ImGui.GetFrameHeight(), () =>
        {
            // An unpicked one is the window's own shade without an outline.
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
            ImGui.PushStyleColor(ImGuiCol.Border, ImGui.GetColorU32(ImGuiCol.TextDisabled));
            clicked = ImGui.RadioButton($"##{label}", picked);
            ImGui.PopStyleColor();
            ImGui.PopStyleVar();
        }, note, tag);
        return clicked || textClicked;
    }

    public static bool Button(string label, string button, string? note = null, string? tooltip = null)
    {
        var clicked = false;
        Row(label, Flow.ButtonWidth(button), () => clicked = ImGui.Button(button), note, tooltip: tooltip);
        return clicked;
    }

    public static bool Text(string label, string hint, ref string value, int maxLength, string? note = null, string? tooltip = null, bool password = false)
    {
        const float widthPx = 250f;
        var text = value;
        var changed = false;
        var flags = password ? ImGuiInputTextFlags.Password : ImGuiInputTextFlags.None;
        Row(label, widthPx * Scale, () => changed = ImGui.InputTextWithHint($"##{label}", hint, ref text, maxLength, flags), note, tooltip: tooltip);
        value = text;
        return changed;
    }

    // `control` draws at the width given. True when the text itself was clicked.
    public static bool Row(string label, float controlWidth, Action control, string? note = null, string? tag = null, string? tooltip = null)
    {
        var padding = RowPaddingPx * Scale;
        var origin = ImGui.GetCursorScreenPos();
        var available = ImGui.GetContentRegionAvail().X;
        var frame = ImGui.GetFrameHeight();
        var beside = available - controlWidth - ColumnGapPx * Scale >= NarrowestTextPx * Scale;
        var textWidth = beside ? available - controlWidth - ColumnGapPx * Scale : available;

        var labelHeight = ImGui.CalcTextSize(label, false, textWidth).Y;
        var noteTop = labelHeight + NoteGapPx * Scale;
        var textHeight = note == null ? labelHeight : noteTop + ImGui.CalcTextSize(note, false, textWidth).Y;
        var height = beside ? MathF.Max(textHeight, frame) : textHeight;
        var top = origin.Y + padding + (height - textHeight) * 0.5f;

        ImGui.GetWindowDrawList().AddLine(origin, origin with { X = origin.X + available }, ImGui.GetColorU32(ImGuiCol.Separator));

        ImGui.SetCursorScreenPos(new Vector2(origin.X, top));
        ImGui.BeginGroup();
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + textWidth);
        ImGui.TextUnformatted(label);
        if (tag != null)
        {
            ImGui.SameLine();
            ImGui.TextDisabled(tag);
        }
        if (note != null)
        {
            ImGui.SetCursorScreenPos(new Vector2(origin.X, top + noteTop));
            ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled));
            ImGui.TextUnformatted(note);
            ImGui.PopStyleColor();
        }
        ImGui.PopTextWrapPos();
        ImGui.EndGroup();
        var clicked = ImGui.IsItemClicked();
        if (tooltip != null && ImGui.IsItemHovered()) ShowTooltip(tooltip);

        ImGui.SetCursorScreenPos(beside
            ? new Vector2(origin.X + available - controlWidth, origin.Y + padding + (height - frame) * 0.5f)
            : new Vector2(origin.X, origin.Y + padding + textHeight + NoteGapPx * Scale));
        ImGui.SetNextItemWidth(controlWidth);
        ImGui.BeginGroup();
        control();
        ImGui.EndGroup();
        if (tooltip != null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ShowTooltip(tooltip);

        var bottom = origin.Y + padding * 2f + height + (beside ? 0f : NoteGapPx * Scale + frame);
        ImGui.SetCursorScreenPos(new Vector2(origin.X, bottom - ImGui.GetStyle().ItemSpacing.Y));
        ImGui.Dummy(Vector2.Zero);
        return clicked;
    }

    private static void ShowTooltip(string text)
    {
        const float widthPx = 380f;
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(widthPx * Scale);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    private sealed class Unindent(float width) : IDisposable
    {
        public void Dispose() => ImGui.Unindent(width);
    }
}
