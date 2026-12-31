using System.Linq;
using System.Text;
using AsuMech.Learn;
using AsuMech.Learn.Tools;
using NUnit.Framework;

namespace AsuMech.Tests.Learn.Tools;

public class LessonFileTests
{
    private const string Json = """
        {
          "strat": "NAUR (PF)", "scenario": "S",
          "sources": [ { "label": "Sanctity + 'dodges'", "url": "https://x/?a=1&b=2" } ],
          "steps": [
            { "title": "Don't go north + wait", "rule": "É <aqui>",
              "key": { "line": 10, "cls": "Ai", "time": 14.0 }, "skip": false },
            {
              "key": {
                "cls": "Ai",
                "from": 20,
                "to": 21.5,
                "line": 11
              },
              "rule": "r"
            }
          ],
          "toolbox": { "planId": "1", "steps": { "Ai@14": 0, "Ai@20-21.5": 1 } }
        }
        """;

    private static readonly LessonStepKey First = new("Ai", Time: 14f, Line: 10);
    private static readonly LessonStepKey Loop = new("Ai", From: 20f, To: 21.5f, Line: 11);

    private static string With(string json, params LessonStepKey[] keys) => Encoding.UTF8.GetString(LessonFile.WithKeys(Encoding.UTF8.GetBytes(json), keys));

    [Test]
    public void OnlyTheMovedLineChanges()
        => Assert.That(With(Json, First with { Line = 12 }, Loop), Is.EqualTo(Json.Replace("\"line\": 10", "\"line\": 12")));

    [Test]
    public void TheSameKeysLeaveTheFileAlone() => Assert.That(With(Json, First, Loop), Is.EqualTo(Json));

    [Test]
    public void AByteOrderMarkAndWindowsLineEndsStay()
    {
        var json = "﻿" + Json.ReplaceLineEndings("\r\n") + "\r\n";
        Assert.That(With(json, First, Loop with { Line = 13 }), Is.EqualTo(json.Replace("\"line\": 11", "\"line\": 13")));
    }

    [Test]
    public void ANewTimeAlsoRenamesTheToolboxStep()
        => Assert.That(With(Json, First with { Time = 14.25f }, Loop), Is.EqualTo(Json.Replace("14.0", "14.25").Replace("Ai@14\"", "Ai@14.25\"")));

    [Test]
    public void ANewTimeRenamesTheStepInEveryToolbox()
    {
        var json = Json.Replace("\"toolbox\"", "\"moreToolboxes\": [{ \"planId\": \"q\", \"roleMap\": {}, \"steps\": { \"Ai@14\": 3 } }],\n  \"toolbox\"");
        Assert.That(LessonLoader.Parse(With(json, First with { Time = 14.25f }, Loop)).MoreToolboxes!.Single().Steps.Keys, Is.EqualTo(new[] { "Ai@14.25" }));
    }

    [Test]
    public void LinksForPartOfAStepFollowItsNewTimeAndLine()
    {
        var json = Json.Replace("\"Ai@20-21.5\": 1", "\"Ai@20-21.5\": 1, \"Ai@20-21.5/21|A=1\": 2, \"Ai@20-21.5#11\": 3");
        var steps = LessonLoader.Parse(With(json, First, Loop with { To = 22f, Line = 13 })).Toolbox!.Steps.Keys;
        Assert.That(steps, Is.EqualTo(new[] { "Ai@14", "Ai@20-22", "Ai@20-22/21|A=1", "Ai@20-22#13" }));
    }

    [Test]
    public void ALoopThatBecameOneOrderKeepsItsIndentation()
    {
        var written = With(Json, First, new LessonStepKey("Ai", Time: 20.5f, Line: 11));
        Assert.That(written, Does.Contain("\"cls\": \"Ai\",\n        \"time\": 20.5,\n        \"line\": 11\n      }").Or.Contain("\"cls\": \"Ai\",\r\n        \"time\": 20.5,\r\n        \"line\": 11\r\n      }"));
        Assert.That(LessonLoader.Parse(written).Toolbox!.Steps.Keys, Is.EqualTo(new[] { "Ai@14", "Ai@20.5" }));
    }

    [Test]
    public void AWrittenLessonKeepsPlainCharacters()
    {
        var lesson = new Lesson("S", "A", [], [new LessonStep(First, Title: "Don't go north + wait")]);
        Assert.That(LessonSkeleton.ToJson(lesson), Does.Contain("Don't go north + wait"));
        Assert.That(LessonLoader.Parse(LessonSkeleton.ToJson(lesson)).Steps.Single().Title, Is.EqualTo("Don't go north + wait"));
    }
}
