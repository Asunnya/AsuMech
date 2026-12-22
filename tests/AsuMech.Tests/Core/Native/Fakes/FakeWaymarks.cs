using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Native.Interfaces;

namespace AsuMech.Tests;

internal sealed class FakeWaymarks : IWaymarks
{
    public IReadOnlyList<(WaymarkSlot Slot, Vector3 Position)> Placed { get; private set; } = [];

    public bool Place(IReadOnlyList<(WaymarkSlot Slot, Vector3 Position)> markers)
    {
        Placed = markers;
        return true;
    }

    public void ClearAll() => Placed = [];
}
