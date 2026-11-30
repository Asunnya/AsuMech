using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Umad.P3BlackHole;
using BattleTalkId = AsuMech.Scenarios.Dsr.DsrConstants.BattleTalkId;
using BNpcBaseId = AsuMech.Scenarios.Umad.UmadConstants.BNpcBaseId;

namespace AsuMech.Tests;

// A boss's line names the boss as each client knows it: the host's own actor, the peer's mirror
// of it, which has an id of its own.
public class BattleTalkSpeakerTests
{
    private const double SayAt = 10;

    [Test]
    public void EachClientsLineNamesItsOwnCopyOfTheSpeaker()
    {
        static void Say(TestClient client)
            => client.Game.World.Children.OfType<SimEnemy>().First(e => e.BNpcBaseId == BNpcBaseId.KefkaP3)
                .BattleTalk(BattleTalkId.FeebleLight, 3000);
        var run = MultiplayerRun.Play(typeof(UmadP3BlackHoleScenario), 0, 1, new PlayerSeat(PartyRole.MeleeDpsA), [new PlayerSeat(PartyRole.CasterDps)],
            immortal: true, inputs: [(SayAt, 0, Say)]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.InputsLeft, Is.Zero);

        var hostKefka = Kefka(run.Host);
        var peerKefka = Kefka(run.Peers[0]);
        Assert.That(peerKefka, Is.Not.EqualTo(hostKefka), "the peer's mirror has an id of its own");
        Assert.That(Speakers(run.Host), Is.EqualTo(new[] { hostKefka }), "the host's");
        Assert.That(Speakers(run.Peers[0]), Is.EqualTo(new[] { peerKefka }), "the peer's");
    }

    private static string Kefka(TestClient client)
        => client.Fake.Timeline.Rows.Single(r => r["kind"] == "spawn" && r["id"] == BNpcBaseId.KefkaP3.ToString())["actor"];

    private static List<string> Speakers(TestClient client)
        => client.Fake.Timeline.Rows.Where(r => r["kind"] == "battle_talk" && r["id"] == BattleTalkId.FeebleLight.ToString())
            .Select(r => r["actor"]).ToList();
}
