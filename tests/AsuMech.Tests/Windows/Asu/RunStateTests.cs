using AsuMech.Windows.Asu;
using NUnit.Framework;

namespace AsuMech.Tests.Windows.Asu;

public class RunStateTests
{
    [TestCase(true, false, false, true, TestName = "The player's start minimizes an expanded window")]
    [TestCase(false, false, false, false, TestName = "Setting off never minimizes")]
    [TestCase(true, true, false, false, TestName = "A loop restart leaves a restored window restored")]
    [TestCase(true, false, true, false, TestName = "An already minimized window is left alone")]
    [TestCase(true, true, true, false, TestName = "A loop restart while minimized changes nothing")]
    public void MinimizesOnlyOnThePlayersOwnStart(bool setting, bool startedByLoop, bool minimized, bool expected)
        => Assert.That(RunState.MinimizesOnStart(setting, startedByLoop, minimized), Is.EqualTo(expected));
}
