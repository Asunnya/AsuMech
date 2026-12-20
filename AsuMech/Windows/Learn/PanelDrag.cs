using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;

namespace AsuMech.Windows.Learn;

// A panel's saved offset from its default spot ("home"), dragged by a handle and reset by right-clicking it.
internal sealed class PanelDrag(string id, Func<Vector2> load, Action<Vector2> store)
{
    public Vector2 Offset => load();

    // Kept fully on screen, so a smaller resolution can't lose the panel.
    public static Vector2 Place(Vector2 home, Vector2 offset, Vector2 size, Vector2 display)
        => new(Math.Clamp(home.X + offset.X, 0f, Math.Max(0f, display.X - size.X)),
               Math.Clamp(home.Y + offset.Y, 0f, Math.Max(0f, display.Y - size.Y)));

    // From where the panel is drawn, not the raw offset, so a drag out of a clamped spot moves at once.
    public static Vector2 Dragged(Vector2 placed, Vector2 home, Vector2 delta) => placed - home + delta;

    // Top right, inside the padding; the header row is cut short of it.
    public static Vector2 HandleAt(Vector2 panel, float width, Vector2 padding, float button, float gap)
        => new(panel.X + width - padding.X * 0.5f - button, panel.Y + padding.Y - gap);

    // The header row grows to fit the handle, so the rows under it never sit beneath the button.
    public static float HeaderHeight(float lineHeight, float button) => Math.Max(lineHeight, button);

    public Vector2 Place(Vector2 home, Vector2 size) => Place(home, Offset, size, ImGui.GetIO().DisplaySize);

    // A panel the player moved by its own title bar: keep where it ended up.
    public void MovedTo(Vector2 placed, Vector2 home)
    {
        store(placed - home);
        Plugin.Config.Save();
    }

    public void Reset()
    {
        store(Vector2.Zero);
        Plugin.Config.Save();
    }

    // The handle button, in the caller's window.
    public void DrawHandleButton(Vector2 placed, Vector2 home)
    {
        ImGuiComponents.IconButton($"move##{id}", FontAwesomeIcon.ArrowsAlt);
        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left, 0f))
            store(Dragged(placed, home, ImGui.GetIO().MouseDelta));
        if (ImGui.IsItemDeactivated()) Plugin.Config.Save();
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) Reset();
        if (ImGui.IsItemHovered() && !ImGui.IsItemActive()) ImGui.SetTooltip("Drag to move the panel · right-click to put it back");
    }

    // The handle alone in its own small window: the panel takes no input, so clicks reach the game everywhere else.
    public void DrawHandle(Vector2 at, Vector2 placed, Vector2 home)
    {
        ImGui.SetNextWindowPos(at, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (ImGui.Begin($"##{id}Handle", HandleWindowFlags)) DrawHandleButton(placed, home);
        ImGui.End();
        ImGui.PopStyleVar();
    }

    public const ImGuiWindowFlags HandleWindowFlags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.AlwaysAutoResize
        | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove;
}
