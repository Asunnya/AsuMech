using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// Every timer on a player's own status bar only ever counts down to when it really ends, whichever
// of the host and the player's own presses last changed the bar.
public class PeerStatusTimerTests
{
    private const ushort HostDebuff = 2454, SecondHostDebuff = 2461, OwnBuff = 1177;
    private const float HostSeconds = 14f, OwnSeconds = 12f;
    private const double HostAt = 2, OwnAt = 3, End = 17;
    private const float Tolerance = 0.3f;
    private const PartyRole Peer = PartyRole.OffTank;

    [Test]
    public void OurOwnBuffsLeaveTheHostsTimersRunning()
    {
        var shown = Play(HostDebuff, HostAt, HostSeconds,
            (HostAt, 0, c => Seat(c).AddStatus(HostDebuff, HostSeconds)),
            (OwnAt, 1, c => Seat(c).AddStatus(OwnBuff, 20f)),
            (6, 1, c => Seat(c).AddStatus(OwnBuff, 20f)),
            (9, 1, c => Seat(c).RemoveStatus(OwnBuff)));
        AssertCountsDown(shown, HostAt, HostSeconds);
    }

    [Test]
    public void TheHostsStatusesLeaveOurOwnTimersRunning()
    {
        var shown = Play(OwnBuff, OwnAt, OwnSeconds,
            (HostAt, 0, c => Seat(c).AddStatus(HostDebuff, HostSeconds)),
            (OwnAt, 1, c => Seat(c).AddStatus(OwnBuff, OwnSeconds)),
            (7, 0, c => Seat(c).AddStatus(SecondHostDebuff, 3f)));
        AssertCountsDown(shown, OwnAt, OwnSeconds);
    }

    private static SimCharacter Seat(TestClient c) => c.Game.World.Party.Get(Peer)!;

    // The status's time left on the peer's own bar, twice a second while it lasts; null once it's gone.
    private static List<(double At, float? Left)> Play(ushort statusId, double from, float seconds,
        params (double At, int Client, Action<TestClient> Input)[] changes)
    {
        var shown = new List<(double, float?)>();
        var inputs = changes.ToList();
        for (var at = from + 0.75; at < from + seconds + 1; at += 0.5)
        {
            var now = at;
            inputs.Add((now, 1, c => shown.Add((now, c.Fake.BattleCharas.Player.StatusBar.Where(s => s.StatusId == statusId).Select(s => (float?)s.RemainingTime).FirstOrDefault()))));
        }
        var scenario = ScenarioCatalog.Create().Scenarios.First(s => s.SupportsMultiplayer).GetType();
        var run = MultiplayerRun.Play(scenario, 0, 1, new PlayerSeat(PartyRole.MainTank, BotControlled: false),
            [new PlayerSeat(Peer, BotControlled: false)], immortal: true, timeout: End, inputs: inputs.OrderBy(i => i.At).ToList());
        Assert.That(run.Failure, Is.Null.Or.Contains("the fight to end"));
        Assert.That(run.InputsLeft, Is.Zero);
        return shown;
    }

    private static void AssertCountsDown(List<(double At, float? Left)> shown, double from, float seconds) => Assert.Multiple(() =>
    {
        foreach (var (at, left) in shown)
        {
            var due = from + seconds - at;
            if (due > Tolerance) Assert.That(left, Is.EqualTo(due).Within(Tolerance), $"time left at {at:F2} s");
            else if (due < -Tolerance) Assert.That(left, Is.Null, $"gone at {at:F2} s");
        }
    });
}
