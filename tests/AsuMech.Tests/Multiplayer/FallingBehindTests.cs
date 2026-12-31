using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Tea.I1LimitCut;
using AsuMech.Scenarios.Umad.P3LimitCut;

namespace AsuMech.Tests;

// A peer whose download can't keep up with what the host sends falls further behind every second
// while still hearing from the host, so nothing else notices. Once it's more than 10 s behind, the
// host ends the run for everyone, saying who. In every multiplayer scenario, with the peer's
// download well under what the host sends: the run ends this way only once the peer really is
// that far behind, and if it doesn't, the peer never got a ping cycle past it. What it says has to
// be true: a player is only named when the others are keeping up.
public class FallingBehindTests
{
    // Two thirds or less of what a fight's host sends each second.
    private static readonly ConnectionProfile Starved = TestRelay.Perfect with { Name = "12 KB/s download", DownloadRate = 12_000 };
    private const double LimitSeconds = 10, PingSeconds = 2;
    // The end of the run comes after everything already on its way: up to 21 s of it in the fights
    // that send the most.
    private const double StillOnItsWaySeconds = 25;

    private static IEnumerable<TestCaseData> Scenarios() =>
        from scenario in ScenarioCatalog.Create().Scenarios.Where(s => s.SupportsMultiplayer)
        select new TestCaseData(scenario.GetType()).SetArgDisplayNames(scenario.FullName());

    [TestCaseSource(nameof(Scenarios))]
    public void TheHostEndsTheRunOnceAPeerFallsMoreThanTenSecondsBehind(Type scenarioType)
    {
        var run = MultiplayerRun.Play(scenarioType, 0, 1, new PlayerSeat(PartyRole.MeleeDpsA), [new PlayerSeat(PartyRole.CasterDps)],
            peerLink: Starved, immortal: true);
        Assert.That(run.Failure, Is.Null);
        var behind = run.Relay.MaxHostDelay;
        var reason = run.Host.Multiplayer.RunEndReason;
        TestContext.Out.WriteLine($"Fell {behind:F1}s behind; {reason ?? "the run went on"}.");
        if (reason == null)
        {
            Assert.That(behind, Is.LessThan(LimitSeconds + PingSeconds), "a peer this far behind kept playing");
            return;
        }
        Assert.That(reason, Is.EqualTo($"the connection between {run.Host.Name} and {run.Peers[0].Name} fell more than {LimitSeconds} seconds behind"));
        // A frame's slack: a ping can reach the peer a frame before its answer reaches the host.
        Assert.That(behind, Is.GreaterThan(LimitSeconds - 0.1), "the run ended before the peer was that far behind");
        Assert.That(run.Peers[0].Multiplayer.RunEndReason, Is.EqualTo(reason), "the peer never learned why its run ended");
        Assert.That(behind, Is.LessThan(StillOnItsWaySeconds), "the peer only fell further behind");
    }

    // What the host sent as its link dropped is missing from what the peer gets seconds later, and
    // the peer asks for it again for as long as the answer takes to reach it.
    [Test]
    public void ALatePeerCatchesUpOnWhatTheHostsDroppedLinkLost()
    {
        ISessionNetwork network = null!;
        var run = MultiplayerRun.Play(typeof(TeaI1LimitCutScenario), 0, 1, new PlayerSeat(PartyRole.MeleeDpsA), [new PlayerSeat(PartyRole.CasterDps)],
            peerLink: Starved, immortal: true, network: n => network = n,
            inputs: [(HangAt, 0, _ => network.Schedule(0, network.Now, new LinkDrops(0)))]);
        TestContext.Out.WriteLine($"Fell {run.Relay.MaxHostDelay:F1}s behind; {run.Host.Multiplayer.RunEndReason ?? "the run went on"} at {run.EndedAt - run.StartedAt:F1}s.");
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Relay.MaxHostDelay, Is.LessThan(2 * LimitSeconds), "the peer only fell further behind");
    }

    private static readonly PlayerSeat Host = new(PartyRole.MeleeDpsA);
    private static readonly PlayerSeat[] Peers = [new(PartyRole.MainTank), new(PartyRole.CasterDps)];
    private static readonly Type Fight = typeof(UmadP3LimitCutScenario);
    // Into the fight, with most of it still to come.
    private const double HangAt = 15;

    [Test]
    public void OnePlayerBehindIsNamed()
    {
        // Its new connections fail too until the run is over.
        var run = Hang(client: 1, new DownloadsHang(600, Outage: 12));
        Assert.That(run.Host.Multiplayer.RunEndReason, Is.EqualTo($"{run.Peers[0].Name} fell more than {LimitSeconds} seconds behind"));
        Assert.That(run.Relay.ConnectionsOpened(0), Is.EqualTo(1), "connections the host opened");
    }

    // Every connection the host opens is as slow as the last.
    [Test]
    public void EveryoneBehindIsTheHostsConnection()
    {
        var run = MultiplayerRun.Play(Fight, 0, 1, Host, Peers, immortal: true,
            hostLink: TestRelay.Perfect with { Name = "5 KB/s download", DownloadRate = 5_000 });
        Assert.That(run.Failure, Is.Null);
        TestContext.Out.WriteLine($"The run ended {run.EndedAt - run.StartedAt:F1}s in.");
        foreach (var client in run.Peers.Prepend(run.Host))
            Assert.That(client.Multiplayer.RunEndReason, Is.EqualTo($"{run.Host.Name}'s connection to the server fell more than {LimitSeconds} seconds behind"), $"what {client.Name}'s client says");
        Assert.That(run.Relay.ConnectionsOpened(0), Is.InRange(2, 3), "connections the host opened");
    }

    private static MultiplayerRun Hang(int client, LinkFault hang)
    {
        ISessionNetwork network = null!;
        var run = MultiplayerRun.Play(Fight, 0, 1, Host, Peers, immortal: true, network: n => network = n,
            inputs: [(HangAt, 0, _ => network.Schedule(client, network.Now, hang))]);
        Assert.That(run.Failure, Is.Null);
        return run;
    }
}
