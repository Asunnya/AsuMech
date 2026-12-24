using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Tests.FruP2Tab;

namespace AsuMech.Tests;

public class FruP2DiamondDustRimTests
{
    [TestCase(0, 3f)]
    [TestCase(1, -2f)]
    [TestCase(2, 2f)]
    [TestCase(3, 3f)]
    [TestCase(4, 3f)]
    [TestCase(5, 2f)]
    [TestCase(6, 2f)]
    [TestCase(7, 3f)]
    public void LpduWalksClockwiseUnlessShivaIsOneMarkerClockwise(int octantsClockwiseToShiva, float octantsWalked)
    {
        var walk = FruP2UsurperOfFrostAi.DiamondDust.Layout.Lpdu.WalkByOctantsClockwiseToShiva(octantsClockwiseToShiva);
        Assert.Multiple(() =>
        {
            Assert.That(walk.Start, Is.Zero);
            Assert.That(walk.ToPreIce, Is.EqualTo(octantsWalked));
            Assert.That(MathF.Sign(walk.PerPuddle), Is.EqualTo(MathF.Sign(octantsWalked)));
            Assert.That(MathF.Abs(walk.PerPuddle), Is.EqualTo(MathF.Abs(octantsWalked) == 2 ? 0.5f : 0.625f));
        });
    }

    [Test]
    public void LpduKeepsItsNameAndGroup()
        => Assert.That((FruP2UsurperOfFrostAi.DiamondDust.Layout.Lpdu.Name, FruP2UsurperOfFrostAi.DiamondDust.Layout.Lpdu.Group), Is.EqualTo(("EU · LPDU", "EU")));
}
