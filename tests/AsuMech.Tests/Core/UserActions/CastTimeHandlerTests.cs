using AsuMech.Core.UserActions;

namespace AsuMech.Tests;

public class CastTimeHandlerTests
{
    [TestCase(2500, 0)]
    [TestCase(1500, 0)]
    [TestCase(3000, 500)]
    [TestCase(4700, 2200)]
    public void LightspeedTakesTwoAndAHalfSecondsOffTheCast(int native, int expected)
        => Assert.That(CastTimeHandler.Lightspeed(native), Is.EqualTo(expected));
}
