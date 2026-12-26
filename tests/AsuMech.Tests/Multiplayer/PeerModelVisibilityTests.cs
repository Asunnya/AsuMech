using System.Globalization;
using System.Numerics;
using System.Reflection;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr.P2Thordan;
using AsuMech.Scenarios.Fru.P1Fatebreaker;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

// A model the host's sim hides or shows is hidden or shown on a peer's client too, and one drawn
// only near the player is judged by each client for its own.
public class PeerModelVisibilityTests
{
    private const PartyRole HostSeat = PartyRole.MeleeDpsA, GuestSeat = PartyRole.CasterDps;
    private const uint AnyEnemy = BNpcBaseId.FatebreakerImage;
    // The whole phase's clock.
    private const float FatebreakerGone = 32f, FatebreakerBack = 78f;

    private enum Model { Absent, Hidden, Drawn }

    private readonly record struct Change(double At, Model Model);

    private static IEnumerable<TestCaseData> Scenarios() =>
        ScenarioCatalog.Create().Scenarios.Where(s => s.SupportsMultiplayer)
            .Select(s => new TestCaseData(s.GetType()).SetArgDisplayNames(s.FullName()));

    [TestCaseSource(nameof(Scenarios))]
    public void APeerDrawsTheModelsTheHostDraws(Type scenarioType)
    {
        var (run, drawn) = Watch(scenarioType);
        var slack = ClientParity.Slack(run);
        Assert.That(Differences(run, drawn, slack), Is.Empty);
    }

    [Test]
    public void TheDsrKnightsAndThordanLeaveThePeersScreen()
    {
        var (run, drawn) = Watch(typeof(DsrP2ThordanScenario));
        var hidden = drawn[run.Peers[0]].Count(track => track.Value.Any(c => c.Model == Model.Hidden));
        Assert.That(hidden, Is.GreaterThan(1), "models hidden on the peer's client at some point");
    }

    // The peer's client creates the actor a second after the host hid it, and draws it by itself
    // as the model finishes loading.
    [Test]
    public void AModelHiddenBeforeItLoadsStaysHidden()
    {
        const uint boss = BNpcBaseId.Fatebreaker;
        var loadedFor = 0;
        var seenDrawn = 0;
        SimEnemy? Boss(TestClient client) => client.Game.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == boss);
        var run = Play(typeof(FruP1FatebreakerScenario), configure: client =>
            {
                Overrides(client).Practice = P1Practice.TurnOfTheHeavens;
                if (!client.IsHost) client.Fake.BattleCharas.PacketSpawnFrames = (60, 60);
            },
            beforeFrame: client =>
            {
                if (client.IsHost || Boss(client) is not { } enemy || client.Fake.BattleCharas.Find(enemy.EntityId) is not { } actor) return;
                if (client.Game.Events.Elapsed > 74f) return;
                loadedFor++;
                if (loadedFor < 30) actor.HasDrawObject = false;
                else if (loadedFor == 30) (actor.HasDrawObject, actor.IsDrawObjectVisible) = (true, true);
                else if (actor.IsDrawObjectVisible) seenDrawn++;
            });
        Assert.That(run.Failure, Is.Null);
        Assert.That(loadedFor, Is.GreaterThan(60), "the boss reached the peer");
        Assert.That(seenDrawn, Is.Zero, "frames the hidden boss was drawn after its model loaded");
    }

    // The link down as the boss leaves, and again as he returns.
    [TestCase(31f, FatebreakerGone, false)]
    [TestCase(75.5f, FatebreakerBack, true)]
    public void AGuestBackFromABreakDrawsWhatTheHostDraws(float breakAt, float changedBy, bool drawn)
    {
        const float backBy = 8f;
        TestRelay? relay = null;
        bool? onPeer = null;
        var run = Play(typeof(FruP1FatebreakerScenario), interrupt: r => relay = r, inputs:
        [
            (breakAt, 1, _ => relay!.Schedule(1, relay.Now, new LinkDrops(4))),
            (Math.Max(changedBy, breakAt + backBy), 1, peer => onPeer = peer.Game.World.Children.OfType<SimEnemy>()
                .Where(e => e.BNpcBaseId == BNpcBaseId.Fatebreaker)
                .Select(e => (bool?)peer.Fake.BattleCharas.Find(e.EntityId)!.IsDrawObjectVisible).SingleOrDefault()),
        ]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Relay.FaultsApplied, Is.EqualTo(1));
        Assert.That(onPeer, Is.EqualTo(drawn));
    }

    // The next actor to get a hidden one's id is drawn, even when the peer is told of both before
    // its client has made the first.
    [Test]
    public void AHideDoesNotOutliveItsActorOnAReusedId()
    {
        SimEnemy? first = null, second = null;
        uint firstId = 0;
        bool? drawn = null;
        var run = Play(typeof(FruP1FatebreakerScenario),
            configure: client =>
            {
                if (!client.IsHost) client.Fake.BattleCharas.PacketSpawnFrames = (60, 60);
            },
            inputs:
            [
                (5, 0, host =>
                {
                    first = host.Game.World.SpawnEnemy(new EnemySpawnConfig(AnyEnemy));
                    first!.SetVisible(false);
                    firstId = first.EntityId;
                    first.Despawn();
                    second = host.Game.World.SpawnEnemy(new EnemySpawnConfig(AnyEnemy));
                }),
                (9, 1, peer => drawn = Copies(peer, AnyEnemy).Select(a => (bool?)a.IsDrawObjectVisible).SingleOrDefault()),
            ]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(second!.SpawnConfig.BNpcBaseId, Is.EqualTo(AnyEnemy));
        Assert.That(run.Host.Fake.Timeline.Rows.Count(r => r["kind"] == "spawn" && uint.Parse(r["actor"], NumberStyles.HexNumber) == firstId),
            Is.GreaterThan(1), "both took the one id");
        Assert.That(drawn, Is.True);
    }

    // Utopian Sky's fog: the host and the peer check images on different sides of the arena.
    [TestCase(true)]
    [TestCase(false)]
    public void EachClientDrawsTheFogsImagesNearItsOwnPlayer(bool bot)
    {
        var differed = 0;
        var wrong = new List<string>();
        var octants = new Dictionary<string, HashSet<int>>();
        var run = Play(typeof(FruP1FatebreakerScenario), bot, beforeFrame: client =>
        {
            // From every image's arrival to the idle ones leaving, clear of the frames either takes.
            if (client.Game.ActiveScenario is null || client.Game.Events.Elapsed is < 34.5f or > 39.7f) return;
            var player = client.Game.World.Party.Player!.Position;
            var seen = new HashSet<int>();
            for (var octant = 0; octant < 8; octant++)
            {
                var at = FruP1FatebreakerState.UtopianSkyRolls.ImagePosition(octant);
                var image = client.Game.World.Children.OfType<SimEnemy>()
                    .Single(e => e.BNpcBaseId == BNpcBaseId.FatebreakerImage && Vector3.Distance(e.Position, at) < 1f);
                var drawn = client.Fake.BattleCharas.Find(image.EntityId)!.IsDrawObjectVisible;
                if (drawn) seen.Add(octant);
                var away = Vector3.Distance(at, player);
                // A step's worth either side of the edge: the model follows a frame later.
                if (MathF.Abs(away - ConcealedSightRange) > 0.5f && drawn != away < ConcealedSightRange)
                    wrong.Add($"{client.Name} at {client.Game.Events.Elapsed:F2}s: image {octant}, {away:F1}y away, {(drawn ? "drawn" : "hidden")}");
            }
            octants[client.Name] = seen;
            if (octants.Count == 2 && !octants.Values.First().SetEquals(octants.Values.Last())) differed++;
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(wrong, Is.Empty);
        Assert.That(differed, Is.GreaterThan(0), "frames the two clients drew different images");
    }

    // The images that cut nothing fade as each client last drew them, whoever walks up to one then.
    [Test]
    public void AFadingImageStaysAsEachClientDrewIt()
    {
        var first = new Dictionary<(string Client, uint Image), bool>();
        var changed = new List<string>();
        var run = Play(typeof(FruP1FatebreakerScenario), beforeFrame: client =>
        {
            if (client.Game.ActiveScenario is null || client.Game.Events.Elapsed is < 40.2f or > 41f) return;
            foreach (var image in client.Game.World.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId == BNpcBaseId.FatebreakerImage))
            {
                var drawn = client.Fake.BattleCharas.Find(image.EntityId)!.IsDrawObjectVisible;
                if (first.TryAdd((client.Name, image.EntityId), drawn) || first[(client.Name, image.EntityId)] == drawn) continue;
                changed.Add($"{client.Name} at {client.Game.Events.Elapsed:F2}s: 0x{image.EntityId:X}");
            }
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(changed, Is.Empty);
        foreach (var client in run.Peers.Prepend(run.Host))
            Assert.That(first.Count(f => f.Key.Client == client.Name), Is.EqualTo(8), client.Name);
    }

    // Only a rule this build knows, over a distance an arena has, and only for an actor the host spawned.
    [Test]
    public void AMalformedSightIsRefused()
    {
        const float at = 10f;
        List<bool> before = [], after = [];
        List<bool> Drawn(TestClient peer) => Copies(peer, BNpcBaseId.Fatebreaker)
            .Concat(PerRole.All.Select(r => peer.Fake.BattleCharas.Find(peer.Game.World.Party.Get(r)!.EntityId)!)).Select(a => a.IsDrawObjectVisible).ToList();
        SightPacket[] refused = [];
        var run = Play(typeof(FruP1FatebreakerScenario), inputs:
        [
            (at, 1, peer =>
            {
                var replay = (PacketReplay)typeof(MultiplayerManager).GetField("replay", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(peer.Multiplayer)!;
                var boss = replay.HostActorOf(peer.Game.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.Fatebreaker));
                refused =
                [
                    new(boss, (ModelSight)99, 0f),
                    new(boss, ModelSight.NearOwnPlayer, float.NaN),
                    new(boss, ModelSight.NearOwnPlayer, -1f),
                    new(boss, ModelSight.NearOwnPlayer, float.PositiveInfinity),
                    new(0x4FFFFFFF, ModelSight.Hidden, 0f),
                    new(PacketActor.Self, ModelSight.Hidden, 0f),
                    new(PacketActor.Seat(HostSeat), ModelSight.Hidden, 0f),
                ];
                before = Drawn(peer);
                foreach (var packet in refused) replay.Apply(packet);
            }),
            (at + 1, 1, peer => after = Drawn(peer)),
        ]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(refused, Is.Not.Empty);
        Assert.That(before, Has.Count.EqualTo(1 + PerRole.All.Length));
        Assert.That(before[0], Is.True);
        Assert.That(after, Is.EqualTo(before));
    }

    private static MultiplayerRun Play(Type scenarioType, bool bot = true, Action<TestRelay>? interrupt = null,
        IEnumerable<(double At, int Client, Action<TestClient> Input)>? inputs = null, Action<TestClient>? configure = null, Action<TestClient>? beforeFrame = null)
        => MultiplayerRun.Play(scenarioType, 0, 1, new PlayerSeat(HostSeat), [new PlayerSeat(GuestSeat, bot)], immortal: true,
            interrupt: interrupt, inputs: inputs, configure: configure, beforeFrame: beforeFrame);

    private static FruP1FatebreakerStateOverrides Overrides(TestClient client)
        => (FruP1FatebreakerStateOverrides)client.Game.Catalog.Scenarios.OfType<FruP1FatebreakerScenario>().Single().SettingsOverrides!;

    private static IEnumerable<FakeCharacter> Copies(TestClient client, uint baseId)
        => client.Game.World.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId == baseId)
            .Select(e => client.Fake.BattleCharas.Find(e.EntityId)).OfType<FakeCharacter>();

    // Each enemy's model through the fight on each client, by the host's id for it.
    private static (MultiplayerRun Run, Dictionary<TestClient, Dictionary<string, List<Change>>> Drawn) Watch(Type scenarioType)
    {
        var drawn = new Dictionary<TestClient, Dictionary<string, List<Change>>>();
        var actors = new Dictionary<(TestClient Client, string Name), FakeCharacter>();
        var run = Play(scenarioType, beforeFrame: client =>
        {
            if (client.Game.ActiveScenario is null) return;
            var now = (double)client.Fake.Timeline.Clock();
            if (!drawn.TryGetValue(client, out var tracks)) drawn[client] = tracks = [];
            var here = new HashSet<string>();
            foreach (var enemy in client.Game.World.Children.OfType<SimEnemy>())
            {
                if (client.Fake.BattleCharas.Find(enemy.EntityId) is not { } actor) continue;
                var name = client.NameAt(enemy.EntityId, now);
                here.Add(name);
                // Its id's last holder left in the same frame.
                if (actors.TryGetValue((client, name), out var last) && last != actor) Note(tracks, name, now, Model.Absent);
                actors[(client, name)] = actor;
                // Each client's own in the fog: EachClientDrawsTheFogsImagesNearItsOwnPlayer.
                var fogged = enemy.ShowsStatus(StatusId.Concealed);
                Note(tracks, name, now, fogged ? Model.Absent : actor.IsDrawObjectVisible ? Model.Drawn : Model.Hidden);
            }
            foreach (var name in tracks.Keys.Where(n => !here.Contains(n))) Note(tracks, name, now, Model.Absent);
        });
        Assert.That(run.Failure, Is.Null);
        return (run, drawn);
    }

    private static void Note(Dictionary<string, List<Change>> tracks, string name, double at, Model model)
    {
        if (!tracks.TryGetValue(name, out var track)) tracks[name] = track = [];
        if (track.Count == 0 || track[^1].Model != model) track.Add(new Change(at, model));
    }

    // Wherever the host's client kept a model one way longer than the link explains, the peer's
    // has to have it that way too.
    private static List<string> Differences(MultiplayerRun run, Dictionary<TestClient, Dictionary<string, List<Change>>> drawn, double slack)
    {
        var differences = new List<string>();
        var peers = drawn[run.Peers[0]];
        foreach (var (name, track) in drawn[run.Host])
            for (var i = 0; i < track.Count; i++)
            {
                var (from, model) = (track[i].At + slack, track[i].Model);
                var to = (i + 1 < track.Count ? track[i + 1].At : run.EndedAt) - slack;
                if (model == Model.Absent || to <= from) continue;
                var peer = peers.GetValueOrDefault(name) ?? [];
                for (var j = 0; j < peer.Count; j++)
                {
                    var (begins, ends) = (Math.Max(peer[j].At, from), Math.Min(j + 1 < peer.Count ? peer[j + 1].At : run.EndedAt, to));
                    if (peer[j].Model != model && begins < ends)
                        differences.Add($"{name}: {model} on the host's client from {track[i].At - run.StartedAt:F2}s, {peer[j].Model} on the peer's at {begins - run.StartedAt:F2}s for {ends - begins:F3}s");
                }
                if (peer.Count == 0) differences.Add($"{name}: never on the peer's client");
            }
        return differences;
    }
}
