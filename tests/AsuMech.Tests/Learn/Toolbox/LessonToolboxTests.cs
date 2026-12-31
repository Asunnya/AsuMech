using System.Collections.Generic;
using System.Linq;
using AsuMech.Learn;
using AsuMech.Learn.Tools;
using AsuMech.Learn.Toolbox;
using NUnit.Framework;

namespace AsuMech.Tests.Learn.Toolbox;

public class LessonToolboxTests
{
    private static LessonToolbox Link(Dictionary<string, int> steps, List<int>? pages = null) => new("x", [], steps, Pages: pages);

    [Test]
    public void ARolledKeyWinsOverThePlainOne()
    {
        var link = Link(new() { ["Ai@15.74"] = 0, ["Ai@15.74|AxeTrophyFirst=false"] = 1 });
        Assert.Multiple(() =>
        {
            Assert.That(link.PageFor("Ai@15.74", new Dictionary<string, string> { ["AxeTrophyFirst"] = "false" }), Is.EqualTo(1));
            Assert.That(link.PageFor("Ai@15.74", new Dictionary<string, string> { ["AxeTrophyFirst"] = "true" }), Is.EqualTo(0));
            Assert.That(link.PageFor("Ai@15.74", new Dictionary<string, string>()), Is.EqualTo(0));
        });
    }

    [Test]
    public void EveryRollOfAKeyMustMatch()
    {
        var link = Link(new() { ["Ai@1|A=1&B=2"] = 3 });
        Assert.Multiple(() =>
        {
            Assert.That(link.PageFor("Ai@1", new Dictionary<string, string> { ["A"] = "1", ["B"] = "2" }), Is.EqualTo(3));
            Assert.That(link.PageFor("Ai@1", new Dictionary<string, string> { ["A"] = "1", ["B"] = "3" }), Is.Null);
        });
    }

    [Test]
    public void AStepWithNoKeyKeepsThePage() => Assert.That(Link(new() { ["Ai@1"] = 2 }).PageFor("Ai@9", new Dictionary<string, string>()), Is.Null);

    [Test]
    public void ALongStepTurnsItsPagesWithTheClock()
    {
        var link = Link(new() { ["Ai@20-50"] = 3, ["Ai@20-50/40.7"] = 7, ["Ai@20-50/31.5"] = 5 });
        int? At(float now) => link.PageFor("Ai@20-50", new Dictionary<string, string>(), now);
        Assert.That(new[] { At(20f), At(31.4f), At(31.5f), At(40.6f), At(49f) }, Is.EqualTo(new int?[] { 3, 3, 5, 5, 7 }));
        Assert.That(link.Links("Ai@20-50"), Is.True);
    }

    [Test]
    public void StepsThatShareAnIdTakeThePageOfTheirLine()
    {
        var link = Link(new() { ["Ai@40-115"] = 19, ["Ai@40-115#107"] = 25 });
        Assert.Multiple(() =>
        {
            Assert.That(link.PageFor("Ai@40-115", new Dictionary<string, string>(), 50f, 107), Is.EqualTo(25));
            Assert.That(link.PageFor("Ai@40-115", new Dictionary<string, string>(), 50f, 113), Is.EqualTo(19));
        });
    }

    [Test]
    public void ALaterPartCanDependOnARollToo()
    {
        var link = Link(new() { ["Ai@1-9"] = 0, ["Ai@1-9/5"] = 1, ["Ai@1-9/5|A=true"] = 2 });
        int? At(float now, string a) => link.PageFor("Ai@1-9", new Dictionary<string, string> { ["A"] = a }, now);
        Assert.That(new[] { At(4f, "true"), At(5f, "true"), At(5f, "false") }, Is.EqualTo(new int?[] { 0, 2, 1 }));
    }

    [Test]
    public void ExtraPagesCanBePagedThrough()
        => Assert.That(Link(new() { ["Ai@1"] = 2 }, [4, 5]).AllPages.Order(), Is.EqualTo(new[] { 2, 4, 5 }));

    [Test]
    public void TheWrittenLessonCarriesOnlyTheAuthoredPages()
    {
        var json = LessonSkeleton.ToJson(new Lesson("S", "strat", [], [], Link(new() { ["Ai@1"] = 2 }, [4, 5])));
        Assert.Multiple(() =>
        {
            Assert.That(json, Does.Contain("\"pages\""));
            Assert.That(json, Does.Not.Contain("allPages"));
        });
    }
}
