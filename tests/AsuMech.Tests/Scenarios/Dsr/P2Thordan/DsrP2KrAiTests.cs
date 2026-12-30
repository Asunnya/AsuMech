using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr;
using AsuMech.Scenarios.Dsr.P2Thordan;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class DsrP2KrAiTests
{
    [TestCase(0f, 0f)]
    [TestCase(45f, 45f)]
    [TestCase(90f, 270f)]
    [TestCase(135f, 315f)]
    public void LightPartyOneTakesTheNorthThenWestEndOfTheSafeLine(float safeLine, float lightPartyOne)
    {
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                var one = DsrP2ThordanState.LightPartyOne.Contains(role);
                Assert.That(DsrP2ThordanAi.SpreadSideBearing(DsrStrat.Kr, safeLine, role) % 360f, Is.EqualTo(one ? lightPartyOne : (lightPartyOne + 180f) % 360f), $"{role}");
                foreach (var strat in new[] { DsrStrat.Naur, DsrStrat.Oce, DsrStrat.Lpdu })
                    Assert.That(DsrP2ThordanAi.SpreadSideBearing(strat, safeLine, role), Is.EqualTo(one ? safeLine + 180f : safeLine), $"{strat} {role}");
            }
        });
    }

    [TestCase(90f, 45f)]
    [TestCase(270f, 45f)]
    public void EveryoneStepsTowardsGuerriqueOutOfTheMercyCones(float guerrique, float safeLine)
    {
        var at = DsrKr.At<DsrP2ThordanScenario>(1, [50.1f, 51.5f], o =>
        {
            ((DsrP2ThordanStateOverrides)o).SafeLineBearing = safeLine;
            ((DsrP2ThordanStateOverrides)o).GuerriqueBearing = guerrique;
        });
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
                Assert.That(DsrKr.Between(DsrKr.Bearing(at[51.5f][role]), guerrique),
                    Is.LessThan(DsrKr.Between(DsrKr.Bearing(at[50.1f][role]), guerrique) - 25f), $"{role}");
        });
    }

    [Test]
    public void StayingOnTheSafeLineAfterTheMercyBaitKills()
        => Negative<DsrP2ThordanScenario>(CasterDps, DsrKr.Index<DsrP2ThordanScenario>())
            .Overrides<DsrP2ThordanStateOverrides>(o =>
            {
                o.SafeLineBearing = 45f;
                o.GuerriqueBearing = 90f;
            })
            .FreezeAt(50.2f)
            .ShouldKill(ActionId.AscalonsMercyConcealedCone, CasterDps);

    [TestCase(MeleeDpsA, OffTank, new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps })]
    [TestCase(MeleeDpsB, OffTank, new[] { RegenHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps })]
    [TestCase(MeleeDpsA, RegenHealer, new[] { MainTank, OffTank, MeleeDpsA, PhysRangedDps })]
    [TestCase(MeleeDpsB, RegenHealer, new[] { MainTank, MeleeDpsA, MeleeDpsB, PhysRangedDps })]
    public void OnlyATankFlexesWhenBothSwordsAreInOneGroup(PartyRole oneSword, PartyRole twoSwords, PartyRole[] away)
        => Assert.That(DsrP2ThordanAi.LightPartyOneAwayFlexingTheTank(oneSword, twoSwords), Is.EqualTo(away));

    [Test]
    public void EveryFirstTowerHasOneSoakerAndTheMeteorsStandFarApartAtTheWall()
    {
        Assert.Multiple(() =>
        {
            for (var seed = 0; seed < 500; seed++)
            {
                var state = new DsrP2ThordanState(new Rng(seed));
                var soaks = DsrP2ThordanAi.DpsClockwiseSupportsCounterclockwise(state);
                Assert.That(soaks.Values, Is.EquivalentTo(state.FirstTowers), $"seed {seed}");
                var meteors = state.MeteorTargets.Select(r => soaks[r]).ToArray();
                Assert.That(meteors.All(m => m.Radius == DsrP2ThordanState.OuterTowerRadius), $"seed {seed}");
            }
        });
    }

    [Test]
    public void TheStackersTakeTheInnerTowersDpsFirstFromTheLeft()
        => Assert.That(DsrP2ThordanAi.StackersLeftToRight([RegenHealer, CasterDps, MeleeDpsB]), Is.EqualTo(new[] { MeleeDpsB, CasterDps, RegenHealer }));
}
