using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Native.Interfaces;

namespace AsuMech.Tests;

internal sealed class FakeWaymarks(SimTimeline timeline) : IWaymarks
{
    public IReadOnlyList<(WaymarkSlot Slot, Vector3 Position)> Placed { get; private set; } = [];

    public bool Place(IReadOnlyList<(WaymarkSlot Slot, Vector3 Position)> markers)
    {
        Placed = markers;
        timeline.Add("waymarks", detail: string.Join(" ", markers.Select(m => $"{m.Slot}=({SimTimeline.F(m.Position.X)},{SimTimeline.F(m.Position.Z)})")));
        return true;
    }

    public void ClearAll() => Placed = [];
}
