using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Umad.P3BlackHole;

namespace AsuMech.Tests;

// A run that ends with everyone still in the zone leaves the players walking it: each client keeps
// showing the others as they walk, through a wiped run's freeze or a cleared one, the host's Stop
// and the wait after it, and on into the next start, where their copies already stand where they
// do. The players are debug bots on their own clients for the fight, then walk a ring round the
// arena's centre from a second after it ends. What a client shows is drawn from the packets its
// game was sent, as MotionCheck draws it.
public class PlayersBetweenRunsTests
{
    public enum RunEnd { Stop, Clear, Wipe }

    private static readonly PlayerSeat Host = new(PartyRole.MeleeDpsA);
    private static readonly PlayerSeat[] Peers = [new(PartyRole.MainTank), new(PartyRole.CasterDps)];
    private static readonly PartyRole[] Players = [Host.Role, .. Peers.Select(p => p.Role)];
    private const PartyRole Bot = PartyRole.RegenHealer;

    // The Stop, or the bot's death, this far into the first run.
    private const float EndAt = 20f;
    // The second run is stopped this far in, once its start is behind it.
    private const float SecondRunSeconds = 8f;
    private const double Between = 6;

    private const double WalkAfter = 1;
    private const float Ring = 8f;
    private const float WalkSpeed = 5f;

    // A perfect link: a frame's poses and the copy's own walk toward them.
    private const float MaxLag = 2.5f;
    private const float MaxSpeed = 2 * WalkSpeed;
    // Long enough that a copy left standing would be far behind.
    private const double MinWalk = 3;

    [TestCase(RunEnd.Stop)]
    [TestCase(RunEnd.Clear)]
    [TestCase(RunEnd.Wipe)]
    public void EveryClientShowsTheOtherPlayersWalkingUntilTheNextRun(RunEnd end)
    {
        var pulls = new Pulls(end);
        var run = MultiplayerRun.Play(typeof(UmadP3BlackHoleScenario), 0, 1, Host, Peers, runs: 2, between: Between,
            configure: client => client.Fake.UserActions.Enabled = true, beforeFrame: pulls.BeforeFrame);
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Fights, Has.Count.EqualTo(2));
        Assert.That(pulls.Outcome, Is.EqualTo(end switch
        {
            RunEnd.Stop => (SessionStatus?)null,
            RunEnd.Clear => SessionStatus.Succeeded,
            _ => SessionStatus.Frozen,
        }), "how the first run ended");

        var from = pulls.EndedAt!.Value + WalkAfter;
        var nextStart = run.Fights[1].StartedAt;
        var until = nextStart + SecondRunSeconds - 1;
        TestContext.Out.WriteLine($"Walked from {from - run.Fights[0].StartedAt:F1}s into the first run; the next one started {nextStart - from:F1}s later.");

        var problems = new List<string>();
        foreach (var viewer in run.Peers.Prepend(run.Host))
        foreach (var seat in Players.Where(s => s != viewer.Seat))
        {
            var owner = pulls.Owners[seat];
            var walked = Vector3.Distance(PositionAt(owner, from), PositionAt(owner, nextStart));
            if (walked < MinWalk) problems.Add($"{seat} never walked ({walked:F1} y from where they stood)");
            var who = $"{viewer.Name}'s copy of {seat}";
            var drawn = MotionCheck.DrawnCopy(viewer, seat, pulls.Frames[viewer.Name]).Where(d => d.At >= from && d.At <= until).ToList();
            var (lag, lagAt) = drawn.Select(d => (Vector3.Distance(d.Position, PositionAt(owner, d.At)), d.At)).Max();
            var (speed, speedAt) = drawn.Zip(drawn.Skip(1), (a, b) => (Vector3.Distance(a.Position, b.Position) / (float)(b.At - a.At), b.At)).Max();
            TestContext.Out.WriteLine($"{who}: up to {lag:F2} y behind them (at {Since(lagAt)}), up to {speed:F1} y/s (at {Since(speedAt)})");
            if (lag > MaxLag) problems.Add($"{who} was {lag:F1} y from them at {Since(lagAt)}");
            if (speed > MaxSpeed) problems.Add($"{who} rushed at {speed:F1} y/s at {Since(speedAt)}");
            foreach (var at in MotionCheck.Snaps(viewer, seat).Where(at => at >= from && at <= until))
                problems.Add($"{who} snapped at {Since(at)}");
        }
        Assert.That(problems, Is.Empty, string.Join(Environment.NewLine, problems.Take(20)));

        string Since(double at) => at < nextStart ? $"{at - from:F2}s into the walk" : $"{at - nextStart:F2}s into the next run";
    }

    // Drives the host's runs and each player's walk, and records where each player is.
    private sealed class Pulls(RunEnd end)
    {
        private bool inRun, ended, secondStopped;
        private int runs;

        public double? EndedAt { get; private set; }
        public SessionStatus? Outcome { get; private set; }
        public Dictionary<string, List<double>> Frames { get; } = new();
        public Dictionary<PartyRole, List<(double At, Vector3 Position)>> Owners { get; } = new();
        private readonly Dictionary<string, double> lastFrame = new();

        public void BeforeFrame(TestClient client)
        {
            var at = (double)client.Fake.Timeline.Clock();
            if (client.IsHost) Direct(client.Game, at);
            Track(client, at);
            if (EndedAt is { } endedAt && at >= endedAt + WalkAfter && client.Game.World.Party.Player.IsAlive()) Walk(client);
        }

        private void Direct(Game game, double at)
        {
            if (game.ActiveScenario != null && !inRun)
            {
                inRun = true;
                runs++;
            }
            if (inRun && runs == 1)
            {
                if (!ended && game.Events.Elapsed >= EndAt)
                {
                    ended = true;
                    if (end == RunEnd.Stop) game.Reset();
                    else if (end == RunEnd.Wipe) game.World.Party.Get(Bot)!.Die(SimCharacterDeathExtensions.Environment, "walked into the wall");
                }
                if (EndedAt == null && (game.ActiveScenario == null || game.Status >= SessionStatus.Frozen))
                {
                    EndedAt = at;
                    Outcome = game.ActiveScenario != null ? game.Status : null;
                }
            }
            if (inRun && runs == 2 && !secondStopped && game.Events.Elapsed >= SecondRunSeconds)
            {
                secondStopped = true;
                game.Reset();
            }
            if (game.ActiveScenario == null) inRun = false;
        }

        // A frame starts where the last one left the player: that one's frame drew it.
        private void Track(TestClient client, double at)
        {
            Add(Frames, client.Name).Add(at);
            if (lastFrame.TryGetValue(client.Name, out var drawnAt))
                Add(Owners, client.Seat).Add((drawnAt, client.Fake.BattleCharas.Player.Position));
            lastFrame[client.Name] = at;
        }

        // Round the arena's centre, onto the ring from wherever the run left them.
        private static void Walk(TestClient client)
        {
            var local = client.Game.World.Coordinates.ToLocal(client.Fake.BattleCharas.Player.Position);
            var radial = new Vector2(local.X, local.Z);
            var distance = radial.Length();
            if (distance < 0.5f)
            {
                client.Fake.PlayerInput.Steer(new Vector2(1f, 0f), WalkSpeed);
                return;
            }
            var outward = radial / distance;
            var along = new Vector2(outward.Y, -outward.X);
            client.Fake.PlayerInput.Steer(along + outward * Math.Clamp((Ring - distance) * 0.5f, -1f, 1f), WalkSpeed);
        }

        private static List<T> Add<TKey, T>(Dictionary<TKey, List<T>> into, TKey key) where TKey : notnull
        {
            if (!into.TryGetValue(key, out var list)) into[key] = list = [];
            return list;
        }
    }

    private static Vector3 PositionAt(List<(double At, Vector3 Position)> path, double at)
    {
        var i = path.FindLastIndex(p => p.At <= at);
        if (i < 0) return path[0].Position;
        if (i == path.Count - 1) return path[i].Position;
        var (a, b) = (path[i], path[i + 1]);
        return Vector3.Lerp(a.Position, b.Position, (float)((at - a.At) / (b.At - a.At)));
    }
}
