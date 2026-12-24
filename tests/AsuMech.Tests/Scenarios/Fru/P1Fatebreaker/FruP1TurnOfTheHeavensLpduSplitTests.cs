using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru.P1Fatebreaker;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class FruP1TurnOfTheHeavensLpduSplitTests
{
    private static PartyRole[] North(params PartyRole[] tethered)
        => Enum.GetValues<PartyRole>()
            .Where(role => FruP1FatebreakerAi.TurnOfTheHeavens.LightPartyOneNorthWithPrioritySwap(role, tethered))
            .ToArray();

    [Test]
    public void OneTetherInEachLightPartyKeepsLightPartyOneNorth()
        => Assert.That(North(RegenHealer, CasterDps), Is.EqualTo(new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps }));

    [Test]
    public void TwoTethersNorthSendTheHigherPrioritySouthForTheOtherTank()
        => Assert.That(North(MeleeDpsA, PhysRangedDps), Is.EqualTo(new[] { MainTank, OffTank, RegenHealer, PhysRangedDps }));

    [Test]
    public void ATetheredTankSwapsWithTheOtherTank()
        => Assert.That(North(ShieldHealer, OffTank), Is.EqualTo(new[] { OffTank, RegenHealer, MeleeDpsA, PhysRangedDps }));

    [Test]
    public void ARangedOutranksAHealerForTheSwap()
        => Assert.That(North(ShieldHealer, CasterDps), Is.EqualTo(new[] { RegenHealer, MeleeDpsA, PhysRangedDps, CasterDps }));
}
