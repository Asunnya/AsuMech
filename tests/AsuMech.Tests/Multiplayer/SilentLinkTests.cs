using AsuMech.Core.Game.Party;
using AsuMech.Multiplayer;
using AsuMech.Scenarios.Umad.P3LimitCut;

namespace AsuMech.Tests;

// A peer's link going quiet without dropping: what the relay sends down its connection holds, as
// TCP holds it backing off on a lossy path, while its own sends still get through and a new
// connection would get through at once. Mid-fight or between fights, the peer has to keep its seat
// and play on; a peer whose host really is gone still has to end up out of the session. A peer on
// the far side of an ocean, its link slow and lossy but alive, has to play its fights through on
// the connection it joined on.
public class SilentLinkTests
{
    private static readonly PlayerSeat Host = new(PartyRole.MeleeDpsA);
    private static readonly PlayerSeat[] Peers = [new(PartyRole.MainTank), new(PartyRole.CasterDps)];
    private static readonly Type Fight = typeof(UmadP3LimitCutScenario);
    // Into the fight, with most of it still to come.
    private const double HangAt = 15;
    // Longer than any session here lasts after it.
    private const double ForGood = 600;
    // Short of the stale timeout (MultiplayerManager.PeerStaleTimeoutMs): a stall the link
    // recovers from on its own.
    private const double ShortHang = 5;
    // Long enough for the peer to notice the quiet and reconnect before the next start.
    private const double Between = 15;
    // A peer gives up on its host within two stale timeouts: the quiet connection, then a fresh
    // one the host never answers.
    private const double GoneWithin = 20;
    // One that can't get any connection back: the quiet, then the time it keeps trying.
    private const double OfflineWithin = 30;

    [Test]
    public void APeerWhoseDownloadsHangMidFightPlaysOn()
    {
        var run = HangMidFight(new DownloadsHang(ForGood), runs: 1);
        Verify(run, hung: 1);
    }

    // As after a run's end, the stay going on.
    [Test]
    public void APeerWhoseDownloadsHangBetweenFightsKeepsItsSeat()
    {
        var run = MultiplayerRun.Play(Fight, 0, 1, Host, Peers, immortal: true, runs: 2, between: Between,
            interrupt: relay => relay.AfterReceiving(1, c => c is { From: 0, Message: EndMessage }, new DownloadsHang(ForGood)));
        Assert.That(run.Relay.TriggersPending, Is.Zero, "the peer's downloads never hung");
        Verify(run, hung: 1);
    }

    // New connections fail too until after the host's 10 s limit for a peer behind: the host calls
    // the run off, and the next one goes ahead with everyone.
    [Test]
    public void APeerWhoseDownloadsHangWhileItsPathIsDownKeepsItsSeat()
    {
        var run = HangMidFight(new DownloadsHang(ForGood, Outage: 11), runs: 2);
        Verify(run, hung: 1);
    }

    [Test]
    public void APeerWhoseDownloadsStallBrieflyStaysOnItsConnection()
    {
        var run = HangMidFight(new DownloadsHang(ShortHang), runs: 1);
        Verify(run, hung: null);
    }

    [Test]
    public void ASessionAcrossTheAtlanticStaysOnItsConnections()
    {
        var run = MultiplayerRun.Play(Fight, 0, 1, Host, Peers, peerLink: BadConnections.TransatlanticPeer, immortal: true, runs: 2);
        Verify(run, hung: null);
    }

    // Its link gone for good mid-fight, as when its game closes.
    [Test]
    public void APeerStillLeavesAHostThatIsGone()
    {
        ISessionNetwork network = null!;
        var goneAt = double.NaN;
        var learned = new Dictionary<string, double>();
        var run = MultiplayerRun.Play(Fight, 0, 1, Host, Peers, immortal: true, network: n => network = n,
            inputs: [(HangAt, 0, _ =>
            {
                goneAt = network.Now;
                network.Schedule(0, network.Now, new LinkDrops(ForGood));
            })],
            beforeFrame: client =>
            {
                if (!double.IsNaN(goneAt) && !client.IsHost && client.Multiplayer.SessionCode == null)
                    learned.TryAdd(client.Name, network.Now - goneAt);
            });
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.InputsLeft, Is.Zero, "the fight ended before the host's link went");
        Assert.Multiple(() =>
        {
            foreach (var peer in run.Peers)
            {
                Assert.That(peer.Multiplayer.SessionEndReason, Is.EqualTo("Lost contact with the host."), $"what {peer.Name}'s client says");
                Assert.That(learned.GetValueOrDefault(peer.Name, double.PositiveInfinity), Is.LessThanOrEqualTo(GoneWithin), $"seconds until {peer.Name} left");
                Assert.That(peer.Game.World.Map.IsInInstance, Is.False, $"{peer.Name}'s client still in the fight");
            }
        });
    }

    // The peer's own internet gone for good: nothing it dials ever answers.
    [Test]
    public void APeerThatStaysOfflineLeavesTheFight()
    {
        ISessionNetwork network = null!;
        double hungAt = double.NaN, leftAt = double.NaN;
        var run = MultiplayerRun.Play(Fight, 0, 1, Host, Peers, immortal: true, network: n => network = n, flush: OfflineWithin,
            inputs: [(HangAt, 0, _ =>
            {
                hungAt = network.Now;
                network.Schedule(1, network.Now, new DownloadsHang(ForGood, Outage: ForGood));
            })],
            beforeFrame: client =>
            {
                if (double.IsNaN(leftAt) && !double.IsNaN(hungAt) && client.Seat == Peers[0].Role && client.Multiplayer.SessionCode == null)
                    leftAt = network.Now;
            });
        var offline = run.Peers.Single(p => p.Seat == Peers[0].Role);
        Assert.Multiple(() =>
        {
            Assert.That(leftAt - hungAt, Is.LessThanOrEqualTo(OfflineWithin), "seconds until it left");
            Assert.That(offline.Multiplayer.SessionEndReason, Is.EqualTo("Lost contact with the host."));
            Assert.That(offline.Game.World.Map.IsInInstance, Is.False, "still in the fight");
        });
    }

    private static MultiplayerRun HangMidFight(LinkFault hang, int runs)
    {
        ISessionNetwork network = null!;
        return MultiplayerRun.Play(Fight, 0, 1, Host, Peers, immortal: true, runs: runs, between: Between, network: n => network = n,
            inputs: [(HangAt, 0, _ => network.Schedule(1, network.Now, hang))]);
    }

    // Everything a session needs holds through to its last fight. hung: the peer whose connection
    // went quiet, which it has to have replaced; every other client stays on the one it joined on.
    private static void Verify(MultiplayerRun run, int? hung)
    {
        foreach (var (start, end) in run.Fights) TestContext.Out.WriteLine($"fight from {start:F2}s to {end:F2}s");
        foreach (var (client, down, up) in run.Relay.Outages) TestContext.Out.WriteLine($"{SessionChecks.Who(client)} quiet from {down:F2}s, on a new connection at {up:F2}s");
        foreach (var client in run.Peers.Prepend(run.Host))
        foreach (var warning in client.Log.Warnings.Where(w => w.StartsWith("[Multiplayer]", StringComparison.Ordinal)).Take(10))
            TestContext.Out.WriteLine($"{client.Name}: {warning}");
        var problems = SessionChecks.Problems(run);
        foreach (var peer in run.Peers)
            if (peer.Multiplayer.SessionEndReason is { } reason) problems.Insert(0, $"{peer.Name}'s session ended: {reason}");
        if (run.Failure == null)
            for (var client = 0; client <= run.Peers.Count; client++)
            {
                var opened = run.Relay.ConnectionsOpened(client);
                if (client == hung ? opened < 2 : opened != 1)
                    problems.Add($"{SessionChecks.Who(client)} opened {opened} connection(s)");
            }
        foreach (var problem in problems.Take(40)) TestContext.Out.WriteLine(problem);
        Assert.That(problems, Is.Empty);
    }
}
