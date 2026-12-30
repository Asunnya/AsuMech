using AsuMech.Core.Game.Party;
using AsuMech.Multiplayer;
using AsuMech.Network;
using AsuMech.Scenarios.Umad.P3BlackHole;

namespace AsuMech.Tests;

// A player on another build of the plugin joins mid-fight and can't read some of what the host sends.
// They can't take a seat, and the players in the fight are sent nothing again on their account.
public class OtherBuildTests
{
    private const double JoinAt = 10;

    [Test]
    public void APlayerWhoCantReadTheHostCostsTheOthersNothing()
    {
        OtherBuild? stranger = null;
        var run = MultiplayerRun.Play(typeof(UmadP3BlackHoleScenario), 0, 1, new PlayerSeat(PartyRole.MeleeDpsA), [new PlayerSeat(PartyRole.CasterDps)],
            immortal: true, network: n => stranger = new OtherBuild((TestRelay)n), inputs: [(JoinAt, 0, host => stranger!.Join(host.Multiplayer.SessionCode!))],
            beforeFrame: client =>
            {
                if (client.IsHost) stranger!.Tick();
            });
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.InputsLeft, Is.Zero, "the fight ended before they joined");
        Assert.That(stranger!.Unread, Is.GreaterThan(100), "messages they couldn't read");

        var again = run.Relay.Delivered.Count(d => d.To == 1 && d.Carried is { From: 0, Resent: true });
        Assert.That(again, Is.Zero, "the host's messages the seated player was sent again");
        Assert.That(stranger.WentOnFrom, Is.GreaterThan(stranger.FirstUnread), "where they were told to go on from");
    }

    private sealed class OtherBuild(TestRelay relay)
    {
        private static readonly string Secret = new('A', 64);
        private readonly Guid id = RelayWire.PeerId(Secret);
        private readonly List<MpMessage> outbox = [];
        private IRelayConnection? link;
        private SessionStream? stream;
        private Task? dialed;
        private bool greeted;

        public int Unread { get; private set; }
        public long FirstUnread { get; private set; }
        public long WentOnFrom { get; private set; }

        public void Join(string code)
        {
            stream = new SessionStream(id, isHost: false, epoch: 1, () => (long)(relay.Now * 1000));
            link = relay.Connect(Secret);
            link.MessageReceived += (message, _, _, sender) => Receive(message, sender);
            dialed = link.ConnectAsync(relay.Address, code);
        }

        public void Tick()
        {
            if (link == null) return;
            relay.RaiseLinkEvents(id);
            if (dialed is not { IsCompleted: true }) return;
            if (!greeted)
            {
                greeted = true;
                outbox.Add(new HelloMessage(id, "Stranger", "0.0.0", "another build", StreamEpoch: 1));
            }
            foreach (var message in outbox) _ = link.SendAsync(message);
            outbox.Clear();
        }

        private void Receive(MpMessage message, Guid sender)
        {
            MpMessage? ask = null;
            switch (message)
            {
                case StreamStateMessage state when state.PeerId == id:
                    outbox.AddRange(stream!.State(sender, state.StreamEpoch, state.Sent, state.Received));
                    break;
                case StreamLostMessage lost when lost.PeerId == id:
                    stream!.Lost(sender, lost.Next);
                    WentOnFrom = lost.Next;
                    break;
                case PingMessage ping:
                    ask = stream!.Ping(sender, ping.StreamSent, null);
                    break;
                case GamePacketsMessage:
                    if (Unread++ == 0) FirstUnread = message.Seq;
                    break;
                case { Seq: > 0 }:
                    stream!.Take(sender, message, out ask);
                    break;
            }
            if (ask != null) outbox.Add(ask);
        }
    }
}
