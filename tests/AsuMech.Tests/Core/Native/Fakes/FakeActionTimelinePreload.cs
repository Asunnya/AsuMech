using AsuMech.Core.Native.Interfaces;

namespace AsuMech.Tests;

internal sealed class FakeActionTimelinePreload(SimTimeline timeline) : IActionTimelinePreload
{
    public void Preload(IEnumerable<(ushort Id, string Key)> rows, string tag)
    {
        foreach (var (id, key) in rows) timeline.Add("preload", id: id.ToString(), name: tag, detail: key);
    }
}
