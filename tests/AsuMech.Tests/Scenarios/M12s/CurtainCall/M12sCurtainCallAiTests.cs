using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M12s.CurtainCall;
using static AsuMech.Scenarios.M12s.M12sConstants;

namespace AsuMech.Tests;

public class M12sCurtainCallAiTests
{
    private static readonly Vector2[] NorthEdge = [new(-9f, -13.5f), new(-1.3f, -13.5f), new(6.2f, -13.5f), new(8.8f, -6.8f), new(0.4f, -5.7f)];
    private static readonly Vector2[] AroundTheNorthwestPlatform = [new(-6.3f, -3.6f), new(-6.3f, -12.3f), new(-14f, -13.5f), new(-14f, -6.3f), new(-6.7f, -6f)];

    [Test]
    public void ThePuddlesRunAlongTheNorthEdgeOrAroundTheNorthwestPlatform([Values] bool cardinal, [Values] bool dragonEast)
    {
        var trail = cardinal ? NorthEdge : AroundTheNorthwestPlatform;
        var times = M12sCurtainCallScenario.SpotlightAt.Select(t => t - 0.05f).ToArray();
        var spots = BotSpots.At<M12sCurtainCallScenario>(1, times, overrides: o =>
        {
            ((M12sCurtainCallStateOverrides)o).DragonEast = dragonEast;
            ((M12sCurtainCallStateOverrides)o).CardinalPlatforms = cardinal;
        });
        for (var wave = 0; wave < times.Length; wave++)
            foreach (var (role, spot) in spots[times[wave]])
                Assert.That(Vector2.Distance(spot, trail[wave]), Is.LessThan(2f), $"wave {wave + 1}: {role} at {spot}");
    }

    [Test]
    public void EveryFloorSideAndDebuffIsClearedWithoutAHit([Values] bool cardinal, [Values] bool dragonEast, [Values] bool rotting, [Range(1, 4)] int seed)
    {
        var damaged = new List<PartyRole>();
        var run = ScenarioRun.Execute(typeof(M12sCurtainCallScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                var overrides = (M12sCurtainCallStateOverrides)o;
                overrides.CardinalPlatforms = cardinal;
                overrides.DragonEast = dragonEast;
                overrides.PlayerRotting = rotting;
            },
            Probe = p =>
            {
                if (p.Crossed(M12sCurtainCallScenario.ChainsAt)) damaged.AddRange(PerRole.All.Where(r => p.Member(r)!.HasStatus(StatusId.DamageDown)));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(damaged, Is.Empty);
    }
}
