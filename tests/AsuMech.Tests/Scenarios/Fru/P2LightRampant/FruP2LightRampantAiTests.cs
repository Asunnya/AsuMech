using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2LightRampant;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

// The NA bots run from the middle straight to their conga spots: out of the Usurper's hitbox as she
// starts Light Rampant, never back in on the way, and clear of it as the chains land.
public class FruP2LightRampantAiTests
{
    // She has just jumped to the middle, onto the party.
    private const float CastStartsAt = 3f;
    private const float ChainsLandAt = 8.75f;
    private const float Settled = 0.5f;
    private const float StandingStill = 0.01f;
    private const float Teleport = 0.5f;

    private static readonly int Conga = new FruP2LightRampantScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai.Name == FruP2LightRampantAi.Layout.Conga.Name)
        .index;

    [Test]
    public void EveryBotsFirstStopIsItsSpot([Range(1, 8)] int seed)
    {
        var frames = RunUntilTheChains(seed);
        Assert.Multiple(() =>
        {
            foreach (var role in frames[^1].Bots.Keys)
            {
                var spot = frames[^1].Bots[role];
                var stop = FirstStopAfterMoving(frames, role);
                Assert.That(stop, Is.Not.Null, $"{role} never moves");
                Assert.That(Vector2.Distance(stop!.Value.At, spot), Is.LessThan(Settled),
                    $"{role} first stops at {stop.Value.At} ({stop.Value.Time:F2}s), its spot is {spot}");
            }
        });
    }

    [Test]
    public void ABotOutOfTheUsurpersHitboxStaysOut([Range(1, 8)] int seed)
    {
        var frames = RunUntilTheChains(seed).Where(f => f.Time >= CastStartsAt).ToList();
        Assert.Multiple(() =>
        {
            foreach (var role in frames[^1].Bots.Keys)
            {
                Assert.That(Inside(frames[^1], role), Is.False, $"{role} waits for the chains inside");
                Assert.That(frames.SkipWhile(f => Inside(f, role)).Where(f => Inside(f, role)).Select(f => f.Time), Is.Empty, $"{role} back inside");
            }
        });
    }

    private sealed record Frame(float Time, Dictionary<PartyRole, Vector2> Bots, Vector2? Boss, float BossHitbox);

    // Where a bot first stands still once it has started moving; a one-frame jump is a teleport, not a move.
    private static (float Time, Vector2 At)? FirstStopAfterMoving(List<Frame> frames, PartyRole role)
    {
        var moving = false;
        for (var i = 1; i < frames.Count; i++)
        {
            var step = Vector2.Distance(frames[i].Bots[role], frames[i - 1].Bots[role]);
            if (step >= Teleport) moving = false;
            else if (step >= StandingStill) moving = true;
            else if (moving) return (frames[i].Time, frames[i].Bots[role]);
        }
        return null;
    }

    // The player's own seat starts at the duty entrance, not among the bots; each seed seats the
    // player in a different role so every role is checked as a bot.
    private static List<Frame> RunUntilTheChains(int seed)
    {
        var player = PerRole.All[seed % PerRole.All.Length];
        var frames = new List<Frame>();
        var run = ScenarioRun.Execute(typeof(FruP2LightRampantScenario), Conga, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = ChainsLandAt,
            Probe = p =>
            {
                if (p.Time >= ChainsLandAt) return;
                var boss = p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.UsurperP2);
                frames.Add(new Frame(p.Time, PerRole.All.Where(r => r != player).ToDictionary(r => r, r => Flat(p.Member(r)!.Position)),
                    boss is null ? null : Flat(boss.Position), boss?.HitboxRadius ?? 0f));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return frames;
    }

    private static bool Inside(Frame frame, PartyRole role) => Vector2.Distance(frame.Bots[role], frame.Boss!.Value) < frame.BossHitbox;

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
