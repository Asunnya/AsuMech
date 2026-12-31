using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top.P2LimitlessSynergy;

namespace AsuMech.Tests.Scenarios.Top.P2LimitlessSynergy;

public class TopP2LimitlessSynergyStateTests
{
    private static TopP2LimitlessSynergyState Roll(int seed, Action<TopP2LimitlessSynergyStateOverrides>? set = null)
    {
        TopP2LimitlessSynergyState? state = null;
        var run = ScenarioRun.Execute(typeof(TopP2LimitlessSynergyScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MainTank,
            StopAt = 0.2f,
            Overrides = o => set?.Invoke((TopP2LimitlessSynergyStateOverrides)o),
            Probe = p => state ??= (p.Game.ActiveScenario as TopP2LimitlessSynergyScenario)?.LastState,
        });
        Assert.That(run.Passed, run.ToString());
        return state!;
    }

    private static readonly List<TopP2LimitlessSynergyState> States = [];

    [OneTimeSetUp]
    public void RollMany() => States.AddRange(Enumerable.Range(1, 60).Select(i => Roll(i * 104729 + 17)));

    [Test]
    public void TheShieldCloneNeverStandsOppositeTheArrowClone()
        => Assert.That(States.Select(s => (s.ArrowClock - s.ShieldClock + 12) % 6), Is.All.Not.EqualTo(0));

    [Test]
    public void NoTwoClonesShareAClock()
        => Assert.That(States.Select(s => new[] { s.ArrowClock, s.ShieldClock, s.MeteorClock }.Distinct().Count()), Is.All.EqualTo(3));

    [Test]
    public void MeteorsMarkThreeDifferentSeatsOfAnyRole()
    {
        Assert.That(States.Select(s => s.Prey.Distinct().Count()), Is.All.EqualTo(3));
        Assert.That(States.SelectMany(s => s.Prey).Distinct().Count(), Is.EqualTo(8));
    }

    [Test]
    public void TheArrowAndTheTethersReachForAnySeat()
    {
        Assert.That(States.Select(s => s.ArrowTarget).Distinct().Count(), Is.EqualTo(8));
        Assert.That(States.SelectMany(s => s.FirstTethers).Distinct().Count(), Is.EqualTo(8));
        Assert.That(States.Select(s => s.FirstTethers.Length), Is.All.EqualTo(2));
    }

    [Test]
    public void ForcedRollsHold([Range(1, 6)] int seed)
    {
        var state = Roll(seed, o =>
        {
            o.Blades = BladeCorner.SW;
            o.ShieldClock = 4;
            o.Tether[PartyRole.CasterDps] = true;
            o.Arrow[PartyRole.OffTank] = true;
            o.Prey[PartyRole.MainTank] = false;
            o.Prey[PartyRole.RegenHealer] = true;
        });
        Assert.That(state.Blades, Is.EqualTo(BladeCorner.SW));
        Assert.That(state.ShieldClock, Is.EqualTo(4));
        Assert.That(state.ArrowClock, Is.Not.AnyOf(4, 10));
        Assert.That(state.FirstTethers, Does.Contain(PartyRole.CasterDps));
        Assert.That(state.ArrowTarget, Is.EqualTo(PartyRole.OffTank));
        Assert.That(state.Prey, Does.Contain(PartyRole.RegenHealer).And.Not.Contain(PartyRole.MainTank));
    }

    [Test]
    public void AShieldOppositeTheArrowIsAConflict()
    {
        Assert.That(new TopP2LimitlessSynergyStateOverrides { ArrowClock = 12, ShieldClock = 6 }.Validate().Problems, Is.Not.Empty);
        Assert.That(new TopP2LimitlessSynergyStateOverrides { ArrowClock = 12, ShieldClock = 5 }.Validate().Problems, Is.Empty);
    }
}
