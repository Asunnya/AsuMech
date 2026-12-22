using AsuMech.Windows.Asu;
using NUnit.Framework;

namespace AsuMech.Tests.Windows.Asu;

public class RunStateTests
{
    [TestCase(true, true, false, true, TestName = "The stay's first start minimizes an expanded window")]
    [TestCase(false, true, false, false, TestName = "Setting off never minimizes")]
    [TestCase(true, false, false, false, TestName = "A later start leaves a restored window restored")]
    [TestCase(true, true, true, false, TestName = "An already minimized window is left alone")]
    public void MinimizesOnlyOnTheFirstStartOfAStay(bool setting, bool firstStartOfStay, bool minimized, bool expected)
        => Assert.That(RunState.MinimizesOnStart(setting, firstStartOfStay, minimized), Is.EqualTo(expected));

    [Test]
    public void RestartAfterThePlayerRestoredDoesNotMinimize()
    {
        var stay = new StayStarts();
        stay.Tick(inInstance: true);
        Assert.That(RunState.MinimizesOnStart(true, stay.Start(), minimized: false), Is.True);
        stay.Tick(inInstance: true);
        Assert.That(RunState.MinimizesOnStart(true, stay.Start(), minimized: false), Is.False);
    }

    [Test]
    public void SecondStartInTheSameStayDoesNotMinimize()
    {
        var stay = new StayStarts();
        Assert.That(stay.Start(), Is.True);
        stay.Tick(inInstance: true);
        Assert.That(stay.Start(), Is.False);
        Assert.That(stay.Start(), Is.False);
    }

    [Test]
    public void FirstStartOfANewStayMinimizesAgain()
    {
        var stay = new StayStarts();
        stay.Start();
        stay.Tick(inInstance: false);
        stay.Tick(inInstance: true);
        Assert.That(RunState.MinimizesOnStart(true, stay.Start(), minimized: false), Is.True);
    }
}
