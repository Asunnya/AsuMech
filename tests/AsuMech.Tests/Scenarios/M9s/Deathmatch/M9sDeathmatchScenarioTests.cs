using System.Numerics;
using AsuMech.Scenarios;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Tests.NegativeRun;
using Scenario = AsuMech.Scenarios.M9s.Deathmatch.M9sDeathmatchScenario;

namespace AsuMech.Tests;

public class M9sDeathmatchScenarioTests
{
    // The towers' helpers must still stand when the soak is checked, 5s after they appear.
    [Test]
    public void ATowerLeftWithThreeWipesTheParty()
        => Negative<Scenario>(MainTank)
            .TeleportAt(7f, to: new Vector2(0f, 0f))
            .ShouldKill(TheEnvironment, PerRole.All);

    // Spent helpers leave, so the client keeps room for leftovers and multiplayer puppets.
    [Test]
    public void TheDeathmatchLeavesRoomInTheClientsCharacterTable()
    {
        var peak = 0;
        var run = ScenarioRun.Execute(typeof(Scenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Finished = fake => peak = fake.BattleCharas.Peak + 1,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(peak, Is.LessThan(70));
    }
}
