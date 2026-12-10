using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2LightRampant;

namespace AsuMech.Tests;

public class FruP2LightRampantStateTests
{
    [TestCase(HammerBaiters.TwoDps, 2, 0)]
    [TestCase(HammerBaiters.TwoSupports, 0, 2)]
    [TestCase(HammerBaiters.OneOfEach, 1, 1)]
    public void TheHammerBaitersAreThePickedRoles(HammerBaiters baiters, int dps, int supports)
    {
        foreach (var player in PerRole.All)
        for (var seed = 0; seed < 40; seed++)
        {
            var state = new FruP2LightRampantState(new Rng(seed), player, new FruP2LightRampantStateOverrides { Baiters = baiters });
            var baits = PerRole.All.Where(state.BaitsHammer).ToList();
            Assert.That(baits, Has.Count.EqualTo(2));
            Assert.That(baits.Count(r => r.IsDps()), Is.EqualTo(dps), $"{player} seed {seed}");
            Assert.That(baits.Count(r => !r.IsDps()), Is.EqualTo(supports), $"{player} seed {seed}");
            Assert.That(Enumerable.Range(0, 6).Select(state.Slot).Count(state.NorthGroup), Is.EqualTo(3));
        }
    }

    [Test]
    public void ThePlayersOwnDutyStillWinsOverThePattern()
    {
        var overrides = new FruP2LightRampantStateOverrides { Baiters = HammerBaiters.TwoDps };
        overrides.Duty.Mine = LightRampantDuty.Bait;
        var state = new FruP2LightRampantState(new Rng(3), PartyRole.RegenHealer, overrides);
        Assert.That(state.BaitsHammer(PartyRole.RegenHealer), Is.True);
    }

    private static IEnumerable<TestCaseData> EveryStratAndPattern()
        => Enumerable.Range(0, new FruP2LightRampantScenario().AiStrats.Count)
            .SelectMany(strat => Enum.GetValues<HammerBaiters>().Select(b => new TestCaseData(strat, b)));

    [TestCaseSource(nameof(EveryStratAndPattern))]
    public void EveryStratClearsWithEachPattern(int strat, HammerBaiters baiters)
    {
        foreach (var player in PerRole.All)
        for (var seed = 0; seed < 4; seed++)
        {
            var run = ScenarioRun.Execute(typeof(FruP2LightRampantScenario), strat, seed, new ScenarioRunOptions
            {
                WriteArtifactsOnFailure = false,
                PlayerRole = player,
                Overrides = o => ((FruP2LightRampantStateOverrides)o).Baiters = baiters,
            });
            Assert.That(run.Passed, Is.True, $"{player} seed {seed}: {run.Failure} {string.Join("; ", run.Deaths)}");
        }
    }
}
