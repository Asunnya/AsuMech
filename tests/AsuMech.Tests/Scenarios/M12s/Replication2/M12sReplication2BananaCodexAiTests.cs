using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.M12s.Replication2;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.M12s.M12sConstants;
using static AsuMech.Tests.NegativeRun;
using Job = AsuMech.Scenarios.M12s.Replication2.M12sReplication2BananaCodexAi.Job;
using Scenario = AsuMech.Scenarios.M12s.Replication2.M12sReplication2Scenario;

namespace AsuMech.Tests;

public class M12sReplication2BananaCodexAiTests
{
    private const int BananaCodex = 1;

    [Test]
    public void TheStratIsListedAfterCloneZone()
        => Assert.That(new Scenario().AiStrats[BananaCodex].Name, Is.EqualTo("Banana Codex"));

    // West (D) is relative north: each clone's compass spot names its job.
    [TestCase(0, Job.ConeClockwise)]
    [TestCase(1, Job.DefamationClockwise)]
    [TestCase(2, Job.Nothing)]
    [TestCase(3, Job.DefamationCounterClockwise)]
    [TestCase(4, Job.ConeCounterClockwise)]
    [TestCase(5, Job.StackCounterClockwise)]
    [TestCase(6, Job.Boss)]
    [TestCase(7, Job.StackClockwise)]
    public void EachCloneSpotHasItsJob(int spot, Job job)
        => Assert.That(M12sReplication2BananaCodexAi.JobOf(spot), Is.EqualTo(job));

    [Test]
    public void TheNorthernClonesAndTheBossTetherStackOnFour()
    {
        var east = Enumerable.Range(0, M12sReplication2State.PlayerClones)
            .Where(spot => M12sReplication2BananaCodexAi.InTheEastStack(M12sReplication2BananaCodexAi.JobOf(spot)));
        Assert.That(east, Is.EquivalentTo(new[] { 0, 1, 6, 7 }));
    }

    private static IEnumerable<TestCaseData> SpotsAndNetherwrath()
        => from spot in Enumerable.Range(0, M12sReplication2State.PlayerClones)
           from far in new[] { false, true }
           select new TestCaseData(spot, far);

    [TestCaseSource(nameof(SpotsAndNetherwrath))]
    public void EveryCloneClearsOnNearAndFar(int spot, bool far)
        => Negative<Scenario>(PhysRangedDps, BananaCodex)
            .Seed(spot * 13 + (far ? 5 : 2))
            .Overrides<M12sReplication2StateOverrides>(o => { o.PlayerSpot = spot; o.NetherwrathFar = far; })
            .At(Scenario.DashAt, p =>
            {
                foreach (var role in Enum.GetValues<PartyRole>())
                    Assert.That(p.Member(role)!.IsAlive(), Is.True, $"{role} died");
            })
            .TeleportAt(Scenario.DashAt + 0.2f, to: new Vector2(0f, 25f))
            .ShouldKill(TheEnvironment, PhysRangedDps);

    // The cone fires the way its holder faces: turned to the other stack instead of the boss, it kills there.
    [Test]
    public void AConeAimedAtTheOtherStackKillsIt()
        => Negative<Scenario>(MainTank, BananaCodex)
            .Overrides<M12sReplication2StateOverrides>(o => o.PlayerSpot = 0)
            .TeleportAt(Scenario.ProjectionAt - 0.3f, to: new Vector2(-7f, -3.8f), facing: 0f)
            .ShouldKillSomeone(ActionId.CloneHemorrhagicProjection);

    // The proteans line up beside the boss tether's clone, not on it: it replays Firefall Splash.
    [Test]
    public void ProteansStandingOnTheWestCloneDie()
        => Negative<Scenario>(MainTank, BananaCodex)
            .Overrides<M12sReplication2StateOverrides>(o => o.PlayerSpot = 7)
            .TeleportAt(Scenario.ReplayAt[2] - 0.3f, to: new Vector2(-15f, 0f))
            .ShouldKill(ActionId.FirefallSplashReplay, MainTank);

    // The first Firefall line-up spot on the wall is inside the west clone's replay.
    [Test]
    public void TheFirstWallSpotIsTooCloseForTheReplay()
        => Negative<Scenario>(MainTank, BananaCodex)
            .Overrides<M12sReplication2StateOverrides>(o => o.PlayerSpot = 7)
            .TeleportAt(Scenario.ReplayAt[2] - 0.3f, to: new Vector2(-16.6f, -1.9f))
            .ShouldKill(ActionId.FirefallSplashReplay, MainTank);
}
