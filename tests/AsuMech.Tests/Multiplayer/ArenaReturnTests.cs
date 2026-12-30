using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// A guest who ends a run outside the arena, as its wall killed them, starts the next one inside it:
// every multiplayer scenario with a wall.
public class ArenaReturnTests
{
    private static readonly PlayerSeat Host = new(PartyRole.MeleeDpsA);
    private static readonly PlayerSeat Guest = new(PartyRole.CasterDps, BotControlled: false);
    private const double WalksOutAt = 1, ResetAt = 1.5, LookAt = 0.5;

    private static IEnumerable<TestCaseData> Fights() =>
        ScenarioCatalog.Create().Scenarios.Where(s => s.SupportsMultiplayer).Select(s => new TestCaseData(s.GetType()).SetArgDisplayNames(s.FullName()));

    [TestCaseSource(nameof(Fights))]
    public void AGuestWhoEndedARunOutsideTheArenaStartsTheNextInsideIt(Type scenarioType)
    {
        Vector3? outside = null, start = null;
        var alive = false;
        var runs = 0;
        var inRun = false;
        var run = MultiplayerRun.Play(scenarioType, 0, 1, Host, [Guest], runs: 2, timeout: 30, inputs:
        [
            (WalksOutAt, 0, host => outside = host.Game.World.ArenaShape is { } wall
                ? Enumerable.Range(1, 100).Select(y => new Vector3(0f, 0f, y)).First(at => wall.IsOutside(at)) + new Vector3(0f, 0f, 2f)
                : null),
            (WalksOutAt + 0.1, 1, guest =>
            {
                if (outside is { } at) guest.Game.World.Party.Player!.SetPosition(at);
            }),
            (ResetAt, 0, host => host.Game.Reset()),
        ], beforeFrame: client =>
        {
            if (client.IsHost) return;
            var now = client.Game.ActiveScenario != null;
            if (now && !inRun) runs++;
            inRun = now;
            if (runs != 2 || start != null || client.Game.Events.Elapsed < LookAt) return;
            start = client.Game.World.Party.Player!.Position;
            alive = client.Game.World.Party.Player!.IsAlive();
            client.Multiplayer.LeaveSession();
        });
        if (outside is not { } at)
        {
            Assert.Ignore("no wall this early in the fight");
            return;
        }
        Assert.That(start, Is.Not.Null, () => $"the next run never came: {run.Failure}");
        Assert.Multiple(() =>
        {
            Assert.That(new Vector2(start!.Value.X, start.Value.Z).Length(), Is.LessThan(at.Z - 2f), "how far from the middle the next run found them");
            Assert.That(alive, Is.True, "alive once the next run is under way");
        });
    }
}
