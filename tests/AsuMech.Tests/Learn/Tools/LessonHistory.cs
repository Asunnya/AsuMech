using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AsuMech.Learn;
using AsuMech.Learn.Tools;

namespace AsuMech.Tests.Learn.Tools;

// Which version of the strat files a lesson's step keys were taken from, read from git. The repo's
// own files stand in for "now".
public sealed class LessonHistory
{
    private const string Scenarios = "AsuMech/Scenarios";

    private readonly string root;
    private readonly Dictionary<string, Dictionary<string, string>> stratPaths = [];
    private readonly Dictionary<(string Ref, string Path), string[]?> strats = [];
    private readonly Dictionary<string, string> filesNow;
    private readonly Dictionary<string, IReadOnlyList<(string, string[])>> now = [];

    // Why there is no history to follow, or null.
    public string? Unavailable { get; }

    public LessonHistory(string root)
    {
        this.root = root;
        filesNow = Directory.EnumerateFiles(Path.Combine([root, .. Scenarios.Split('/')]), "*.cs", SearchOption.AllDirectories)
            .GroupBy(f => Path.GetFileNameWithoutExtension(f)).ToDictionary(g => g.Key, g => g.First());
        foreach (var (name, file) in NestedStratClasses(filesNow.Values.ToList())) filesNow.TryAdd(name, file);
        Unavailable = Git("rev-parse", "--is-shallow-repository", "--show-prefix")?.Split('\n').Select(l => l.Trim()).ToArray() switch
        {
            null => "git or the repository is not available",
            ["true", ..] => "the clone is shallow",
            [_, { Length: > 0 }, ..] => $"{root} is not the top of the repository",
            _ => null,
        };
    }

    // The strat class's file and its base classes' files: an order of a subclass can sit on a line
    // of the base strat.
    public IReadOnlyList<(string Name, string[] Lines)> StratFiles(string cls)
    {
        if (now.TryGetValue(cls, out var known)) return known;
        var found = new List<(string, string[])>();
        for (var name = cls; name != null && filesNow.TryGetValue(name, out var file) && found.All(f => f.Item1 != Path.GetFileNameWithoutExtension(file));)
        {
            var text = File.ReadAllText(file);
            found.Add((Path.GetFileNameWithoutExtension(file), Lines(text)));
            var match = Regex.Match(text, $@"class\s+{Regex.Escape(name)}(?:\([^)]*\))?\s*:\s*(\w+)");
            name = match.Success ? match.Groups[1].Value : null;
        }
        return now[cls] = found;
    }

    // Per step, the version its key belongs to: the commit that last changed the lesson's keys, or
    // the one that had by `since` (whose keys are then taken too). Null for a step keyed in the working tree.
    public IReadOnlyList<KeyedVersion?> Versions(string lessonFile, Lesson lesson, string? since = null)
    {
        var none = new KeyedVersion?[lesson.Steps.Count];
        var path = Path.GetRelativePath(root, Path.GetFullPath(lessonFile)).Replace('\\', '/');
        if (since != null)
        {
            if (Unavailable != null) throw new InvalidOperationException($"--since needs the history: {Unavailable}");
            var then = LessonAt(since, path) ?? throw new ArgumentException($"no {path} at {since}");
            var from = KeyedIn(Commits(since, path), path, then) ?? since;
            return Pair(lesson, then).Select(s => s is null ? null : Version(from, s.Key)).ToList();
        }
        if (Unavailable != null) return none;

        var commits = Commits("HEAD", path);
        if (KeyedIn(commits, path, lesson) is { } commit) return lesson.Steps.Select(s => (KeyedVersion?)Version(commit, s.Key)).ToList();

        // Keys edited but not committed: the untouched ones are still the committed lesson's.
        if (LessonAt("HEAD", path) is not { } head || KeyedIn(commits, path, head) is not { } keyed) return none;
        return Pair(lesson, head).Zip(lesson.Steps, (was, step) => was?.Key == step.Key ? Version(keyed, step.Key) : null).ToList();
    }

    private List<string[]> Commits(string from, string path)
        => (Git("log", "--format=%H %P", from, "--", path) ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim().Split(' ')).ToList();

    private string? KeyedIn(List<string[]> commits, string path, Lesson lesson)
    {
        var keys = lesson.Steps.Select(s => s.Key).ToList();
        bool Has(string commit) => LessonAt(commit, path) is { } l && l.Steps.Select(s => s.Key).SequenceEqual(keys);
        return commits.FirstOrDefault(c => Has(c[0]) && !c.Skip(1).Any(Has))?[0];
    }

    private KeyedVersion Version(string commit, LessonStepKey key)
        => new(commit.Length == 40 ? commit[..8] : commit, key, file => StratAt(commit, file));

    // The same step in another version of the lesson: by place when none was added, else by title.
    private static List<LessonStep?> Pair(Lesson lesson, Lesson other)
    {
        if (lesson.Steps.Count == other.Steps.Count) return other.Steps.Cast<LessonStep?>().ToList();
        return lesson.Steps.Select(step =>
        {
            var here = lesson.Steps.Where(s => s.Title == step.Title).ToList();
            var there = other.Steps.Where(s => s.Title == step.Title).ToList();
            return here.Count == there.Count ? there[here.FindIndex(s => ReferenceEquals(s, step))] : null;
        }).ToList();
    }

    private Lesson? LessonAt(string commit, string path)
    {
        if (Git("show", $"{commit}:{path}") is not { } text) return null;
        try { return LessonLoader.Parse(text.TrimStart('﻿')); }
        catch (Exception e) when (e is JsonException or InvalidDataException) { return null; }
    }

    private string[]? StratAt(string commit, string name)
    {
        if (!stratPaths.TryGetValue(commit, out var paths))
            stratPaths[commit] = paths = (Git("ls-tree", "-r", "--name-only", commit, "--", Scenarios) ?? "").Split('\n').Select(l => l.Trim())
                .Where(l => l.EndsWith(".cs", StringComparison.Ordinal)).GroupBy(l => Path.GetFileNameWithoutExtension(l)).ToDictionary(g => g.Key, g => g.First());
        if (!paths.TryGetValue(name, out var path)) return null;
        if (!strats.TryGetValue((commit, path), out var lines))
            strats[(commit, path)] = lines = Git("show", $"{commit}:{path}") is { } text ? Lines(text) : null;
        return lines;
    }

    // A strat class nested in another strat's file is keyed by its own name, which no file has.
    public static IEnumerable<(string Name, string File)> NestedStratClasses(IEnumerable<string> files)
        => from file in files.Where(f => f.EndsWith("Ai.cs", StringComparison.Ordinal))
           from Match nested in Regex.Matches(File.ReadAllText(file), @"^ {4}(?:public |internal |private )?(?:sealed |static )?class (\w+)", RegexOptions.Multiline)
           select (nested.Groups[1].Value, file);

    private static string[] Lines(string text) => text.TrimStart('﻿').Split('\n').Select(l => l.TrimEnd('\r')).ToArray();

    private string? Git(params string[] args)
    {
        var info = new ProcessStartInfo("git")
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var a in (string[])["-C", root, .. args]) info.ArgumentList.Add(a);
        try
        {
            using var process = Process.Start(info)!;
            process.ErrorDataReceived += (_, _) => { };
            process.BeginErrorReadLine();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0 ? output : null;
        }
        catch (Win32Exception) { return null; }
    }
}
