using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Top.P3HelloWorld;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P3HelloWorld;

public class TopP3HelloWorldKrTests
{
    private const float FirstResolve = 32.12f;
    private static readonly int Kr = TopKrTests.StratOf<TopP3HelloWorldScenario>();
    private static readonly PartyRole[] FirstRemotes = [MainTank, RegenHealer];

    private static void Deal(TopP3HelloWorldStateOverrides o)
    {
        foreach (var role in FirstRemotes) o.Role[role] = HelloWorldRole.Remote;
    }

    // The blue tethers take their rot and step in toward Omega, not out to the wall as NA does.
    [Test]
    public void BlueTethersStepInOnceTheyHoldTheRot([Values(1, 2, 3)] int seed)
    {
        var at = FirstResolve + 5.5f;
        var spots = BotSpots.At<TopP3HelloWorldScenario>(seed, [at], Kr, o => Deal((TopP3HelloWorldStateOverrides)o))[at];
        foreach (var role in FirstRemotes)
            Assert.That(spots[role].Length(), Is.EqualTo(6.9f).Within(1f), $"{role}");
    }

    [Test]
    public void SteppingInBeforeTakingTheRotWipes()
        => Negative<TopP3HelloWorldScenario>(MainTank, Kr)
            .Seed(1)
            .Overrides<TopP3HelloWorldStateOverrides>(Deal)
            .TeleportAt(FirstResolve + 0.1f, to: new(0f, 1f))
            .ShouldKillSomeone(TheEnvironment);
}
