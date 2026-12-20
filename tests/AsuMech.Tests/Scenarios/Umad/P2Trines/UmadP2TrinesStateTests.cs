using System.Numerics;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Umad.P2Trines;

namespace AsuMech.Tests;

public class UmadP2TrinesStateTests
{
    [Test]
    public void ThreeThenOneThenTheMiddleWithTheLastTwo()
    {
        for (var seed = 0; seed < 300; seed++)
        {
            var state = new UmadP2TrinesState(new Rng(seed));
            Assert.That(state.FirstSet, Has.Count.EqualTo(3));
            Assert.That(state.ThirdSet, Has.Count.EqualTo(3));
            Assert.That(state.ThirdSet, Does.Contain(UmadP2TrinesState.Middle));
            var all = state.FirstSet.Append(state.SecondSet).Concat(state.ThirdSet).ToList();
            Assert.That(all.OrderBy(t => t), Is.EqualTo(Enumerable.Range(0, 7)));
        }
    }

    [Test]
    public void PinnedCleaveAndFirstSetHold()
    {
        foreach (var west in new[] { true, false })
            for (var seed = 0; seed < 50; seed++)
            {
                var state = new UmadP2TrinesState(new Rng(seed), new UmadP2TrinesStateOverrides { CleaveWest = west, FirstSet = [2, 4, 6] });
                Assert.That(state.CleaveWest, Is.EqualTo(west));
                Assert.That(state.FirstSet, Is.EquivalentTo(new[] { 2, 4, 6 }));
            }
    }

    [Test]
    public void TheMiddleTrineComesBothWaysRoundAndTheOthersNever()
    {
        var states = Enumerable.Range(0, 200).Select(seed => new UmadP2TrinesState(new Rng(seed))).ToList();
        Assert.That(states.Select(s => s.MiddleLoneEast).Distinct().Count(), Is.EqualTo(2));
        foreach (var state in states)
            for (var trine = 1; trine < 7; trine++)
                Assert.That(state.LoneEast(trine), Is.EqualTo(UmadP2TrinesScenario.Trines[trine].LoneEast));
    }

    [Test]
    public void TheMiddleTrinesCirclesMirrorAcrossItsAxis()
    {
        var east = new UmadP2TrinesState(new Rng(0), new UmadP2TrinesStateOverrides { MiddleLoneEast = true }).Circles(UmadP2TrinesState.Middle).ToList();
        var west = new UmadP2TrinesState(new Rng(0), new UmadP2TrinesStateOverrides { MiddleLoneEast = false }).Circles(UmadP2TrinesState.Middle).ToList();
        Assert.That(east[0], Is.EqualTo(new Vector2(5.774f, 0f)));
        Assert.That(west[0], Is.EqualTo(new Vector2(-5.774f, 0f)));
        Assert.That(west, Is.EquivalentTo(east.Select(c => new Vector2(-c.X, c.Y))));
    }
}
