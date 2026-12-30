using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.P1LivingLiquid;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TeaP1LivingLiquidKrAiTests
{
    private static Dictionary<PartyRole, Vector2> SpotsAt(float time)
        => TeaKrStratTests.SpotsAt<TeaP1LivingLiquidScenario, TeaP1LivingLiquidStateOverrides>(time, 12);

    [Test]
    public void TheOffTankTakesTheLastHandAcrossToSix()
    {
        var (before, after) = (SpotsAt(113f), SpotsAt(115f));
        Assert.That(Vector2.Distance(before[OffTank], after[OffTank]), Is.GreaterThan(5f));
    }

    [Test]
    public void AnOffTankWalkingIntoThePartyKillsSomeone()
    {
        var run = ScenarioRun.Execute(typeof(TeaP1LivingLiquidScenario), TeaKrStratTests.StratOf(typeof(TeaP1LivingLiquidScenario)), 12, new ScenarioRunOptions
        {
            PlayerRole = OffTank, WriteArtifactsOnFailure = false, Takeovers = [new Takeover(20f, Vector2.Zero)],
        });
        Assert.That(run.Deaths, Is.Not.Empty);
    }
}
