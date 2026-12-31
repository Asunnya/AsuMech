using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top.P2Opener;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P2Opener;

public class TopP2OpenerScenarioTests
{
    private const int Lpdu = 0;
    private static readonly int Kr = TopKrTests.StratOf<TopP2OpenerScenario>();

    [Test]
    public void TheFourFarthestEastLoseOmegaMAndTheRestOmegaF([Values(0, 1)] int strat)
    {
        var checkedFilters = false;
        Negative<TopP2OpenerScenario>(PhysRangedDps, strat)
            .TeleportAt(3f, to: new(12, 3))
            .At(9f, p =>
            {
                var byEast = PerRole.All.OrderByDescending(r => p.Member(r)!.Position.X).ToList();
                Assert.That(byEast.Where(r => p.Member(r)!.HasStatus(StatusId.PacketFilterM)), Is.EquivalentTo(byEast.Take(4)));
                Assert.That(byEast.Where(r => p.Member(r)!.HasStatus(StatusId.PacketFilterF)), Is.EquivalentTo(byEast.Skip(4)));
                Assert.That(byEast.Take(4), Does.Contain(PhysRangedDps));
                checkedFilters = true;
            })
            .Play();
        Assert.That(checkedFilters);
    }

    [Test]
    public void SolarRayKillsWhoeverStandsByTheTank()
        => Negative<TopP2OpenerScenario>(RegenHealer, Kr)
            .TeleportAt(12f, to: new(-4.9f, -5.1f))
            .ShouldKill(ActionId.SolarRay_7E6A, RegenHealer);

    // Provokes Omega-F as the strat asks, then the invuln never comes.
    [Test]
    public void ATankHoldingBothBossesNeedsAnInvuln()
        => Negative<TopP2OpenerScenario>(MainTank, Lpdu)
            .WithMitigationChecks()
            .FreezeAt(10f)
            .ShouldKill(ActionId.SolarRay_7E6B, MainTank);

    [Test]
    public void TanksWithABossEachLiveThroughTheirBusters()
    {
        var hits = new List<(uint Action, PartyRole Role)>();
        var listening = false;
        var run = ScenarioRun.Execute(typeof(TopP2OpenerScenario), Kr, 1, new ScenarioRunOptions
        {
            Probe = p =>
            {
                if (listening) return;
                listening = true;
                p.World.ActionResolved += r =>
                {
                    if (r.Action.ActionId is ActionId.SolarRay_7E6A or ActionId.SolarRay_7E6B)
                        hits.AddRange(r.Hits.OfType<AsuMech.Core.SimObjects.ISimPartyMember>().Select(m => (r.Action.ActionId, m.Role)));
                };
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(hits, Is.EquivalentTo(new[] { (ActionId.SolarRay_7E6A, MainTank), (ActionId.SolarRay_7E6B, OffTank) }));
    }
}
