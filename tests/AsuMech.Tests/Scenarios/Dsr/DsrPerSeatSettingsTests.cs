using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr;
using AsuMech.Scenarios.Dsr.P2Thordan;
using AsuMech.Scenarios.Dsr.P3Nidhogg;
using AsuMech.Scenarios.Dsr.P5Death;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// A host sets who carries what for each seat.
public class DsrPerSeatSettingsTests
{
    private static readonly PartyRole[] AllRoles = Enum.GetValues<PartyRole>();

    [SetUp]
    public void SeatsAreReal() => PerRole.ForceSeats = true;

    [TearDown]
    public void SeatsAreNot() => PerRole.ForceSeats = false;

    [Test]
    public void EverySeatThatAskedGetsAMeteor()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var overrides = new DsrP2ThordanStateOverrides();
            overrides.Meteor[ShieldHealer] = true;
            Assert.That(new DsrP2ThordanState(new Rng(seed), overrides).MeteorTargets, Does.Contain(ShieldHealer).And.Exactly(2).Items.And.All.LessThanOrEqualTo(ShieldHealer));
            overrides.Meteor[MainTank] = true;
            Assert.That(new DsrP2ThordanState(new Rng(seed), overrides).MeteorTargets, Is.EqualTo(new[] { MainTank, ShieldHealer }));
        }
    }

    [Test]
    public void EverySeatGetsTheNumberAndArrowItAskedFor()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var overrides = new DsrP3NidhoggStateOverrides();
            (overrides.PlayerLine[MainTank], overrides.PlayerArrow[MainTank]) = (1, DiveArrow.Up);
            (overrides.PlayerLine[OffTank], overrides.PlayerArrow[OffTank]) = (1, DiveArrow.Down);
            (overrides.PlayerLine[RegenHealer], overrides.PlayerArrow[RegenHealer]) = (2, DiveArrow.Circle);
            (overrides.PlayerLine[CasterDps], overrides.PlayerArrow[CasterDps]) = (3, DiveArrow.Down);
            Assert.That(overrides.Validate().Any, Is.False);
            var state = new DsrP3NidhoggState(new Rng(seed), overrides, MeleeDpsA);
            foreach (var role in new[] { MainTank, OffTank, RegenHealer, CasterDps })
            {
                Assert.That(state.Lines[role], Is.EqualTo(overrides.PlayerLine[role]), $"{role}'s number on seed {seed}");
                Assert.That(state.Arrows[role], Is.EqualTo(overrides.PlayerArrow[role]), $"{role}'s arrow on seed {seed}");
            }
            Assert.That(DsrP3NidhoggState.FromNetworkReplay(AllRoles.Select(r => state.Lines[r]).ToArray(), AllRoles.Select(r => state.Arrows[r]).ToArray(),
                state.LashFirst.ToArray(), state.TowerSoakers.ToArray()), Is.Not.Null, $"a layout the fight deals on seed {seed}");
        }
    }

    [Test]
    public void EverySeatLinesUpAtTheCongaSpotItAskedFor()
    {
        var overrides = new DsrP5DeathStateOverrides();
        (overrides.PlayerCongaSlot[MainTank], overrides.PlayerCongaSlot[CasterDps]) = (7, 0);
        var line = DsrP5DeathAi.CongaLineWithPlayersAt(new DsrP5DeathState(new Rng(1), overrides).ChosenCongaSlots, AllRoles);
        Assert.That(line, Is.EqualTo(new[] { CasterDps, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, MainTank }));
    }

    [Test]
    public void MoreThanTheFightDealsIsAConflict()
    {
        var thordan = new DsrP2ThordanStateOverrides();
        thordan.Meteor[MainTank] = thordan.Meteor[CasterDps] = true;
        var nidhogg = new DsrP3NidhoggStateOverrides();
        nidhogg.PlayerLine[MainTank] = nidhogg.PlayerLine[OffTank] = nidhogg.PlayerLine[CasterDps] = 2;
        var death = new DsrP5DeathStateOverrides();
        death.PlayerCongaSlot[MainTank] = death.PlayerCongaSlot[OffTank] = 4;
        Assert.Multiple(() =>
        {
            Assert.That(thordan.Validate().Any, Is.True, "meteors on a support and a DPS");
            Assert.That(nidhogg.Validate().Any, Is.True, "three seconds in line");
            Assert.That(death.Validate().Any, Is.True, "two at one conga spot");
        });
    }
}
