using AsuMech.Core.SimObjects;
using System.Linq;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.Dsr.P1Knights;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class DsrP1KnightsScenarioTests
{
    // The second Faith Unmoving, which no bot resists by itself.
    private const float FaithUnmoving = 81.98f;

    [Test]
    public void FaithUnmovingSparesWhoeverCarriesKnockbackImmunity()
    {
        var moves = new ForcedMoves();
        (AsuMech.Core.Game.Party.PartyRole Role, ushort Status)[] immune =
            [(MainTank, KnockbackImmunity.ArmsLength), (RegenHealer, KnockbackImmunity.Surecast), (OffTank, KnockbackImmunity.InnerStrength)];
        var run = ScenarioRun.Execute(typeof(DsrP1KnightsScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = FaithUnmoving + 1f,
            Probe = p =>
            {
                if (!p.Crossed(FaithUnmoving - 2f)) return;
                moves.Watch(p);
                foreach (var (role, status) in immune) p.Member(role)!.AddStatus(status, 6f);
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var (role, _) in immune)
                Assert.That(moves.Moved(role, FaithUnmoving - 0.1f, FaithUnmoving + 0.5f), Is.False, $"{role} is immune");
            Assert.That(moves.Moved(MeleeDpsA, FaithUnmoving - 0.1f, FaithUnmoving + 0.5f), Is.True, "MeleeDpsA has no immunity");
        });
    }

    // Execution lands on Adelphel's tank, the one not on the Holy Shield Bash: the main tank in the NA and LPDU strats,
    // the off tank in OCE, where the main tank takes the tether. A player tank without an invuln dies.
    [TestCase(0, MainTank)]
    [TestCase(1, OffTank)]
    [TestCase(2, MainTank)]
    public void ExecutionFallsOnTheTankNotOnTheShieldBash(int strat, AsuMech.Core.Game.Party.PartyRole adelphelTank)
        => NegativeRun.Negative<DsrP1KnightsScenario>(adelphelTank, strat)
            .WithMitigationChecks()
            .FreezeAt(63.2f)
            .ShouldKill(AsuMech.Scenarios.Dsr.DsrConstants.ActionId.Execution, adelphelTank);

    // Adelphel's tank also owns the first Holiest Hallowing: a player there who never interrupts dies to it.
    [TestCase(0, MainTank, OffTank)]
    [TestCase(1, OffTank, MainTank)]
    [TestCase(2, MainTank, OffTank)]
    public void AdelphelsTankOwnsTheFirstHallowingInterrupt(int strat, AsuMech.Core.Game.Party.PartyRole adelphelTank, AsuMech.Core.Game.Party.PartyRole grinnauxTank)
        => NegativeRun.Negative<DsrP1KnightsScenario>(adelphelTank, strat)
            .FreezeAt(66f)
            .At(72f, p =>
            {
                Assert.That(p.Member(adelphelTank)!.IsAlive(), Is.False);
                Assert.That(p.Member(grinnauxTank)!.IsAlive(), Is.True);
            })
            .Play();
}
