using System.Collections.Generic;
using System.Linq;
using AsuMech.Learn;
using AsuMech.Learn.Tools;
using NUnit.Framework;

namespace AsuMech.Tests.Learn.Tools;

public class LessonRekeyTests
{
    private const string Before = """
        ai.Move(10f, LineUp);
        ai.Move(44.2f, BaitClones);
        ai.Move(44.2f, TakeDiveSpots);
        ai.Move(LeaveAt, LeaveTheRing);
        """;

    private const string After = """
        if (Oce) ai.Move(44.2f, OceBaits);
        ai.Move(10f, LineUp);
        ai.Move(44.2f, BaitClones);
        ai.Move(44.2f, TakeDiveSpots);
        ai.Move(LeaveAt, LeaveTheRing);
        """;

    private static LessonStep Step(string title, float time, int line) => new(new LessonStepKey("Ai", Time: time, Line: line), Title: title, Rule: "r");
    private static Lesson Of(params LessonStep[] steps) => new("S", "A", [], [.. steps]);
    private static DumpedOrder Order(float time, int line) => new("Ai", time, $"Ai.cs:{line}", null, "MainTank", 1, time, null, 0f, 0f);
    private static OrderDump Dump(params (float Time, int Line)[] orders) => new("S", "A", 0, orders.Select(o => Order(o.Time, o.Line)).ToList());

    private static RekeyResult Follow(Lesson lesson, string now, string? before, OrderDump? dump = null)
        => LessonRekey.Follow(lesson, lesson.Steps.Select(s => before is null ? null : new KeyedVersion("old", s.Key, _ => before.Split('\n'))).ToList(),
            _ => [("Ai", now.Split('\n'))], dump);

    private static IEnumerable<int?> Lines(RekeyResult result) => result.Steps.Select(s => s.Key.Line);

    [Test]
    public void StepsAtTheSameTimeFollowTheirOwnLines()
    {
        var lesson = Of(Step("line up", 10f, 1), Step("baits", 44.2f, 2), Step("dives", 44.2f, 3), Step("leave", 52f, 4));
        var result = Follow(lesson, After, Before, Dump((10f, 2), (44.2f, 3), (44.2f, 4), (52f, 5)));
        Assert.That(Lines(result), Is.EqualTo(new int?[] { 2, 3, 4, 5 }));
        Assert.That(result.Steps.All(s => s.Status == RekeyStatus.Followed && s.Triggered == true), Is.True);
    }

    [Test]
    public void ACallNoRecordedSeedRunsIsNotAnOrphan()
    {
        var lesson = Of(Step("leave", 52f, 4), Step("gone", 61f, 5));
        var result = Follow(lesson, After, Before + "\nai.Move(61f, WalkToTheWall);", Dump((10f, 2), (44.2f, 3)));
        Assert.That(result.Untriggered.Select(s => (s.Step.Title, s.Key.Line)), Is.EqualTo(new[] { ("leave", (int?)5) }));
        Assert.That(result.Of(RekeyStatus.Orphan).Select(s => s.Step.Title), Is.EqualTo(new[] { "gone" }));
    }

    [Test]
    public void ACopiedCallIsSettledByTheRecordingOrLeftOpen()
    {
        const string before = "ai.Move(1f, A);\nai.Move(at, Wait);\nai.Move(9f, B);";
        const string now = "ai.Move(1f, A);\nai.Move(at, Wait);\nai.Move(at, Wait);\nai.Move(9f, B);";
        var lesson = Of(Step("wait", 5f, 2));
        var open = Follow(lesson, now, before, Dump((5f, 2), (5f, 3))).Steps[0];
        Assert.That(open.Status, Is.EqualTo(RekeyStatus.Ambiguous));
        Assert.That(open.Key, Is.EqualTo(lesson.Steps[0].Key));
        Assert.That(open.Candidates.Select(c => c.Line), Is.EquivalentTo(new int?[] { 2, 3 }));
        Assert.That(Lines(Follow(lesson, now, before, Dump((5f, 3)))), Is.EqualTo(new int?[] { 3 }));
    }

    [Test]
    public void ForceTakesTheFirstCandidateButNeverSharesAKey()
    {
        const string before = "ai.Move(5f, SoakTowersEast);\nai.Move(5f, SoakTowersEast, sprint: true);";
        var lesson = Of(Step("one", 5f, 1), Step("two", 5f, 2));
        var result = Follow(lesson, "// gone\nai.Move(5f, SoakTowersEast);", before);
        Assert.That(result.Steps.Select(s => s.Key).Distinct().Count(), Is.EqualTo(2));

        var twice = new RekeyResult([.. result.Steps.Select(s => s with { Status = RekeyStatus.Ambiguous, Key = s.Step.Key, Candidates = [new LessonStepKey("Ai", Time: 5f, Line: 9)] })]);
        Assert.That(twice.Forced().Of(RekeyStatus.Ambiguous).Count(), Is.EqualTo(2));
        Assert.That(twice.Forced().Steps.Select(s => s.Key), Is.EqualTo(lesson.Steps.Select(s => s.Key)));
        var alone = new RekeyResult([twice.Steps[0]]);
        Assert.That(Lines(alone.Forced()), Is.EqualTo(new int?[] { 9 }));
    }

    [Test]
    public void StepsThatAlreadySharedAKeyKeepSharingItAndTheFreeCallIsNamed()
    {
        var lesson = Of(Step("baits", 44.2f, 2), Step("dives", 44.2f, 2));
        Assert.That(Lines(Follow(lesson, After, Before)), Is.EqualTo(new int?[] { 3, 3 }));
        Assert.That(LessonRekey.UnclaimedTwins(lesson, _ => [("Ai", Before.Split('\n'))]).Select(t => t.Line), Is.EqualTo(new[] { 3 }));

        const string computed = "Go(time, tank);\nGo(time, other);";
        var line = Of(Step("tank", 84.6f, 1), Step("party", 84.6f, 1));
        Assert.That(LessonRekey.UnclaimedTwins(line, _ => [("Ai", computed.Split('\n'))]), Is.Empty);
        Assert.That(LessonRekey.UnclaimedTwins(line, _ => [("Ai", computed.Split('\n'))], Dump((84.6f, 1), (84.6f, 2))).Select(t => t.Line), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void AChangedTimeIsReadFromTheCall()
    {
        var lesson = Of(Step("baits", 44.2f, 1));
        var step = Follow(lesson, "ai.Move(43.9f, BaitClones);\nai.Move(44.2f, TakeDiveSpots);", "ai.Move(44.2f, BaitClones);\nai.Move(50f, TakeDiveSpots);", Dump((43.9f, 1), (44.2f, 2))).Steps[0];
        Assert.That(step.Key, Is.EqualTo(new LessonStepKey("Ai", Time: 43.9f, Line: 1)));
    }

    [Test]
    public void AComputedTimeTheEditMovedIsNotGuessed()
    {
        var lesson = Of(Step("leave", 52f, 4));
        var step = Follow(lesson, After, Before, Dump((53f, 5))).Steps[0];
        Assert.That(step.Status, Is.EqualTo(RekeyStatus.Ambiguous));
        Assert.That(step.Candidates, Is.EqualTo(new[] { new LessonStepKey("Ai", Time: 53f, Line: 5) }));
    }

    // A helper that adds its own delay to the literal it is given.
    [Test]
    public void AShiftedLiteralTakesTheRecordedTime()
    {
        var lesson = Of(Step("stacks", 24.7f, 1));
        Assert.That(Follow(lesson, "\nTakeStacks(24.6f, 0);", "TakeStacks(24.4f, 0);", Dump((24.9f, 2))).Steps[0].Key, Is.EqualTo(new LessonStepKey("Ai", Time: 24.9f, Line: 2)));
    }

    // The strat did not change since the key was taken, so the key was wrong from the start.
    [Test]
    public void AKeyOnACallThatNeverRunsAtItsTimeGoesToTheOneThatDoes()
    {
        const string strat = "ai.Move(LeaveAt, LeaveTheRing);\nai.Move(ReturnAt, BackToTheBoss);";
        var lesson = Of(Step("return", 60f, 1));
        Assert.That(Lines(Follow(lesson, strat, strat, Dump((52f, 1), (60f, 2)))), Is.EqualTo(new int?[] { 2 }));
        Assert.That(Follow(lesson, strat, strat, Dump((52f, 1))).Untriggered.Count(), Is.EqualTo(1));

        // The line may still hold the number, as the arrival time of the call before.
        const string arrives = "ai.Move(13.2f, Centre, arrivalTime: 17.2f);\nai.Move(17.2f, Dodge);";
        Assert.That(Lines(Follow(Of(Step("dodge", 17.2f, 1)), arrives, arrives, Dump((13.2f, 1), (17.2f, 2)))), Is.EqualTo(new int?[] { 2 }));

        // It may be another roll's call, or the wrong key.
        var never = Follow(lesson, strat, strat, Dump((60f, 2))).Steps[0];
        Assert.That(never.Status, Is.EqualTo(RekeyStatus.Ambiguous));
        Assert.That(never.Candidates.Select(c => c.Line), Is.EqualTo(new int?[] { 2, 1 }));
    }

    [Test]
    public void OneSeedShowsAMisplacedKeyButNotAnUntakenBranch()
    {
        var dump = Dump((52f, 1), (60f, 2), (70f, 3));
        Assert.That(LessonRekey.Misplaced(Of(Step("return", 60f, 1)), dump).Select(m => m.Line), Is.EqualTo(new[] { 2 }));
        Assert.That(LessonRekey.Misplaced(Of(Step("other roll", 61f, 1), Step("never ran", 60f, 9), Step("return", 60f, 2)), dump), Is.Empty);
        Assert.That(LessonRekey.Misplaced(Of(Step("other roll", 60f, 1), Step("its twin", 60f, 2)), dump), Is.Empty);
    }

    [Test]
    public void AKeyThatWasStaleInItsOwnVersionDoesNotLeadAnywhere()
    {
        // Line 1 starts another order there, so the version says nothing about this step.
        var lesson = Of(Step("leave", 52f, 1));
        Assert.That(Lines(Follow(lesson, After, Before, Dump((52f, 5)))), Is.EqualTo(new int?[] { 5 }));
    }

    [Test]
    public void WithoutAVersionOnlyASingleCallAtTheTimeIsTaken()
    {
        var moved = Follow(Of(Step("line up", 10f, 1)), After, null, Dump((10f, 2))).Steps[0];
        Assert.That(moved.Key.Line, Is.EqualTo(2));
        Assert.That(moved.Note, Does.Contain("time only"));

        var shared = Follow(Of(Step("baits", 44.2f, 2), Step("dives", 44.2f, 3)), After, null, Dump((44.2f, 3), (44.2f, 4)));
        Assert.That(shared.Of(RekeyStatus.Ambiguous).Count(), Is.EqualTo(2));
        Assert.That(shared.Steps.Select(s => s.Candidates[0].Line), Is.EqualTo(new int?[] { 3, 4 }));

        var right = Follow(Of(Step("baits", 44.2f, 3), Step("dives", 44.2f, 4)), After, null, Dump((44.2f, 3), (44.2f, 4)));
        Assert.That(right.Steps.All(s => s is { Status: RekeyStatus.Followed, Moved: false }), Is.True);
        Assert.That(Follow(Of(Step("gone", 61f, 40)), After, null, Dump((10f, 2))).Steps[0].Status, Is.EqualTo(RekeyStatus.Orphan));
    }

    // The order comes from the helper's line, the literal sits at its caller.
    [Test]
    public void AKeyInsideAHelperStaysThereWithoutAVersion()
    {
        const string strat = "LeaveNow(ai, 34f, spot);\nai.Move(time, spot);";
        var lesson = Of(Step("leave", 34f, 2));
        Assert.That(Lines(Follow(lesson, strat, null)), Is.EqualTo(new int?[] { 2 }));
        Assert.That(Lines(Follow(lesson, strat, null, Dump((34f, 2)))), Is.EqualTo(new int?[] { 2 }));
    }

    [TestCase("ai.Move(0.3f, StackUp);", false)]
    [TestCase("world.Events.Add(36.7f, () => FaceArrows(1));", false)]
    [TestCase("ai.Move(LeaveAt + 1.5f, LeaveTheRing);", true)]
    [TestCase("Go(time, tank, new Vector2(0f, 5.4f));", true)]
    [TestCase("Go(57.4f, tank, Behind);", true)]
    [TestCase("ai.Move(Lpdu ? 57.3f : 57.7f, Cross);", true)]
    public void ACallThatStartsFromAnotherTimeIsNotTheSteps(string text, bool may)
        => Assert.That(LessonRekey.MayBeCallOf(text, new LessonStepKey("Ai", Time: 57.7f, Line: 1)), Is.EqualTo(may));

    [TestCase("ai.Move(14.5f, Stack);", "14", false)]
    [TestCase("ai.Move(14.0f, Stack);", "14", true)]
    [TestCase("ai.Move(114f, Stack);", "14", false)]
    public void ALiteralIsTheWholeNumber(string text, string literal, bool held) => Assert.That(LessonSkeleton.HoldsLiteral(text, literal), Is.EqualTo(held));
}
