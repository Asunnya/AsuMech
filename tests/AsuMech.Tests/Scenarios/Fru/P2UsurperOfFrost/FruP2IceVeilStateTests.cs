using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;

namespace AsuMech.Tests;

public class FruP2IceVeilStateTests
{
    [Test]
    public void TheLightsFallOneAtATimeInAnyOrder()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var state = new FruP2UsurperOfFrostState.IceVeilRolls(new Rng(seed));
            var times = Enumerable.Range(0, 4).Select(state.LightFallsAt).ToList();
            Assert.That(times.Distinct().Count(), Is.EqualTo(4));
            Assert.That(times.Max(), Is.EqualTo(FruP2UsurperOfFrostState.IceVeilRolls.LastLightFallsAt));
            Assert.That(times.Min(), Is.GreaterThan(FruP2UsurperOfFrostState.IceVeilRolls.HiemalRayAt[^1] - 0.6f));
        }
    }

    [Test]
    public void EveryLightFallsFirstSometimes()
    {
        var firsts = Enumerable.Range(0, 200).Select(seed => new FruP2UsurperOfFrostState.IceVeilRolls(new Rng(seed)))
            .Select(state => Enumerable.Range(0, 4).MinBy(state.LightFallsAt)).Distinct().Count();
        Assert.That(firsts, Is.EqualTo(4));
    }
}
