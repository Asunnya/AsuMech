using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top.P6AlphaOmega;

namespace AsuMech.Tests;

// What a guest's window shows of the host's setup: the scenario and strat, for every strat of every
// multiplayer scenario, whatever the guest last picked on its own, and the settings that say who does what.
public class GuestSelectionTests
{
    private const double SettleSeconds = 2, PickSeconds = 0.2;

    [Test]
    public void AGuestSeesTheStratTheHostHasPicked()
    {
        var picks = ScenarioCatalog.Create().Scenarios.Where(s => s.SupportsMultiplayer)
            .SelectMany(s => Enumerable.Range(0, s.AiStrats.Count).Select(strat => (s.GetType(), Strat: strat))).ToList();
        var wrong = new List<string>();
        var checkedPicks = 0;
        double? endedAt = null;
        var host = new ScenarioPicker();
        var guest = new ScenarioPicker();

        var first = ScenarioCatalog.Create().Scenarios.First(s => s.SupportsMultiplayer).GetType();
        var run = MultiplayerRun.Play(first, 0, 1, new PlayerSeat(PartyRole.MeleeDpsA), [new PlayerSeat(PartyRole.CasterDps)], immortal: true,
            inputs: [(1, 0, client => client.Game.Leave())], flush: SettleSeconds + (picks.Count + 2) * PickSeconds, beforeFrame: client =>
            {
                if (client.IsHost && endedAt == null && client.Game.LastRun is { Ended: true } && !client.Multiplayer.Session.Started)
                    endedAt = client.Fake.Timeline.Clock();
                if (endedAt is not { } since || client.Fake.Timeline.Clock() - since - SettleSeconds is not (>= 0 and var into)) return;
                var pick = (int)(into / PickSeconds);
                if (pick >= picks.Count) return;
                var (type, strat) = picks[pick];
                if (client.IsHost)
                {
                    host.Select(client.Game.Catalog.Scenarios.Single(s => s.GetType() == type), persist: false);
                    host.SelectStrat(strat);
                    client.Multiplayer.PublishSelection(host.Selection);
                    return;
                }
                guest.FollowHost(client.Multiplayer.TryResolveScenario());
                guest.Reconcile(inSession: true, client.Multiplayer.Session.SelectedAi);
                if (pick < checkedPicks || into - pick * PickSeconds < PickSeconds * 0.8) return;
                checkedPicks = pick + 1;
                if (guest.Scenario?.GetType() != type || guest.SelectedAi?.Name != guest.Scenario.AiStrats[strat].Name || guest.Strat != strat)
                    wrong.Add($"{type.Name}: host picked strat {strat}, guest shows {guest.Scenario?.GetType().Name} strat {guest.Strat}");
            });

        Assert.That(run.Failure, Is.Null);
        Assert.That(checkedPicks, Is.EqualTo(picks.Count));
        Assert.That(wrong, Is.Empty);
    }

    [Test]
    public void AGuestSeesWhoseLimitBreaksGoFirstInTopP6()
    {
        var run = MultiplayerRun.Play(typeof(TopP6AlphaOmegaScenario), 0, 1, new PlayerSeat(PartyRole.MeleeDpsA), [new PlayerSeat(PartyRole.CasterDps)],
            immortal: true, inputs:
            [
                (1, 0, host =>
                {
                    var scenario = host.Game.Catalog.Scenarios.OfType<TopP6AlphaOmegaScenario>().Single();
                    ((TopP6AlphaOmegaStateOverrides)scenario.SettingsOverrides).OffTankLimitBreaksFirst = true;
                    host.Multiplayer.PublishScenarioSettings(scenario);
                }),
                (2, 0, host => host.Game.Leave()),
            ]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Peers[0].Multiplayer.Session.ScenarioSettings, Has.Some.StartsWith("Tank LB3 order: OT"));
    }
}
