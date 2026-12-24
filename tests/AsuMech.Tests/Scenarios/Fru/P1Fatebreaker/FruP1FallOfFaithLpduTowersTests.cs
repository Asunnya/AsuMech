using AsuMech.Scenarios.Fru.P1Fatebreaker;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class FruP1FallOfFaithLpduTowersTests
{
    // North, middle, south soakers, then the towers M1, R1 and M2 take.
    [TestCase(2, 2, 2, 0, 1, 2)]
    [TestCase(1, 2, 3, 2, 1, 2)]
    [TestCase(3, 1, 2, 0, 0, 2)]
    [TestCase(2, 3, 1, 0, 1, 1)]
    [TestCase(1, 1, 4, 2, 2, 2)]
    [TestCase(1, 4, 1, 1, 1, 1)]
    [TestCase(4, 1, 1, 0, 0, 0)]
    public void AFlexSoakerLeavesAOneSoakerHomeTowerForTheBiggest(int north, int middle, int south, int m1, int r1, int m2)
    {
        int[] soakers = [north, middle, south];
        Assert.Multiple(() =>
        {
            Assert.That(FruP1FatebreakerAi.FallOfFaith.FlexLeavesALoneHomeTowerForTheBiggest(MeleeDpsA, soakers), Is.EqualTo(m1));
            Assert.That(FruP1FatebreakerAi.FallOfFaith.FlexLeavesALoneHomeTowerForTheBiggest(PhysRangedDps, soakers), Is.EqualTo(r1));
            Assert.That(FruP1FatebreakerAi.FallOfFaith.FlexLeavesALoneHomeTowerForTheBiggest(MeleeDpsB, soakers), Is.EqualTo(m2));
        });
    }
}
