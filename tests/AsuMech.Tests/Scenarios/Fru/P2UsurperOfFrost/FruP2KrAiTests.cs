using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Tests.FruP2Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class FruP2KrAiTests
{
    private static readonly FruP2UsurperOfFrostAi.MirrorMirror.Layout Mirrors = FruP2UsurperOfFrostAi.MirrorMirror.Layout.TanksOnTheOutside;

    [Test]
    public void TheOffTankTakesBothSlapsAndTheMainTankTakesHerBack()
        => Negative<FruP2UsurperOfFrostScenario>(CasterDps, Kr)
            .Overrides<FruP2UsurperOfFrostStateOverrides>(o => TabQuadrupleSlap(o))
            .At(16.5f, p =>
            {
                Assert.That(p.Member(OffTank)!.HasStatus(StatusId.QuadrupleSlapVulnerability));
                Assert.That(p.Member(MainTank)!.HasStatus(StatusId.QuadrupleSlapVulnerability), Is.False);
            })
            .ShouldKillNoOneElse();

    [Test]
    public void AnOffTankWhoTakesTheSlapsBareDies()
        => Negative<FruP2UsurperOfFrostScenario>(OffTank, Kr)
            .Overrides<FruP2UsurperOfFrostStateOverrides>(o => TabQuadrupleSlap(o))
            .WithMitigationChecks()
            .TeleportAt(8f, to: new(0, -4))
            .ShouldKill(ActionId.QuadrupleSlap, OffTank);

    [Test]
    public void DiamondDustPutsTheOffTankSouthAndH2East()
        => Assert.That(FruP2UsurperOfFrostAi.DiamondDust.Layout.ClockPartnerSwap.Clocks, Is.EqualTo(new[] { 0, 4, 6, 2, 5, 3, 7, 1 }));

    [Test]
    public void TanksTakeTheCrystalsNorthAndSouth()
    {
        var crystals = FruP2UsurperOfFrostAi.IceVeil.Layout.TanksNorthAndSouth;
        Assert.Multiple(() =>
        {
            Assert.That(crystals.Lights, Is.EqualTo(new[] { MainTank, MeleeDpsB, OffTank, MeleeDpsA }));
            Assert.That(crystals.Darks, Is.EqualTo(new[] { ShieldHealer, CasterDps, RegenHealer, PhysRangedDps }));
        });
    }

    [Test]
    public void TanksBaitTheKickOutsideTheMelee()
        => Assert.That(new[] { MainTank, MeleeDpsA, MeleeDpsB, OffTank }.Select(Mirrors.BossKickBaitDegrees), Is.EqualTo(new[] { -95f, -30f, 30f, 95f }));

    [Test]
    public void OneOfTheInnerPairMovesOffTheOtherRed([Values(1, -1)] int towardsTheOtherRed)
        => Assert.Multiple(() =>
        {
            foreach (var (left, right, moving) in new[] { (MainTank, OffTank, MeleeDpsA), (PhysRangedDps, CasterDps, ShieldHealer) })
            {
                Assert.That(Mirrors.RedMirrorBaitDegrees(left, towardsTheOtherRed), Is.EqualTo(-85f));
                Assert.That(Mirrors.RedMirrorBaitDegrees(right, towardsTheOtherRed), Is.EqualTo(85f));
                Assert.That(Mirrors.RedMirrorBaitDegrees(moving, towardsTheOtherRed), Is.EqualTo(-45f * towardsTheOtherRed));
            }
        });

    [Test]
    public void BanishPairsShareASpotAndSpreadsKeepApart([Values] bool pairs)
    {
        var spots = Enum.GetValues<PartyRole>().ToDictionary(role => role, role => Mirrors.BanishSpot(role, pairs, new(1, 0, 0), new(0, 0, 1)));
        Assert.Multiple(() =>
        {
            Assert.That(spots.Values.Distinct().Count(), Is.EqualTo(pairs ? 4 : 8));
            foreach (var (role, spot) in spots)
            {
                Assert.That(spot.Length(), Is.LessThan(19.5f), $"{role} in the arena");
                Assert.That(spots.Values.Where(other => other != spot).Min(other => Vector3.Distance(other, spot)), Is.GreaterThan(5f), $"{role} spacing");
            }
        });
    }

    // Around the boss: MT 0.5, OT 1.5, H2 2.5, D2 3.5... counted in octants from north; the first puddle is north-east.
    [TestCase(MainTank, MeleeDpsB, MeleeDpsB)]
    [TestCase(RegenHealer, OffTank, RegenHealer)]
    [TestCase(MeleeDpsA, ShieldHealer, MeleeDpsA)]
    public void TheHammerFartherFromNortheastStartsSouthwest(PartyRole a, PartyRole b, PartyRole southwest)
    {
        foreach (var (first, second) in new[] { (a, b), (b, a) })
        {
            var rolls = FruP2UsurperOfFrostState.LightRampantRolls.FromNetworkReplay(
                [.. Enum.GetValues<PartyRole>().Where(role => role != first && role != second), first, second], northOrbsFirst: true, pairs: false)!;
            Assert.That(new[] { a, b }.Where(role => FruP2UsurperOfFrostAi.LightRampantJp.FartherFromNortheastStartsSouthwest(rolls, role)), Is.EqualTo(new[] { southwest }));
        }
    }

    [Test]
    public void AHammerBaiterCarryingItIntoTheTowersKills()
        => Negative<FruP2UsurperOfFrostScenario>(MainTank, Kr)
            .Overrides<FruP2UsurperOfFrostStateOverrides>(o => TabLightRampant(o).Duty[MainTank] = LightRampantDuty.Bait)
            .TeleportAt(LightRampantStarts + 5f, to: new(0, 0))
            .ShouldKillSomeone(ActionId.LuminousHammer);
}
