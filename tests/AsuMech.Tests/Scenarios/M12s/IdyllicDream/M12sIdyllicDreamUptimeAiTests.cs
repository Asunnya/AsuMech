using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M12s.IdyllicDream;
using static AsuMech.Core.Game.Party.PartyRole;
using Scenario = AsuMech.Scenarios.M12s.IdyllicDream.M12sIdyllicDreamScenario;

namespace AsuMech.Tests;

// The Uptime strat: the N/NE/S/SW clones' group defames north-east and stacks east (2), the others
// defame north-west and stack west (4); whoever isn't defaming waits south.
public class M12sIdyllicDreamUptimeAiTests
{
    private const int SouthClone = 4;
    private const int NorthWestClone = 7;

    private static readonly int Uptime = new Scenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai.Name == "Uptime")
        .index;

    [TestCase(MainTank, SouthClone, true, 0)]
    [TestCase(CasterDps, NorthWestClone, false, 3)]
    public void YourGroupPicksTheDefamationCornerAndTheStackSide(PartyRole role, int clone, bool east, int defaSlot)
    {
        var stackSlot = defaSlot ^ 1;
        var atDefa = new Dictionary<PartyRole, Vector3>();
        var atStack = new Dictionary<PartyRole, Vector3>();
        var run = ScenarioRun.Execute(typeof(Scenario), Uptime, seed: 3, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = role,
            Overrides = o =>
            {
                var overrides = (M12sIdyllicDreamStateOverrides)o;
                overrides.PlayerCloneDirection = clone;
                overrides.CardinalBossClonesDefa = defaSlot % 2 == 0;
            },
            Probe = p =>
            {
                if (p.Crossed(Scenario.SlotAt[defaSlot] + Scenario.DefaHitDelay - 0.05f)) Capture(p, atDefa);
                if (p.Crossed(Scenario.SlotAt[stackSlot])) Capture(p, atStack);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);

        var side = east ? 1f : -1f;
        var defa = atDefa[role];
        var stack = atStack[role];
        Assert.Multiple(() =>
        {
            Assert.That(defa.X * side, Is.GreaterThan(10f), $"defamation at ({defa.X:F1}, {defa.Z:F1})");
            Assert.That(defa.Z, Is.LessThan(-10f), $"defamation at ({defa.X:F1}, {defa.Z:F1})");
            Assert.That(stack.X * side, Is.GreaterThan(6f), $"stack at ({stack.X:F1}, {stack.Z:F1})");
            Assert.That(MathF.Abs(stack.Z), Is.LessThan(2f), $"stack at ({stack.X:F1}, {stack.Z:F1})");
        });
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(5)]
    public void TwoDefameInTheNorthCornersWhileTheRestWaitSouth(int seed)
    {
        var atDefa = new List<Dictionary<PartyRole, Vector3>>();
        var run = ScenarioRun.Execute(typeof(Scenario), Uptime, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => ((M12sIdyllicDreamStateOverrides)o).CardinalBossClonesDefa = true,
            Probe = p =>
            {
                foreach (var slot in new[] { 0, 2 })
                    if (p.Crossed(Scenario.SlotAt[slot] + Scenario.DefaHitDelay - 0.05f))
                    {
                        var positions = new Dictionary<PartyRole, Vector3>();
                        Capture(p, positions);
                        atDefa.Add(positions);
                    }
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(atDefa, Has.Count.EqualTo(2));

        foreach (var positions in atDefa)
        {
            var spots = positions.Values.ToList();
            Assert.Multiple(() =>
            {
                Assert.That(spots.Count(p => p.X > 10f && p.Z < -10f), Is.EqualTo(1), "one defamation north-east");
                Assert.That(spots.Count(p => p.X < -10f && p.Z < -10f), Is.EqualTo(1), "one defamation north-west");
                Assert.That(spots.Count(p => p.Z > 6f), Is.EqualTo(6), "everyone else south");
            });
        }
    }

    private static void Capture(ScenarioProbe probe, Dictionary<PartyRole, Vector3> into)
    {
        foreach (var role in PerRole.All)
            if (probe.Member(role) is { } member)
                into[role] = member.Position;
    }
}
