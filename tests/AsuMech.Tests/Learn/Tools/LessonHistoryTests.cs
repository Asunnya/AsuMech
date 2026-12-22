using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using AsuMech.Learn;
using AsuMech.Learn.Tools;
using NUnit.Framework;

namespace AsuMech.Tests.Learn.Tools;

// A small repository per test: one strat, one lesson, and the edits between them.
public class LessonHistoryTests
{
    private const string Strat = "class XAi\nai.Move(1f, A);\nai.Move(5f, B);\nai.Move(5f, C);";

    private string root = null!;
    private string LessonPath => Path.Combine(root, "AsuMech", "Learn", "Lessons", "X.json");

    [SetUp]
    public void CreateRepository()
    {
        root = Directory.CreateTempSubdirectory("asumech-rekey-").FullName;
        Directory.CreateDirectory(Path.Combine(root, "AsuMech", "Scenarios", "X"));
        Directory.CreateDirectory(Path.GetDirectoryName(LessonPath)!);
        if (!Git("init", "-q")) Assert.Ignore("git is not installed");
        WriteStrat(Strat);
        WriteLesson("b", 3, 4);
        Commit();
    }

    [TearDown]
    public void DeleteRepository()
    {
        // Git marks its objects read-only, which Windows refuses to delete.
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(root, recursive: true);
    }

    [Test]
    public void KeysFollowFromTheCommitThatSetThemNotTheLastOneThatTouchedTheLesson()
    {
        WriteStrat("class XAi\nai.Move(5f, New);\nai.Move(1f, A);\nai.Move(5f, B);\nai.Move(5f, C);");
        Commit();
        WriteLesson("better words", 3, 4);
        Commit();
        Assert.That(Follow(), Is.EqualTo(new int?[] { 4, 5 }));
    }

    [Test]
    public void ARekeyThatWasNotCommittedYetIsNotMovedAgain()
    {
        WriteStrat("class XAi\nai.Move(5f, New);\nai.Move(1f, A);\nai.Move(5f, B);\nai.Move(5f, C);");
        WriteLesson("b", 4, 5);
        Assert.That(Follow(), Is.EqualTo(new int?[] { 4, 5 }));
    }

    [Test]
    public void SinceTakesTheKeysOfThatCommit()
    {
        Git("tag", "right");
        WriteStrat("class XAi\n\nai.Move(1f, A);\nai.Move(5f, B);\nai.Move(5f, C);");
        WriteLesson("b", 4, 4);
        Commit();
        Assert.That(Follow(), Is.EqualTo(new int?[] { 4, 4 }));
        Assert.That(Follow(since: "right"), Is.EqualTo(new int?[] { 4, 5 }));
    }

    [Test]
    public void WithoutARepositoryItSaysWhy()
    {
        var bare = Directory.CreateTempSubdirectory("asumech-norepo-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(bare, "AsuMech", "Scenarios"));
            var history = new LessonHistory(bare);
            Assert.That(history.Unavailable, Is.Not.Null);
            Assert.That(history.Versions(Path.Combine(bare, "X.json"), new Lesson("S", "A", [], [new LessonStep(new LessonStepKey("XAi", Time: 1f, Line: 1))])), Is.EqualTo(new KeyedVersion?[] { null }));
        }
        finally { Directory.Delete(bare, recursive: true); }
    }

    private int?[] Follow(string? since = null)
    {
        var history = new LessonHistory(root);
        var lesson = LessonLoader.Parse(File.ReadAllText(LessonPath));
        return LessonRekey.Follow(lesson, history.Versions(LessonPath, lesson, since), history.StratFiles, null).Steps.Select(s => s.Key.Line).ToArray();
    }

    private void WriteStrat(string text) => File.WriteAllText(Path.Combine(root, "AsuMech", "Scenarios", "X", "XAi.cs"), text);

    private void WriteLesson(string rule, params int[] lines)
        => File.WriteAllText(LessonPath, LessonSkeleton.ToJson(new Lesson("S", "A", [], lines.Select((l, i) => new LessonStep(new LessonStepKey("XAi", Time: 5f, Line: l), Title: $"step {i}", Rule: rule)).ToList())));

    private void Commit()
    {
        Git("add", "-A");
        Assert.That(Git("-c", "user.name=t", "-c", "user.email=t@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "--no-verify", "-m", "x"), Is.True);
    }

    private bool Git(params string[] args)
    {
        var info = new ProcessStartInfo("git") { UseShellExecute = false, CreateNoWindow = true };
        foreach (var a in (string[])["-C", root, .. args]) info.ArgumentList.Add(a);
        try
        {
            using var process = Process.Start(info)!;
            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }
}
