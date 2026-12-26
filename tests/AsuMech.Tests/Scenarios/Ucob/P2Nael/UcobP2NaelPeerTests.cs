using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Ucob.P2Nael;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class UcobP2NaelPeerTests
{
    private static readonly PlayerSeat Host = new(MeleeDpsA);

    private static readonly Action<UcobP2NaelStateOverrides>[] Settings =
    [
        o => o.Push = NaelPush.DivebombsOnly,
        o => (o.Push, o.DivebombBaits) = (NaelPush.DivebombsOnly, DivebombBaits.FixedMarkers),
        o => (o.Push, o.DivebombBaits) = (NaelPush.NoPush, DivebombBaits.ReadTheDragons),
    ];

    [Test]
    public void BotPeersPlayTheDivebombs([Range(0, 2)] int setting, [Values(0, 1)] int strat)
    {
        var peers = Enum.GetValues<PartyRole>().Where(r => r != Host.Role).Select(r => new PlayerSeat(r)).ToList();
        var run = MultiplayerRun.Play(typeof(UcobP2NaelScenario), strat, 1, Host, peers, configure: client =>
        {
            if (client.Name == "Host")
                client.Do(() => Settings[setting]((UcobP2NaelStateOverrides)client.Game.Catalog.Scenarios.OfType<UcobP2NaelScenario>().Single().SettingsOverrides));
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Deaths, Is.Empty, () => string.Join(", ", run.Deaths.Select(d => $"{d.Role}: {d.Cause} at {d.Time:F1}s")));
        Assert.That(run.HostOutcome, Is.EqualTo(SessionStatus.Succeeded));
    }
}
