using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Dsr.P1Knights;
using AsuMech.Scenarios.Dsr.P4Rewind;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class DsrP4RewindAiTests
{
    // P1's prison opens its first Brightwing at 128.16.
    private const float SincePhaseOne = 128.16f - 19.81f;

    // Each strat plays the prison as it does in P1: same baits, same puddles.
    [Test]
    public void ThePrisonIsPlayedAsInPhaseOne([Range(0, 3)] int strat)
    {
        float[] times = [.. DsrP4RewindScenario.BrightwingBaits, .. DsrP4RewindScenario.BrightwingBaits.Select(b => b + 5.4f)];
        var here = BotSpots.At<DsrP4RewindScenario>(1, times, strat);
        var there = BotSpots.At<DsrP1KnightsScenario>(1, times.Select(t => t + SincePhaseOne).ToArray(), strat);
        foreach (var (time, spots) in here)
        {
            var before = there.MinBy(kv => MathF.Abs(kv.Key - time - SincePhaseOne)).Value;
            foreach (var role in Enum.GetValues<PartyRole>())
                Assert.That(Vector2.Distance(spots[role], before[role]), Is.LessThan(0.8f), $"{role} at {time}");
        }
    }

    [Test]
    public void EveryoneIsOnTheSpearThenReadyForDarkThordan([Range(0, 3)] int strat)
    {
        var spots = BotSpots.At<DsrP4RewindScenario>(2, [46f, 63f], strat);
        Assert.Multiple(() =>
        {
            foreach (var (role, at) in spots[46f]) Assert.That(Vector2.Distance(at, new Vector2(1f, 0f)), Is.LessThan(3.2f), $"{role} on the spear");
            foreach (var (role, at) in spots[63f]) Assert.That(at.Y, role == MainTank ? Is.GreaterThan(3f) : Is.LessThan(-3f), $"{role} for dark Thordan");
        });
    }
}
