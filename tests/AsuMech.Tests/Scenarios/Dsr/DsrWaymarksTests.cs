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

    [Test]
    public void EveryLpduStratPutsDownTheLpduLayouts()
    {
        AsuMech.Scenarios.IScenario[] phases =
        [
            new AsuMech.Scenarios.Dsr.P1Knights.DsrP1KnightsScenario(), new AsuMech.Scenarios.Dsr.P2Thordan.DsrP2ThordanScenario(),
            new DsrP3NidhoggScenario(), new AsuMech.Scenarios.Dsr.P4Eyes.DsrP4EyesScenario(), new AsuMech.Scenarios.Dsr.P5Wrath.DsrP5WrathScenario(),
            new AsuMech.Scenarios.Dsr.P5Death.DsrP5DeathScenario(), new AsuMech.Scenarios.Dsr.P6DoubleDragons.DsrP6DoubleDragonsScenario(),
            new AsuMech.Scenarios.Dsr.P7DragonKing.DsrP7DragonKingScenario(),
        ];
        foreach (var phase in phases)
        {
            var lpdu = phase.AiStrats.Select((s, i) => (s, i)).Where(p => p.s.Name.StartsWith("LPDU")).ToList();
            Assert.That(lpdu, Is.Not.Empty, phase.Name);
            foreach (var (strat, i) in lpdu)
                Assert.That(DsrWaymarks.Of(phase.AiStrats, i), Is.SameAs(DsrWaymarks.Lpdu), $"{phase.Name}, {strat.Name}");
        }
        Assert.That(DsrWaymarks.Lpdu.Knights, Is.EqualTo(DsrConstants.Phase1Waymarks));
    }

    [Test]
    public void TheKrStratIsLastInEveryPhaseAndPutsDownItsOwnMarks()
    {
        AsuMech.Scenarios.IScenario[] phases =
        [
            new AsuMech.Scenarios.Dsr.P1Knights.DsrP1KnightsScenario(), new AsuMech.Scenarios.Dsr.P2Thordan.DsrP2ThordanScenario(),
            new DsrP3NidhoggScenario(), new AsuMech.Scenarios.Dsr.P4Eyes.DsrP4EyesScenario(), new AsuMech.Scenarios.Dsr.P4Rewind.DsrP4RewindScenario(), new AsuMech.Scenarios.Dsr.P5Wrath.DsrP5WrathScenario(),
            new AsuMech.Scenarios.Dsr.P5Death.DsrP5DeathScenario(), new AsuMech.Scenarios.Dsr.P6DoubleDragons.DsrP6DoubleDragonsScenario(),
            new AsuMech.Scenarios.Dsr.P6DoubleDragons.DsrP6CauterizeScenario(), new AsuMech.Scenarios.Dsr.P7DragonKing.DsrP7DragonKingScenario(),
        ];
        foreach (var phase in phases)
        {
            Assert.That(phase.AiStrats[^1].Name, Is.EqualTo("KR · 09STOP"), phase.Name);
            Assert.That(DsrWaymarks.Of(phase.AiStrats, phase.AiStrats.Count - 1), Is.SameAs(DsrWaymarks.Kr), phase.Name);
        }
        Assert.That(DsrWaymarks.Kr.Knights, Is.EqualTo(DsrConstants.KrP1Waymarks));
        Assert.That(DsrWaymarks.Kr.Arena, Is.EqualTo(DsrConstants.KrWaymarks));
    }

    [Test]
    public void LpduWallWaymarksSitOnTheWall()
    {
        foreach (var mark in DsrConstants.LpduWaymarks)
            Assert.That(new System.Numerics.Vector2(mark.Offset.X, mark.Offset.Z).Length(), Is.InRange(18.5f, 20f), mark.Slot.ToString());
    }
}
