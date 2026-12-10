using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr.P5Wrath;

namespace AsuMech.Tests;

public class DsrP5WrathStateTests
{
    private static IEnumerable<DsrP5WrathState> Rolls(int count = 300)
        => Enumerable.Range(0, count).Select(seed => new DsrP5WrathState(new Rng(seed)));

    [Test]
    public void TethersDefamationAndDivebombGoToFourDifferentPlayers()
    {
        foreach (var state in Rolls())
        {
            var marked = state.Tethered.Append(state.Defamation).Append(state.Divebomb).ToList();
            Assert.That(marked.Distinct().Count(), Is.EqualTo(4));
        }
    }

    [Test]
    public void LiquidHeavenTakesAPlainPlayerAndEruptionsAMarkedOne()
    {
        foreach (var state in Rolls())
        {
            Assert.That(state.Plain, Does.Contain(state.LiquidHeaven));
            Assert.That(state.Marked, Does.Contain(state.Eruptions));
        }
    }

    [Test]
    public void NeitherFireBaitGoesToAThunderstruckPlayer()
    {
        foreach (var state in Rolls(2000))
        {
            Assert.That(state.Lightning, Does.Not.Contain(state.LiquidHeaven));
            Assert.That(state.Lightning, Does.Not.Contain(state.Eruptions));
        }
    }

    [Test]
    public void LightningStillLandsOnMarkedAndPlainPlayers()
    {
        var rolls = Rolls(2000).ToList();
        Assert.That(rolls.Any(s => s.Lightning.Any(r => s.Marked.Contains(r))), Is.True);
        Assert.That(rolls.Any(s => s.Lightning.Any(r => s.Plain.Contains(r))), Is.True);
        Assert.That(rolls.Any(s => s.Lightning.Contains(s.Divebomb)), Is.True);
    }

    [Test]
    public void EruptionsFallOnTheOnlyMarkedPlayerLeftWithoutLightning()
    {
        foreach (var seed in Enumerable.Range(0, 50))
        {
            var state = new DsrP5WrathState(new Rng(seed), new DsrP5WrathStateOverrides
            {
                Tethered = [PartyRole.MainTank, PartyRole.OffTank],
                Defamation = PartyRole.RegenHealer,
                Divebomb = PartyRole.ShieldHealer,
                Lightning = [PartyRole.MainTank, PartyRole.RegenHealer],
            });
            Assert.That(state.Eruptions, Is.EqualTo(PartyRole.OffTank));
        }
    }

    [Test]
    public void TheDragonSitsOnACardinalAndTheCastersOnItsAxis()
    {
        foreach (var state in Rolls())
        {
            Assert.That(new[] { 0f, 90f, 180f, 270f }, Does.Contain(state.DragonBearing));
            Assert.That((state.WarriorBearing - state.DragonBearing + 360f) % 180f, Is.EqualTo(0f));
        }
    }

    [Test]
    public void LightningHitsTwoDifferentPlayers()
    {
        foreach (var state in Rolls())
            Assert.That(state.Lightning.Distinct().Count(), Is.EqualTo(2));
    }
}
