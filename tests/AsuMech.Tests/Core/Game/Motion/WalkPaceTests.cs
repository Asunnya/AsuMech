using System.Numerics;
using AsuMech.Core.Game.Motion;
using NUnit.Framework;

namespace AsuMech.Tests;

public class WalkPaceTests
{
    private const float Frame = 1f / 60f;

    [Test]
    public void InAFightAtHalfSpeedThePlayerCoversHalfTheGround()
        => Assert.That(Walk(scale: 0.5f, clientSpeed: 6f, seconds: 4f), Is.EqualTo(6.5f * 2f).Within(0.6f));

    [TestCase(6f, 6.5f)]
    [TestCase(7.8f, 8.3f)]
    public void AtFullSpeedTheClientIsLeftAlone(float clientSpeed, float walkSpeed)
        => Assert.That(Walk(1f, clientSpeed, 4f, walkSpeed), Is.EqualTo(clientSpeed * 4f).Within(0.01f));

    [Test]
    public void APlayerSlidingIsNotPulledBack()
    {
        var pace = new WalkPace();
        pace.Walking(Vector3.Zero, 6.5f);
        Assert.That(pace.Settle(new Vector3(20f * Frame, 0f, 0f), Frame * 0.5f, 0.5f), Is.Null);
    }

    private static float Walk(float scale, float clientSpeed, float seconds, float walkSpeed = 6.5f)
    {
        var pace = new WalkPace();
        var at = Vector3.Zero;
        for (var frame = 0; frame < seconds * 60f; frame++)
        {
            pace.Walking(at, walkSpeed);
            at.X += clientSpeed * Frame;
            at = pace.Settle(at, Frame * scale, scale) ?? at;
        }
        return at.X;
    }
}
