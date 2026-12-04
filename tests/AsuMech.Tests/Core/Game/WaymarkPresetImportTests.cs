using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top;

namespace AsuMech.Tests;

public class WaymarkPresetImportTests
{
    private const string Omega = """
        {"Name":"Omega","MapID":908,"A":{"X":100.0,"Y":0.0,"Z":87.0,"ID":0,"Active":true},"B":
        {"X":113.0,"Y":0.0,"Z":100.0,"ID":1,"Active":true},"C":
        {"X":100.0,"Y":0.0,"Z":113.0,"ID":2,"Active":true},"D":
        {"X":87.0,"Y":0.0,"Z":100.0,"ID":3,"Active":true},"One":
        {"X":109.199,"Y":0.0,"Z":90.8,"ID":4,"Active":true},"Two":
        {"X":109.199,"Y":0.0,"Z":109.199,"ID":5,"Active":true},"Three":
        {"X":90.8,"Y":0.0,"Z":109.199,"ID":6,"Active":true},"Four":
        {"X":90.8,"Y":0.0,"Z":90.8,"ID":7,"Active":true}}
        """;

    private static readonly Vector3 Centre = new(100, 0, 100);

    [Test]
    public void APastedPresetBecomesOffsetsFromTheArenaCentre()
    {
        var layout = WaymarkPresetImport.Parse(Omega, Centre, out var error);
        Assert.That(error, Is.Empty);
        Assert.That(layout!.Name, Is.EqualTo("Omega"));
        Assert.That(layout.Markers, Has.Count.EqualTo(8));
        Assert.That(layout.Markers[0], Is.EqualTo(new Waymark(WaymarkSlot.A, new Vector3(0, 0, -13))));
        Assert.That(layout.Markers[7].Slot, Is.EqualTo(WaymarkSlot.Four));
        Assert.That(layout.Markers[7].Offset.X, Is.EqualTo(-9.2f).Within(1e-3f));
    }

    [Test]
    public void ThePastedOmegaPresetIsTopsDefault()
    {
        var pasted = WaymarkPresetImport.Parse(Omega, TopZone.Instance.Origin, out _)!;
        var builtIn = TopZone.Instance.WaymarkPresets[0];
        Assert.That(builtIn.Name, Is.EqualTo("Omega"));
        for (var i = 0; i < 8; i++)
        {
            Assert.That(builtIn.Markers[i].Slot, Is.EqualTo(pasted.Markers[i].Slot));
            Assert.That(Vector3.Distance(builtIn.Markers[i].Offset, pasted.Markers[i].Offset), Is.LessThan(1e-3f));
        }
    }

    [Test]
    public void AnInactiveSlotIsLeftOff()
    {
        var layout = WaymarkPresetImport.Parse(Omega.Replace("\"ID\":7,\"Active\":true", "\"ID\":7,\"Active\":false"), Centre, out _);
        Assert.That(layout!.Markers.Select(m => m.Slot), Does.Not.Contain(WaymarkSlot.Four));
    }

    [TestCase("hello")]
    [TestCase("{}")]
    [TestCase("[1,2]")]
    public void SomethingElseIsRefused(string text)
    {
        Assert.That(WaymarkPresetImport.Parse(text, Centre, out var error), Is.Null);
        Assert.That(error, Is.Not.Empty);
    }

    [Test]
    public void AnotherArenasPresetIsRefused()
    {
        Assert.That(WaymarkPresetImport.Parse(Omega, new Vector3(0, 0, 0), out var error), Is.Null);
        Assert.That(error, Does.Contain("another arena"));
    }

    [Test]
    public void ImportedPresetsFollowTheZonesOwn()
    {
        var before = ZoneWaymarks.Imported;
        try
        {
            ZoneWaymarks.Imported = zone => [WaymarkPresetImport.Parse(Omega, zone.Origin, out _)!];
            var all = ZoneWaymarks.For(TopZone.Instance);
            Assert.That(all, Has.Count.EqualTo(TopZone.Instance.WaymarkPresets.Count + 1));
            Assert.That(ZoneWaymarks.IsImported(TopZone.Instance, all.Count - 1), Is.True);
            Assert.That(ZoneWaymarks.IsImported(TopZone.Instance, 0), Is.False);
        }
        finally { ZoneWaymarks.Imported = before; }
    }
}
