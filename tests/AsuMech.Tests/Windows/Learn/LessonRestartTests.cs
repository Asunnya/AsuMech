using AsuMech.Core.Game.Party;
using AsuMech.Learn;
using AsuMech.Windows.Learn;
using NUnit.Framework;

namespace AsuMech.Tests.Windows.Learn;

public class LessonRestartTests
{
    [Test]
    public void NoLessonRunningRestartsAsPractice()
        => Assert.That(LessonRestart.For(lessonRunning: false, drilling: false, LearnLevel.Exam, PartyRole.RegenHealer).Kind, Is.EqualTo(RestartKind.Practice));

    [Test]
    public void NoSessionAtAllRestartsAsPractice()
        => Assert.That(LessonRestart.For(current: null, drilling: false).Kind, Is.EqualTo(RestartKind.Practice));

    [TestCase(LearnLevel.Observe, PartyRole.MainTank)]
    [TestCase(LearnLevel.Guided, PartyRole.PhysRangedDps)]
    [TestCase(LearnLevel.Assisted, PartyRole.ShieldHealer)]
    [TestCase(LearnLevel.Exam, PartyRole.CasterDps)]
    public void RunningLessonRestartsAtItsLevelAndSeat(LearnLevel level, PartyRole role)
        => Assert.That(LessonRestart.For(lessonRunning: true, drilling: false, level, role), Is.EqualTo(new RestartPlan(RestartKind.Lesson, level, role)));

    [TestCase(true)]
    [TestCase(false)]
    public void DrillLeavesTheRunToItsRunner(bool lessonRunning)
        => Assert.That(LessonRestart.For(lessonRunning, drilling: true, LearnLevel.Guided, PartyRole.MainTank).Kind, Is.EqualTo(RestartKind.Drill));
}
