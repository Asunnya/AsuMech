using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top.P3HelloWorld;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TopP3HelloWorldAiTests
{
    private const int NaStrat = 0;
    private const float LastResolve = 95.34f;

    // First-patch roles; three patches on, the locals hold the stacks and the stacks the blue tether.
    private static readonly PartyRole[] LastStacks = [OffTank, MeleeDpsA];
    private static readonly PartyRole[] LastRemotes = [MainTank, RegenHealer];

    // The two still holding a rot leave their towers for the wall, clear of the remotes at 8m.
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(574)]
    public void OnTheLastRoundNaStacksWalkTheirRotOutToTheWall(int seed)
    {
        var towers = new Dictionary<PartyRole, Vector2>();
        var looked = false;
        var run = ScenarioRun.Execute(typeof(TopP3HelloWorldScenario), NaStrat, seed, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var roles = ((TopP3HelloWorldStateOverrides)o).Role;
                foreach (var role in LastStacks) roles[role] = HelloWorldRole.Local;
                foreach (var role in LastRemotes) roles[role] = HelloWorldRole.Stack;
            },
            Probe = p =>
            {
                Vector2 At(PartyRole role) => new(p.Member(role)!.Position.X, p.Member(role)!.Position.Z);
                if (p.Crossed(LastResolve - 0.2f))
                    foreach (var role in PerRole.All) towers[role] = At(role);
                if (!p.Crossed(LastResolve + 5.5f)) return;
                looked = true;
                var others = PerRole.All.Except(LastStacks).ToList();
                foreach (var stack in LastStacks)
                {
                    Assert.That(At(stack).Length(), Is.EqualTo(14.5f).Within(0.6f), $"{stack}");
                    Assert.That(Vector2.Distance(At(stack), towers[stack]), Is.GreaterThan(2f), $"{stack}");
                    Assert.That(others.Min(other => Vector2.Distance(At(stack), At(other))), Is.GreaterThan(6.5f), $"{stack}");
                }
                foreach (var remote in LastRemotes)
                    Assert.That(At(remote).Length(), Is.EqualTo(8f).Within(0.6f), $"{remote}");
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(looked, Is.True);
    }
}
