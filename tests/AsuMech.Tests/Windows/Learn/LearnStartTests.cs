using AsuMech.Core.Game.Party;
using AsuMech.Learn;
using AsuMech.Windows.Learn;
using NUnit.Framework;

namespace AsuMech.Tests.Windows.Learn;

public class LearnStartTests
{
    private const LearnLevel Picked = LearnLevel.Assisted;
    private const PartyRole PickedRole = PartyRole.ShieldHealer;

    private static StartPlan Start(bool learnTab, bool hasLesson = true, bool drilling = false, RunningLesson? running = null)
        => LearnStart.For(learnTab, hasLesson, Picked, PickedRole, drilling, running);

    [Test]
    public void LearnTabWithALessonStartsItAtThePickedLevelAndSeat()
        => Assert.That(Start(learnTab: true), Is.EqualTo(new StartPlan(StartKind.Lesson, Picked, PickedRole)));

    [Test]
    public void LearnTabWithoutALessonRunsPlainButStaysOnLearn()
        => Assert.That(Start(learnTab: true, hasLesson: false).Kind, Is.EqualTo(StartKind.Learn));

    [TestCase(true)]
    [TestCase(false)]
    public void PracticeTabRunsPractice(bool hasLesson)
        => Assert.That(Start(learnTab: false, hasLesson).Kind, Is.EqualTo(StartKind.Practice));

    [TestCase(true, LearnLevel.Observe, PartyRole.MainTank)]
    [TestCase(true, LearnLevel.Exam, PartyRole.CasterDps)]
    [TestCase(false, LearnLevel.Guided, PartyRole.PhysRangedDps)]
    [TestCase(false, LearnLevel.Assisted, PartyRole.RegenHealer)]
    public void RestartingARunningLessonKeepsItsLevelAndSeatOnEitherTab(bool learnTab, LearnLevel level, PartyRole role)
        => Assert.That(Start(learnTab, running: new RunningLesson(level, role)), Is.EqualTo(new StartPlan(StartKind.Lesson, level, role)));

    [Test]
    public void RestartingARunningLessonWorksEvenWhenTheStratHasNoLesson()
        => Assert.That(Start(learnTab: true, hasLesson: false, running: new RunningLesson(LearnLevel.Observe, PartyRole.MainTank)).Kind, Is.EqualTo(StartKind.Lesson));

    [TestCase(true)]
    [TestCase(false)]
    public void RestartWithNoLessonRunningFollowsTheTab(bool learnTab)
        => Assert.That(Start(learnTab, running: null).Kind, Is.EqualTo(learnTab ? StartKind.Lesson : StartKind.Practice));

    [TestCase(true)]
    [TestCase(false)]
    public void DrillLeavesTheRunToItsRunner(bool learnTab)
        => Assert.That(Start(learnTab, drilling: true, running: new RunningLesson(LearnLevel.Guided, PartyRole.MainTank)).Kind, Is.EqualTo(StartKind.Drill));

    [Test]
    public void NoSessionIsNeitherRunningNorDrilling()
    {
        Assert.That(LearnStart.Running(null), Is.Null);
        Assert.That(LearnStart.Drilling(null, drillActive: false), Is.False);
        Assert.That(LearnStart.Drilling(null, drillActive: true), Is.True);
    }
}
