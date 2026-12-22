using System.Linq;
using AsuMech.Scenarios.Dsr;
using AsuMech.Scenarios.Dsr.P3Nidhogg;

namespace AsuMech.Tests;

public class DsrWaymarksTests
{
    [Test]
    public void OceStratPutsDownTheOceWallLayout()
    {
        var strats = new DsrP3NidhoggScenario().AiStrats;
        var oce = strats.Select((s, i) => (s, i)).Single(p => p.s.Name.StartsWith("OCE")).i;
        Assert.That(DsrWaymarks.Of(strats, oce), Is.SameAs(DsrWaymarks.Oce));
        Assert.That(DsrWaymarks.Of(strats, 0), Is.SameAs(DsrWaymarks.Naur));
        Assert.That(DsrWaymarks.Of(strats, null), Is.SameAs(DsrWaymarks.Naur));
    }

    [Test]
    public void OceWallWaymarksSitOnTheWall()
    {
        foreach (var mark in DsrConstants.OceWaymarks)
            Assert.That(new System.Numerics.Vector2(mark.Offset.X, mark.Offset.Z).Length(), Is.InRange(19f, 20.5f), mark.Slot.ToString());
    }
}
