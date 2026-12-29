using System.Linq;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Dsr.P6DoubleDragons;

namespace AsuMech.Tests.Core.Game.Party;

public class BotModelsTests
{
    [Test]
    public void HidingTheBotsLeavesThePlayerAndComesBackWhenTurnedOff()
    {
        var models = new BotModels();
        var (hiddenFrames, shownFrames, wrong) = (0, 0, 0);
        ScenarioRun.Execute(typeof(DsrP6DoubleDragonsScenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = 5f,
            Probe = p =>
            {
                var party = p.World.Party;
                var hide = p.Time < 3f;
                models.Tick(party, hide);
                var bots = party.ActiveMembers().OfType<SimPartyNpc>().ToList();
                if (bots.Count == 0) return;
                if (hide) hiddenFrames++;
                else shownFrames++;
                if (bots.Any(b => b.Proxy!.IsDrawObjectVisible == hide) || !party.Player!.Proxy!.IsDrawObjectVisible) wrong++;
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(hiddenFrames, Is.GreaterThan(0));
            Assert.That(shownFrames, Is.GreaterThan(0));
            Assert.That(wrong, Is.Zero);
        });
    }
}
