using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Multiplayer;

namespace AsuMech.Tests;

public class LivePlanTests
{
    private static IAiMove EveryoneTo(float x) => AiMove.All(new Vector2(x, 0f));

    [Test]
    public void TheHostSendsEachDecisionOnce()
    {
        var plan = LivePlan.Own();
        Assert.That(plan.Decide(3f, () => EveryoneTo(5f))[2], Is.EqualTo(new Vector2(5f, 0f)));
        plan.Decide(4f, () => AiMove.Create(new Vector2?[8]).NaturalOrder());
        var steps = plan.TakeUpdate()!.Steps;
        Assert.That(steps.Select(s => s.At), Is.EqualTo(new[] { 3f }), "a step that moves nobody isn't sent");
        Assert.That(steps[0].X, Is.All.EqualTo(5f));
        Assert.That(plan.TakeUpdate(), Is.Null);
    }

    [Test]
    public void APeerNeverDecidesForItself()
    {
        var plan = LivePlan.FromHost();
        var move = plan.Decide(3f, () => throw new InvalidOperationException("decided"));
        Assert.That(Enumerable.Range(0, 8).Select(i => move[i]), Is.All.Null);
        Assert.That(plan.TakeUpdate(), Is.Null);
    }

    // Garbage from the network schedules nothing; the world is never reached.
    [Test]
    public void AMalformedStepIsDropped()
    {
        var eight = new float?[8];
        var plan = LivePlan.FromHost();
        Assert.DoesNotThrow(() => plan.Apply(new LivePlanUpdateMessage(null!), null!, 0f));
        Assert.DoesNotThrow(() => plan.Apply(new LivePlanUpdateMessage([null!, new(1f, null!, eight), new(1f, eight, new float?[3]), new(float.NaN, eight, eight)]), null!, 0f));
    }
}
