using AsuMech.Learn.Tools;
using NUnit.Framework;

namespace AsuMech.Tests.Learn.Tools;

public class LineMapTests
{
    private static LineMap Map(string old, string now) => new(old.Split('\n'), now.Split('\n'));

    [Test]
    public void LinesFollowWhatWasInsertedAboveThem()
    {
        var map = Map("ai.Move(1f, A);\nai.Move(1f, B);", "// new\nai.Move(1f, C);\nai.Move(1f, A);\nai.Move(1f, B);");
        Assert.That(map.Follow(1), Is.EqualTo(new[] { 3 }));
        Assert.That(map.Follow(2), Is.EqualTo(new[] { 4 }));
    }

    [Test]
    public void CopiesOfALineFollowTheirNeighbours()
    {
        const string old = "void One()\nai.Move(at, Wait);\nvoid Two()\nai.Move(at, Wait);";
        var map = Map(old, "void Zero()\n" + old);
        Assert.That(map.Follow(2), Is.EqualTo(new[] { 3 }));
        Assert.That(map.Follow(4), Is.EqualTo(new[] { 5 }));
        Assert.That(map.Certain(4), Is.True);
    }

    [Test]
    public void ACopyAddedBesideTheLineLeavesBothOpen()
    {
        var map = Map("ai.Move(1f, A);\nai.Move(at, Wait);\nai.Move(9f, B);", "ai.Move(1f, A);\nai.Move(at, Wait);\nai.Move(at, Wait);\nai.Move(9f, B);");
        Assert.That(map.Follow(2), Is.EquivalentTo(new[] { 2, 3 }));
        Assert.That(map.Certain(2), Is.False);
    }

    [Test]
    public void ACallMovedToAnotherMethodIsFound()
    {
        var map = Map("ai.Move(5f, LeaveTheRing);\nai.Move(7f, A);\nai.Move(8f, B);", "ai.Move(7f, A);\nai.Move(8f, B);\nvoid Rings()\nai.Move(5f, LeaveTheRing);");
        Assert.That(map.Follow(1), Is.EqualTo(new[] { 4 }));
        Assert.That(map.Certain(1), Is.True);
    }

    [Test]
    public void ARewrittenCallIsTheOneThatKeepsItsMethod()
    {
        var map = Map("ai.Move(1f, A);\nai.Move(5f, SoakTowers, jitter: 0f);\nai.Move(9f, B);",
            "ai.Move(1f, A);\nai.Move(4f, TanksWait, jitter: 0f);\nai.Move(Lpdu ? 5.4f : 5.2f, SoakTowers, jitter: 0f);\nai.Move(9f, B);");
        Assert.That(map.Follow(2), Is.EqualTo(new[] { 3 }));
    }

    [Test]
    public void ARenamedMethodKeepsItsCall()
    {
        var map = Map("ai.Move(1f, A);\nai.Move(AfterStorm, FarHealersMoveUpTowardsTheirTank);\nai.Move(9f, B);",
            "ai.Move(1f, A);\nai.Move(AfterStorm, WaitOutsideTheSecondRing);\nai.Move(AfterStorm, FarSupportsMoveUpTowardsTheirPartner);\nai.Move(9f, B);");
        Assert.That(map.Follow(2)[0], Is.EqualTo(3));
    }

    [Test]
    public void ARemovedCallDoesNotTakeItsNeighboursRewrite()
    {
        var map = Map("ai.Move(5f, Gone);\nai.Move(6f, SoakTowers);", "ai.Move(6.5f, SoakTowers);");
        Assert.That(map.Follow(1), Is.Empty);
        Assert.That(map.Follow(2), Is.EqualTo(new[] { 1 }));
    }
}
