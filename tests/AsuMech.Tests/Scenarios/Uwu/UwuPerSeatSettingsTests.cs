using AsuMech.Scenarios;
using AsuMech.Scenarios.Uwu.P3Titan;
using AsuMech.Scenarios.Uwu.PrimalRoulette;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// A host sets who carries what for each seat.
public class UwuPerSeatSettingsTests
{
    [SetUp]
    public void SeatsAreReal() => PerRole.ForceSeats = true;

    [TearDown]
    public void SeatsAreNot() => PerRole.ForceSeats = false;

    [Test]
    public void EverySeatThatAskedIsAmongTheTargets()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var gaols = new UwuP3TitanStateOverrides();
            gaols.FirstGaol[MainTank] = gaols.FirstGaol[OffTank] = gaols.FirstGaol[CasterDps] = true;
            var titan = new UwuP3TitanState(new Rng(seed), gaols, MeleeDpsA);
            Assert.That(titan.GaolTargets, Is.SupersetOf(new[] { OffTank, CasterDps }).And.Exactly(3).Items.And.Unique);
            Assert.That(titan.GaolTargets, Does.Not.Contain(MainTank));

            var viscous = new PrimalRouletteStateOverrides();
            viscous.Viscous[MainTank] = viscous.Viscous[OffTank] = viscous.Viscous[CasterDps] = true;
            Assert.That(new PrimalRouletteState(new Rng(seed), MeleeDpsA, viscous).ViscousTargets, Is.EquivalentTo(new[] { MainTank, OffTank, CasterDps }));
        }
    }

    [Test]
    public void AFourthSeatIsAConflict()
    {
        var overrides = new PrimalRouletteStateOverrides();
        foreach (var role in PerRole.All.Take(4)) overrides.Viscous[role] = true;
        Assert.That(overrides.Validate().Any, Is.True);
        overrides.Viscous[PerRole.All[0]] = null;
        Assert.That(overrides.Validate().Any, Is.False);
    }
}
