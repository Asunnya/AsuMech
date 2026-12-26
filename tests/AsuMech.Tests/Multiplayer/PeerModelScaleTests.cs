using System.Reflection;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr.P4Eyes;
using static AsuMech.Scenarios.Dsr.DsrConstants;

namespace AsuMech.Tests;

// An enemy the host's sim resizes is that size on a peer's client too, its hitbox with it.
public class PeerModelScaleTests
{
    private static readonly PlayerSeat Host = new(PartyRole.MeleeDpsA);
    private static readonly PlayerSeat Guest = new(PartyRole.CasterDps);

    // Between two steps of either colour's growth, well clear of the link's delay.
    [TestCase(1.5f)]
    [TestCase(3.7f)]
    [TestCase(5.2f)]
    [TestCase(6.5f)]
    [TestCase(9f)]
    public void DsrsOrbsGrowOnThePeersScreen(float age)
    {
        const float at = DsrP4EyesScenario.OrbSpawnTime;
        List<string> onHost = [], onPeer = [];
        var run = MultiplayerRun.Play(typeof(DsrP4EyesScenario), 0, 1, Host, [Guest], immortal: true, inputs:
        [
            (at + age, 0, host => onHost = Orbs(host)),
            (at + age, 1, peer => onPeer = Orbs(peer)),
        ]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(onHost, Is.Not.Empty);
        Assert.That(onPeer, Is.EqualTo(onHost));
    }

    // The peer's client makes each orb a second after the host sized it.
    [Test]
    public void AnOrbSizedBeforeItLoadsIsThatSizeOnceItDoes()
    {
        const float at = DsrP4EyesScenario.OrbSpawnTime + 1.8f;
        List<string> onHost = [], onPeer = [];
        var run = MultiplayerRun.Play(typeof(DsrP4EyesScenario), 0, 1, Host, [Guest], immortal: true,
            configure: client =>
            {
                if (!client.IsHost) client.Fake.BattleCharas.PacketSpawnFrames = (60, 60);
            },
            inputs: [(at, 0, host => onHost = Orbs(host)), (at, 1, peer => onPeer = Orbs(peer))]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(onHost, Is.Not.Empty);
        Assert.That(onPeer, Is.EqualTo(onHost));
    }

    [Test]
    public void OnlyAChangeOfSizeIsSent()
    {
        uint resized = 0;
        var run = MultiplayerRun.Play(typeof(DsrP4EyesScenario), 0, 1, Host, [Guest], immortal: true, beforeFrame: client =>
        {
            if (!client.IsHost || client.Game.ActiveScenario is null || client.Game.Events.Elapsed is < 10f or > 12f) return;
            var enemy = client.Game.World.Children.OfType<SimEnemy>().First(e => e.IsActive);
            resized = enemy.EntityId;
            enemy.SetModelScale(client.Game.Events.Elapsed < 11f ? 2f : 3f);
        });
        Assert.That(run.Failure, Is.Null);
        var sent = run.Host.StreamSent.Select(s => s.Message).OfType<GamePacketsMessage>().SelectMany(m => m.Packets).OfType<ScalePacket>().ToList();
        Assert.That(sent.Where(p => p.Actor == resized).Select(p => p.Scale), Is.EqualTo(new[] { 2f, 3f }));
        Assert.That(sent.Where(p => p.Actor != resized).GroupBy(p => p.Actor).Select(g => g.Count()), Is.Not.Empty.And.All.LessThanOrEqualTo(5), "an orb's seed and four steps");
    }

    [Test]
    public void AMalformedScaleIsRefused()
    {
        List<float> before = [], after = [];
        List<float> Scales(TestClient peer) => peer.Game.World.Children.OfType<SimEnemy>().Where(e => e.IsActive).Select(e => e.Proxy!.ModelScale)
            .Concat(PerRole.All.Select(r => peer.Game.World.Party.Get(r)!.Proxy!.ModelScale)).ToList();
        var run = MultiplayerRun.Play(typeof(DsrP4EyesScenario), 0, 1, Host, [Guest], immortal: true, inputs:
        [
            (10, 1, peer =>
            {
                var replay = (PacketReplay)typeof(MultiplayerManager).GetField("replay", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(peer.Multiplayer)!;
                var enemy = replay.HostActorOf(peer.Game.World.Children.OfType<SimEnemy>().First(e => e.IsActive));
                before = Scales(peer);
                foreach (var scale in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 0f, -1f, 1000f }) replay.Apply(new ScalePacket(enemy, scale));
                foreach (var actor in new[] { PacketActor.Self, PacketActor.Seat(Host.Role), 0x4FFFFFFFu }) replay.Apply(new ScalePacket(actor, 2f));
                after = Scales(peer);
            }),
        ]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(before, Has.Count.GreaterThan(PerRole.All.Length));
        Assert.That(after, Is.EqualTo(before));
    }

    private static List<string> Orbs(TestClient client)
        => client.Game.World.Children.OfType<SimEnemy>()
            .Where(e => e.IsActive && e.SpawnConfig.BNpcBaseId is BNpcBaseId.GildedPrice or BNpcBaseId.AzurePrice)
            .Select(e => $"{e.SpawnConfig.BNpcBaseId} at ({e.Position.X:F1},{e.Position.Z:F1}): scale {e.Proxy!.ModelScale}, hitbox {e.HitboxRadius:F3}")
            .Order().ToList();
}
