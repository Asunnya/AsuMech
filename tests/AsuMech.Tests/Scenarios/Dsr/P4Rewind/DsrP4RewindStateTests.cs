using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr.P4Rewind;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class DsrP4RewindStateTests
{
    [Test]
    public void EitherTankIsRolledToLimitBreak()
        => Assert.That(Enumerable.Range(0, 64).Select(seed => new DsrP4RewindState(new Rng(seed)).LimitBreakTank).ToHashSet(), Is.EquivalentTo(new[] { MainTank, OffTank }));

    [Test]
    public void TheOnlyTankPlayedByAPersonHasTheLimitBreak([Values(MainTank, OffTank)] PartyRole tank, [Range(0, 7)] int seed)
        => Assert.That(new DsrP4RewindState(new Rng(seed), tanksPlayedByPeople: [tank]).LimitBreakTank, Is.EqualTo(tank));

    [Test]
    public void TheSettingGoesBeforeAPersonsSeat([Values(MainTank, OffTank)] PartyRole tank)
        => Assert.That(new DsrP4RewindState(new Rng(1), new DsrP4RewindStateOverrides { LimitBreakTank = tank }, [tank == MainTank ? OffTank : MainTank]).LimitBreakTank, Is.EqualTo(tank));

    [Test]
    public void OnlyATankComesOffTheWire()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            Assert.That(DsrP4RewindState.FromNetworkReplay(role)?.LimitBreakTank, role is MainTank or OffTank ? Is.EqualTo(role) : Is.Null);
        Assert.That(DsrP4RewindState.FromNetworkReplay((PartyRole)99), Is.Null);
    }
}
