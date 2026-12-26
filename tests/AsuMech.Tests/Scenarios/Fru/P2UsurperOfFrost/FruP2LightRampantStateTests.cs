using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Tests.FruP2Tab;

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
            var state = new FruP2UsurperOfFrostState.LightRampantRolls(new Rng(seed), player, new FruP2UsurperOfFrostStateOverrides { Baiters = baiters });
            var baits = PerRole.All.Where(state.BaitsHammer).ToList();
            Assert.That(baits, Has.Count.EqualTo(2));
            Assert.That(baits.Count(r => r.IsDps()), Is.EqualTo(dps), $"{player} seed {seed}");
            Assert.That(baits.Count(r => !r.IsDps()), Is.EqualTo(supports), $"{player} seed {seed}");
            Assert.That(state.Chained.Count(state.NorthGroup), Is.EqualTo(3));
        }
    }

    [Test]
    public void ThePlayersOwnDutyStillWinsOverThePattern()
    {
        var overrides = new FruP2UsurperOfFrostStateOverrides { Baiters = HammerBaiters.TwoDps };
        overrides.Duty.Mine = LightRampantDuty.Bait;
        var state = new FruP2UsurperOfFrostState.LightRampantRolls(new Rng(3), PartyRole.RegenHealer, overrides);
        Assert.That(state.BaitsHammer(PartyRole.RegenHealer), Is.True);
    }

    private static IEnumerable<TestCaseData> EveryStratAndPattern()
        => Enumerable.Range(0, new FruP2UsurperOfFrostScenario().AiStrats.Count)
            .SelectMany(strat => Enum.GetValues<HammerBaiters>().Select(b => new TestCaseData(strat, b)));

    [TestCaseSource(nameof(EveryStratAndPattern))]
    public void EveryStratClearsWithEachPattern(int strat, HammerBaiters baiters)
    {
        foreach (var player in PerRole.All)
        for (var seed = 0; seed < 4; seed++)
        {
            var run = ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), strat, seed, new ScenarioRunOptions
            {
                WriteArtifactsOnFailure = false,
                PlayerRole = player,
                Overrides = o => (TabLightRampant(o)).Baiters = baiters,
            });
            Assert.That(run.Passed, Is.True, $"{player} seed {seed}: {run.Failure} {string.Join("; ", run.Deaths)}");
        }
    }
}
