using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top.P1Pantokrator;

namespace AsuMech.Tests.Scenarios.Top.P1Pantokrator;

public class TopP1PantokratorStateTests
{
    private static TopP1PantokratorState Roll(int seed, PartyRole player, Action<TopP1PantokratorStateOverrides>? set = null)
    {
        TopP1PantokratorState? state = null;
        var run = ScenarioRun.Execute(typeof(TopP1PantokratorScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.2f,
            Overrides = o => set?.Invoke((TopP1PantokratorStateOverrides)o),
            Probe = p => state ??= (p.Game.ActiveScenario as TopP1PantokratorScenario)?.LastState,
        });
        Assert.That(run.Passed, run.ToString());
        return state!;
    }

    [Test]
    public void EveryNumberGoesToTwoSeats([Range(1, 12)] int seed)
    {
        var state = Roll(seed, PartyRole.MainTank);
        for (var number = 1; number <= 4; number++)
            Assert.That(PerRole.All.Count(role => state.NumberOf(role) == number), Is.EqualTo(2), $"In Line {number}");
    }

    [Test]
    public void EachSetFiresOneNumbersMissilesAndItsPartnersLines()
    {
        Assert.That(Enumerable.Range(1, 4).Select(TopP1PantokratorState.MissileNumber), Is.EqualTo(new[] { 1, 2, 3, 4 }));
        Assert.That(Enumerable.Range(1, 4).Select(TopP1PantokratorState.LineNumber), Is.EqualTo(new[] { 3, 4, 1, 2 }));
    }

    [Test]
    public void TheFirstFlameThrowerPointsAtAThirtyDegreeStepAndSpinsEitherWay()
    {
        var states = Enumerable.Range(1, 24).Select(i => Roll(i * 104729 + 17, PartyRole.MainTank)).ToList();
        Assert.That(states.Select(s => s.FirstFlameThrower), Is.All.AnyOf(0f, 30f, 60f, 90f, 120f, 150f));
        Assert.That(states.Select(s => s.FirstFlameThrower).Distinct().Count(), Is.GreaterThan(3));
        Assert.That(states.Select(s => s.Spin).Distinct().Count(), Is.EqualTo(2));
    }

    [Test]
    public void TheFlameThrowersTurnThirtyDegreesACastTheChosenWay(
        [Values(PantokratorSpin.Clockwise, PantokratorSpin.CounterClockwise)] PantokratorSpin spin,
        [Values(0f, 90f, 150f)] float first)
    {
        var state = Roll(3, PartyRole.MainTank, o => { o.Spin = spin; o.FirstFlameThrower = first; });
        Assert.That(state.FirstFlameThrower, Is.EqualTo(first));
        Assert.That(state.Spin, Is.EqualTo(spin));
        Assert.That(state.FlameThrowerBearing(3), Is.EqualTo(first + (int)spin * 90f));
    }

    [Test]
    public void WaveCannonsMarkThreeNonTanksThenTheOtherThree([Range(1, 12)] int seed)
    {
        var state = Roll(seed, PartyRole.MainTank);
        Assert.That(state.FirstWaveCannons, Has.Count.EqualTo(3));
        Assert.That(state.SecondWaveCannons, Has.Count.EqualTo(3));
        Assert.That(state.FirstWaveCannons.Concat(state.SecondWaveCannons), Is.EquivalentTo(PerRole.All.Where(role => !role.IsTank())));
    }

    [Test]
    public void ThePlayersInLinePickHolds([Values] PartyRole player, [Range(1, 4)] int number)
    {
        Assert.That(Roll(number, player, o => o.Number[player] = number).NumberOf(player), Is.EqualTo(number));
    }

    [Test]
    public void ThePlayersWaveCannonPickHolds([Values] PartyRole player, [Values(1, 2)] int wave)
    {
        var state = Roll(wave, player, o => o.WaveCannon[player] = wave);
        var marked = wave == 1 ? state.FirstWaveCannons : state.SecondWaveCannons;
        if (player.IsTank())
            Assert.That(state.FirstWaveCannons.Concat(state.SecondWaveCannons), Does.Not.Contain(player));
        else
            Assert.That(marked, Does.Contain(player));
    }

    [Test]
    public void TheNaFlexLeavesEachLightPartyOneOfEveryNumber([Range(1, 12)] int seed)
    {
        var state = Roll(seed, PartyRole.MainTank);
        var left = AsuMech.Scenarios.Top.TopLightParties.SplitByInLine(state.WithNumber);
        foreach (var side in new[] { true, false })
            Assert.That(PerRole.All.Where(role => left[role] == side).Select(state.NumberOf).OrderBy(n => n), Is.EqualTo(new[] { 1, 2, 3, 4 }));
    }
}
