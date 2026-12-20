using AsuMech.Core.Game.Party;
using AsuMech.Multiplayer;

namespace AsuMech.Tests;

// A relay that refuses the password refuses it again however often it's asked: the session ends
// there, saying so.
public class RejectedPasswordTests
{
    private const double FrameSeconds = 1.0 / 60;
    // Past the first reconnect's backoff, short of the join deadline.
    private const double Later = 10;

    private TestRelay relay = null!;
    private TestClient client = null!;

    [SetUp]
    public void Connect()
    {
        relay = new TestRelay(0, _ => TestRelay.Perfect);
        client = new TestClient("Player", PartyRole.MainTank, 0, relay, isHost: false, slotOffset: 0, spawnFrames: (0, 0));
    }

    [TearDown]
    public void Leave() => client.Do(client.Multiplayer.LeaveSession);

    [Test]
    public void HostingReportsItAndStops()
    {
        relay.RejectsPassword = true;
        client.Do(() => client.Multiplayer.HostSession(TestRelay.Address));
        Run(Later);

        Assert.That(client.Multiplayer.InSession, Is.False);
        Assert.That(client.Multiplayer.ConnectionError, Does.Contain("rejected the password"));
        Assert.That(client.Multiplayer.IsReconnecting, Is.False);
        Assert.That(relay.ConnectionCount, Is.EqualTo(1), "connection attempts");
    }

    [Test]
    public void JoiningReportsItAndStops()
    {
        relay.RejectsPassword = true;
        client.Do(() => client.Multiplayer.JoinSession(TestRelay.Address, "TESTRM"));
        Run(Later);

        Assert.That(client.Multiplayer.InSession, Is.False);
        Assert.That(client.Multiplayer.SessionEndReason, Does.Contain("rejected the password"));
        Assert.That(client.Multiplayer.IsReconnecting, Is.False);
        Assert.That(relay.ConnectionCount, Is.EqualTo(1), "connection attempts");
    }

    // There's no password box to send the player to.
    [Test]
    public void TheDefaultServerAskingSaysToUpdate()
    {
        relay.RejectsPassword = true;
        client.Do(() => client.Multiplayer.HostSession(DefaultRelay.Url));
        Run(Later);

        Assert.That(client.Multiplayer.InSession, Is.False);
        Assert.That(client.Multiplayer.ConnectionError, Does.Contain("update AsuMech"));
    }

    [Test]
    public void APasswordRefusedOnReconnectingEndsTheSession()
    {
        client.Do(() => client.Multiplayer.HostSession(TestRelay.Address));
        Run(1);
        Assert.That(client.Multiplayer.IsConnected);

        relay.RejectsPassword = true;
        relay.Schedule(0, relay.Now, new LinkDrops(0));
        Run(Later);

        Assert.That(client.Multiplayer.InSession, Is.False);
        Assert.That(client.Multiplayer.SessionEndReason, Does.Contain("rejected the password"));
        Assert.That(relay.ConnectionCount, Is.EqualTo(2), "the first connection and one reconnect");
    }

    private void Run(double seconds)
    {
        for (var until = relay.Now + seconds; relay.Now < until;)
        {
            relay.AdvanceTo(relay.Now + FrameSeconds);
            client.Frame((float)FrameSeconds);
        }
    }
}
