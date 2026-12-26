using System.Numerics;
using AsuMech.Core.Game.Geometry;
using AsuMech.Core.Game.Motion;
using NUnit.Framework;

namespace AsuMech.Tests;

// A strat turns its party for a gaze with a short step, so a walk has to end facing the way it went.
public class NavigatorArrivalTests
{
    [TestCase(1f, TestName = "A bot that lands on the spot faces the way it went")]
    [TestCase(1.9f, TestName = "The player's client walking them past the spot doesn't turn them round")]
    public void AWalkEndsFacingTheWayItWent(float overrun)
    {
        var walker = new Walker(overrun);
        var navigator = new Navigator(walker);
        navigator.MoveTo(new Vector3(0f, 0f, 0.6f), 6.5f, null);
        for (var i = 0; i < 60 && navigator.IsMoving; i++) navigator.Tick(1f / 120f, held: false);
        Assert.That((navigator.IsMoving, MathF.Abs(walker.Rotation) < 0.01f), Is.EqualTo((false, true)), $"rotation {walker.Rotation:F2}");
    }

    private sealed class Walker(float overrun) : INavigated
    {
        public Vector3 Position { get; private set; }
        public float Rotation { get; private set; } = 2f;
        public ObstacleField Obstacles => ObstacleField.Empty;
        public NavPlanner? Planner => null;
        public float HitboxRadius => 0.5f;
        public bool TurnsAlongPath => false;
        public void Turn(float rotation) => Rotation = rotation;
        public void Halt() { }

        public void Step(Vector3 next, Vector3 glide, float speed, bool arrived)
        {
            if (!arrived) Position += (next - Position) * overrun;
        }
    }
}
