using System.Globalization;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// An actor's id goes to a later one once it has left. A guest back from a break gets everything it
// missed at once, so it can be told of both before its game has loaded the first. Whoever has the
// id now, and stays, has to be on the guest's screen. Every multiplayer fight, the guest's link down
// across the change of hands that shows the longest.
public class ReusedActorIdTests
{
    private const PartyRole HostSeat = PartyRole.MeleeDpsA, GuestSeat = PartyRole.MainTank;
    // Too long for the first reconnect attempt: back at the second, 6 s after it went.
    private const double Outage = 4, Down = 6.1;
    private const double CaughtUp = 2;
    private const double RowRounding = 0.001;

    private static IEnumerable<TestCaseData> Cases() =>
        ScenarioCatalog.Create().Scenarios.Where(s => s.SupportsMultiplayer)
            .Select(s => new TestCaseData(s.GetType()).SetArgDisplayNames(s.FullName()));

    [TestCaseSource(nameof(Cases))]
    public void AGuestBackFromABreakSeesWhoeverHasTheIdNow(Type scenarioType)
    {
        var unbroken = Play(scenarioType, null);
        var changes = Visits(unbroken.Host, unbroken.EndedAt).GroupBy(v => v.Actor)
            .SelectMany(visits => visits.Zip(visits.Skip(1), (gone, now) => (Gone: gone, Now: now)))
            .Where(c => c.Now.Came - c.Gone.Came < Down - 0.5 && c.Now.Left > c.Gone.Came + Down + CaughtUp)
            .ToList();
        if (changes.Count == 0) Assert.Ignore("no id changes hands fast enough to one that stays");
        var (gone, now) = changes.MaxBy(c => c.Now.Left - c.Now.Came);

        var run = Play(scenarioType, gone.Came - 0.2);

        var shown = Visits(run.Host, run.EndedAt).Where(v => v.Actor == now.Actor).MinBy(v => Math.Abs(v.Came - now.Came));
        var seen = Visits(run.Peers[0], run.EndedAt).LastOrDefault(v => v.Actor == now.Actor && v.Came < shown.Left);
        Assert.That(seen.Actor != null && seen.Left > shown.Left - CaughtUp, Is.True,
            $"{now.Actor}, on the host's screen from {shown.Came - run.StartedAt:F1}s to {shown.Left - run.StartedAt:F1}s, stayed on the guest's");
    }

    private static MultiplayerRun Play(Type scenarioType, double? breakAt)
    {
        var run = MultiplayerRun.Play(scenarioType, 0, 1, new PlayerSeat(HostSeat), [new PlayerSeat(GuestSeat)], immortal: true,
            interrupt: relay =>
            {
                if (breakAt is { } at) relay.Schedule(1, at, new LinkDrops(Outage));
            });
        Assert.That(run.Failure, Is.Null);
        return run;
    }

    // Each stay of a spawned character on the client's screen, in order.
    private static List<(string Actor, double Came, double Left)> Visits(TestClient client, double end)
    {
        var visits = new List<(string Actor, double Came, double Left)>();
        var here = new Dictionary<string, (string Actor, double Came)>();
        foreach (var row in client.Fake.Timeline.Rows.Where(r => r["kind"] is "spawn" or "despawn"))
        {
            var (id, at) = (row["actor"], double.Parse(row["t"], CultureInfo.InvariantCulture));
            if (at > end) break;
            if (here.Remove(id, out var visit)) visits.Add((visit.Actor, visit.Came, at));
            if (row["kind"] == "spawn") here[id] = (client.NameAt(uint.Parse(id, NumberStyles.HexNumber), at + RowRounding), at);
        }
        visits.AddRange(here.Values.Select(v => (v.Actor, v.Came, end)));
        return visits.OrderBy(v => v.Came).ToList();
    }
}
