using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using AsuMech.Scenarios.Fru.P5Pandora;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

// What a FRU strat does for a bot it leaves to a player, the host's own or a peer's: a player who
// presses nothing gets no limit break and no invuln, and the party follows a player who moves.
public class FruPlayerSeatTests
{
    private static readonly PlayerSeat BotHost = new(MeleeDpsA);

    [TestCase(false)]
    [TestCase(true)]
    public void APeerTanksLimitBreakIsTheirsToPress(bool botControlled)
    {
        var run = MultiplayerRun.Play(typeof(FruP5PandoraScenario), 0, 1, BotHost, [new PlayerSeat(OffTank, botControlled)],
            configure: client =>
            {
                var overrides = Overrides<FruP5PandoraScenario, FruP5PandoraStateOverrides>(client);
                overrides.Practice = FruP5Practice.PandorasBox;
                overrides.LimitBreakTank = OffTank;
            });
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Deaths.Select(d => d.Role), Is.EquivalentTo(botControlled ? [] : PerRole.All));
    }

    // Everyone's client is told of the limit break and the emptied gauge, the peer's own too.
    [Test]
    public void ABotPeersLimitBreakIsShownToEveryone()
    {
        var run = MultiplayerRun.Play(typeof(FruP5PandoraScenario), 0, 1, BotHost, [new PlayerSeat(OffTank), new PlayerSeat(CasterDps)],
            configure: client =>
            {
                var overrides = Overrides<FruP5PandoraScenario, FruP5PandoraStateOverrides>(client);
                overrides.Practice = FruP5Practice.PandorasBox;
                overrides.LimitBreakTank = OffTank;
            });
        Assert.That(run.Failure, Is.Null);
        foreach (var peer in run.Peers) Assert.That(ClientParity.Compare(run, peer), Is.Empty, peer.Name);
        Assert.That(run.Host.Fake.Timeline.Rows.Count(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x48"), Is.EqualTo(PerRole.All.Length));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void APeerMainTankInvulnsTheSlapsThemselves(bool botControlled)
    {
        var run = MultiplayerRun.Play(typeof(FruP2UsurperOfFrostScenario), 0, 1, BotHost, [new PlayerSeat(MainTank, botControlled)],
            configure: client =>
            {
                Overrides<FruP2UsurperOfFrostScenario, FruP2UsurperOfFrostStateOverrides>(client).Practice = P2Practice.QuadrupleSlap;
                client.Config.EnableTankMitigation = true;
                client.Fake.UserActions.Enabled = true;
            });
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Is.EqualTo(botControlled ? [] : new[] { (MainTank, ActionId.QuadrupleSlap) }));
    }

    // Hallowed Ray goes the way its target stands: a peer who never moves has the party come to them.
    [Test]
    public void ThePartyStacksHallowedRayOnThePeerItTargets()
    {
        const float RayGoesOff = 83.87f;
        var spots = new Dictionary<PartyRole, Vector3>();
        var run = MultiplayerRun.Play(typeof(FruP2UsurperOfFrostScenario), 0, 1, BotHost, [new PlayerSeat(CasterDps, false)], immortal: true,
            configure: client =>
            {
                Overrides<FruP2UsurperOfFrostScenario, FruP2UsurperOfFrostStateOverrides>(client).Practice = P2Practice.MirrorMirror;
                Overrides<FruP2UsurperOfFrostScenario, FruP2UsurperOfFrostStateOverrides>(client).RayTarget = CasterDps;
            },
            beforeFrame: client =>
            {
                if (!client.IsHost || spots.Count > 0 || client.Game.ActiveScenario is null || client.Game.Events.Elapsed < RayGoesOff) return;
                foreach (var role in PerRole.All) spots[role] = client.Game.World.Party.Get(role)!.Position;
            });
        Assert.That(run.Failure, Is.Null);
        Assert.That(spots, Has.Count.EqualTo(PerRole.All.Length));
        foreach (var (role, spot) in spots)
            Assert.That(Vector3.Distance(spot, spots[CasterDps]), Is.LessThan(1.5f), $"{role} away from the ray's target");
    }

    private static TOverrides Overrides<TScenario, TOverrides>(TestClient client) where TScenario : IScenario
        => (TOverrides)client.Game.Catalog.Scenarios.OfType<TScenario>().Single().SettingsOverrides!;
}
