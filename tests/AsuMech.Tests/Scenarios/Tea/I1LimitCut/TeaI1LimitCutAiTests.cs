using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.I1LimitCut;

namespace AsuMech.Tests;

public class TeaI1LimitCutAiTests
{
    private const int Tuufless1211 = 1;
    private static readonly float[] HitAt = [12.64f, 14.14f, 17.31f, 18.80f, 21.95f, 23.42f, 26.58f, 28.05f];

    // Each pair resolves at the wall while everyone else waits inside, a wave behind the blasts; 7 and 8
    // already take their wall spots while 5 and 6 resolve.
    [Test]
    public void Tuufless1211TakesEachPairToTheWallAndTheRestWaitInside([Values(0, 1, 2, 3)] int axis, [Values(0, 1, 2, 3)] int pair)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        TeaI1LimitCutState? state = null;
        var run = ScenarioRun.Execute(typeof(TeaI1LimitCutScenario), Tuufless1211, 7 + axis, new ScenarioRunOptions
        {
            StopAt = HitAt[2 * pair + 1] + 0.5f,
            Overrides = o => ((TeaI1LimitCutStateOverrides)o).FirstBlasterAxis = axis,
            Probe = p =>
            {
                state ??= p.Game.Catalog.Scenarios.OfType<TeaI1LimitCutScenario>().Single().LastState;
                if (!p.Crossed(HitAt[2 * pair] - 0.1f)) return;
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString);
        var odd = state!.Numbers[2 * pair];
        var even = state.Numbers[2 * pair + 1];
        Assert.Multiple(() =>
        {
            Assert.That(at[odd].Length(), Is.GreaterThan(16f), "odd at the wall");
            Assert.That(at[even].Length(), Is.GreaterThan(16f), "even at the wall");
            var clockwise = at[even].X * at[odd].Y - at[even].Y * at[odd].X;
            Assert.That(clockwise, Is.GreaterThan(0f), "the odd stands clockwise of the even");
            var waiting = Enum.GetValues<PartyRole>().Where(r => r != odd && r != even && (pair != 2 || state.NumberOf(r) < 7));
            foreach (var role in waiting)
                Assert.That(at[role].Length(), Is.LessThan(16f), $"{role} waits inside");
        });
    }
}
