using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P1Fatebreaker;
using static AsuMech.Tests.FruP1Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class FruP1KrAiTests
{
    private static PartyRole[] North(params PartyRole[] tethered)
        => Enum.GetValues<PartyRole>()
            .Where(role => FruP1FatebreakerAi.TurnOfTheHeavens.SupportsNorthWithTheTetherNearestTheMiddleCrossing(role, tethered))
            .ToArray();

    [Test]
    public void OneTetherOnEachSideKeepsTheSupportsNorth()
        => Assert.That(North(RegenHealer, CasterDps), Is.EqualTo(new[] { MainTank, OffTank, RegenHealer, ShieldHealer }));

    [Test]
    public void OfTwoTetheredHealersTheSecondCrossesForD1()
        => Assert.That(North(RegenHealer, ShieldHealer), Is.EqualTo(new[] { MainTank, OffTank, RegenHealer, MeleeDpsA }));

    [Test]
    public void ATetheredTankCrossesBeforeATetheredHealer()
        => Assert.That(North(MainTank, ShieldHealer), Is.EqualTo(new[] { OffTank, RegenHealer, ShieldHealer, MeleeDpsA }));

    [Test]
    public void OfTwoTetheredDpsTheFirstCrossesForTheMainTank()
        => Assert.That(North(MeleeDpsB, CasterDps), Is.EqualTo(new[] { OffTank, RegenHealer, ShieldHealer, MeleeDpsB }));

    [Test]
    public void TanksAndRangedWaitNorthOfTheFirstBurntStrike([Values] bool flameWest)
        => Heavens(CasterDps, RegenHealer, MeleeDpsA, flameWest)
            .At(TurnOfTheHeavensStarts + 18.8f, p =>
            {
                foreach (var role in PerRole.All)
                    Assert.That(p.Member(role)!.Position.Z, role is MainTank or OffTank or PhysRangedDps or CasterDps ? Is.LessThan(-5f) : Is.GreaterThan(5f), $"{role}");
            })
            .ShouldKillNoOneElse();

    [Test]
    public void TheCrossingTetherStayingNorthLeavesTheSouthStackShort()
        => Heavens(ShieldHealer, RegenHealer, ShieldHealer, flameWest: true)
            .TeleportAt(TurnOfTheHeavensStarts + 32.6f, to: new(5.5f, -4.5f))
            .ShouldKillSomeone(ActionId.BoundOfFaithSinsmoke);

    [Test]
    public void TheHealersStandOnTheEndsOfTheFallOfFaithLineAndTakeTheNorthAndMiddleTowers()
    {
        var layout = FruP1FatebreakerAi.FallOfFaith.Layout.HealersOnTheEnds;
        Assert.Multiple(() =>
        {
            Assert.That(layout.CongaOrder, Is.EqualTo(new[] { RegenHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, ShieldHealer }));
            Assert.That(layout.TowerAnchors, Is.EqualTo(new[] { RegenHealer, ShieldHealer, CasterDps }));
        });
    }

    private static NegativeRun<FruP1FatebreakerScenario> Heavens(PartyRole player, PartyRole tetheredA, PartyRole tetheredB, bool flameWest)
        => Negative<FruP1FatebreakerScenario>(player, Kr)
            .Overrides<FruP1FatebreakerStateOverrides>(o =>
            {
                TabTurnOfTheHeavens(o);
                o.ImageCyclonicFire = false;
                o.HeavensFire = true;
                o.FlameWest = flameWest;
                foreach (var role in PerRole.All)
                    o.BoundOfFaith[role] = role == tetheredA || role == tetheredB ? BoundOfFaithDuty.Tethered : BoundOfFaithDuty.Untethered;
            });
}
