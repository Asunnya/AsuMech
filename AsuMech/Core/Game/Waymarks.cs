using System;
using System.Collections.Generic;
using System.Numerics;

namespace AsuMech.Core.Game;

public enum WaymarkSlot : int
{
    A = 0, B = 1, C = 2, D = 3,
    One = 4, Two = 5, Three = 6, Four = 7,
}

public sealed record Waymark(WaymarkSlot Slot, Vector3 Offset);

// A named waymark layout, selectable in the main window's "Waymarks:" dropdown.
// Markers are scenario-local offsets, same frame as Waymark.Offset.
public sealed record WaymarkLayout(string Name, IReadOnlyList<Waymark> Markers);

public static class WaymarkPresets
{
    // Ring of A,1,B,2,C,3,D,4 spaced 45° apart, A at north going clockwise.
    // Angle convention: offset = (sin(a)*r, 0, cos(a)*r), a=π is north (-Z).
    public static Waymark[] Ring(float radius)
    {
        var slots = new[]
        {
            WaymarkSlot.A, WaymarkSlot.One,
            WaymarkSlot.B, WaymarkSlot.Two,
            WaymarkSlot.C, WaymarkSlot.Three,
            WaymarkSlot.D, WaymarkSlot.Four,
        };
        var ring = new Waymark[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            var angle = MathF.PI - i * (MathF.PI / 4f);
            ring[i] = new Waymark(slots[i], new Vector3(radius * MathF.Sin(angle), 0, radius * MathF.Cos(angle)));
        }
        return ring;
    }
}

// A preset as waymark plugins export it: one object per slot, in world coordinates.
public static class WaymarkPresetImport
{
    // Past this from the arena's centre the preset belongs to another arena.
    private const float MaxReach = 60f;

    public static WaymarkLayout? Parse(string json, Vector3 origin, out string error)
    {
        error = "";
        System.Text.Json.JsonDocument doc;
        try { doc = System.Text.Json.JsonDocument.Parse(json); }
        catch (System.Text.Json.JsonException) { error = "The clipboard has no waymark preset."; return null; }
        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != System.Text.Json.JsonValueKind.Object) { error = "The clipboard has no waymark preset."; return null; }
            var markers = new List<Waymark>();
            foreach (var slot in Enum.GetValues<WaymarkSlot>())
            {
                if (!root.TryGetProperty(slot.ToString(), out var mark) || mark.ValueKind != System.Text.Json.JsonValueKind.Object) continue;
                if (mark.TryGetProperty("Active", out var active) && active.ValueKind == System.Text.Json.JsonValueKind.False) continue;
                if (!Number(mark, "X", out var x) || !Number(mark, "Z", out var z)) continue;
                Number(mark, "Y", out var y);
                var offset = new Vector3(x, y, z) - origin;
                if (new Vector2(offset.X, offset.Z).Length() > MaxReach) { error = "That preset is for another arena."; return null; }
                markers.Add(new Waymark(slot, offset));
            }
            if (markers.Count == 0) { error = "The clipboard has no waymark preset."; return null; }
            var name = root.TryGetProperty("Name", out var n) && n.ValueKind == System.Text.Json.JsonValueKind.String && n.GetString() is { Length: > 0 } s ? s : "Imported";
            return new WaymarkLayout(name, markers);
        }
    }

    private static bool Number(System.Text.Json.JsonElement mark, string key, out float value)
    {
        value = 0f;
        if (!mark.TryGetProperty(key, out var v) || v.ValueKind != System.Text.Json.JsonValueKind.Number) return false;
        value = (float)v.GetDouble();
        return true;
    }
}
