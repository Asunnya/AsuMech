using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios.M12s;
using AsuMech.Scenarios.M12s.Replication2;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.M12s.M12sConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class M12sWaymarksTests
{
    private const string BananaPreset = """
        {"Name":"Banana","MapID":1075,"A":{"X":100.0,"Y":0.0,"Z":90.0,"ID":0,"Active":true},"B":{"X":110.0,"Y":0.0,"Z":100.0,"ID":1,"Active":true},"C":{"X":100.0,"Y":0.0,"Z":110.0,"ID":2,"Active":true},"D":{"X":90.0,"Y":0.0,"Z":100.0,"ID":3,"Active":true},"One":{"X":106.17,"Y":0.0,"Z":93.83,"ID":5,"Active":true},"Two":{"X":106.17,"Y":0.0,"Z":106.17,"ID":6,"Active":true},"Three":{"X":93.83,"Y":0.0,"Z":106.17,"ID":7,"Active":true},"Four":{"X":93.83,"Y":0.0,"Z":93.83,"ID":4,"Active":true}}
        """;

    private static Vector2 Marker(WaymarkSlot slot)
    {
        var at = BananaWaymarks.Single(w => w.Slot == slot).Offset;
        return new Vector2(at.X, at.Z);
    }

    [Test]
    public void TheBananaPresetIsTheGuidesOwn()
    {
        var imported = WaymarkPresetImport.Parse(BananaPreset, M12sZone.Instance.Origin, out var error)!;
        Assert.That(error, Is.Empty);
        var builtIn = M12sZone.Instance.WaymarkPresets.Single(w => w.Name == "Banana").Markers;
        Assert.That(builtIn.Select(m => m.Slot), Is.EquivalentTo(imported.Markers.Select(m => m.Slot)));
        foreach (var mark in imported.Markers)
            Assert.That(Vector3.Distance(builtIn.Single(m => m.Slot == mark.Slot).Offset, mark.Offset), Is.LessThan(1e-3f), mark.Slot.ToString());
    }

    [Test]
    public void BananaCodexLandsTheBossOnD()
        => Assert.That(Vector2.Distance(M12sReplication2BananaCodexAi.BossLandsOnD, Marker(WaymarkSlot.D)), Is.LessThan(0.01f));

    // The light party stack sits inside Four, nearer the middle than the marker itself.
    [Test]
    public void BananaCodexStacksBetweenFourAndTheMiddle()
    {
        var stack = M12sReplication2BananaCodexAi.StackBetweenFourAndTheBossNorth;
        var four = Marker(WaymarkSlot.Four);
        Assert.That(stack.Length(), Is.LessThan(four.Length()));
        Assert.That(Vector2.Dot(Vector2.Normalize(stack), Vector2.Normalize(four)), Is.GreaterThan(0.95f));
    }

    [TestCase(0)]
    [TestCase(1)]
    public void Replication2PlacesTheSelectedStratsMarkers(int strat)
        => Negative<M12sReplication2Scenario>(MainTank, strat)
            .At(1f, _ =>
            {
                var expected = strat == 1 ? BananaWaymarks : DnP2Waymarks;
                var placed = ((FakeWaymarks)Natives.Waymarks).Placed;
                Assert.That(placed, Has.Count.EqualTo(expected.Count));
                foreach (var mark in expected)
                {
                    var at = placed.Single(p => p.Slot == mark.Slot).Position - M12sZone.Instance.Origin;
                    Assert.That(Vector3.Distance(at, mark.Offset), Is.LessThan(0.01f), mark.Slot.ToString());
                }
            })
            .ShouldKillNoOneElse();
}
