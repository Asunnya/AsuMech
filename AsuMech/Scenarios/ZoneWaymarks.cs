using System;
using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game;

namespace AsuMech.Scenarios;

// A zone's own waymark presets, then the ones the player imported for its territory.
public static class ZoneWaymarks
{
    public static Func<IZone, IReadOnlyList<WaymarkLayout>> Imported { get; set; } = _ => [];

    public static IReadOnlyList<WaymarkLayout> For(IZone zone) => [.. zone.WaymarkPresets, .. Imported(zone)];

    public static bool IsImported(IZone zone, int index) => index >= zone.WaymarkPresets.Count && index < For(zone).Count;
}
