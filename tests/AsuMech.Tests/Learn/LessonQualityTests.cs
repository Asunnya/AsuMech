using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Learn;
using AsuMech.Learn.Toolbox;
using AsuMech.Learn.Tools;
using AsuMech.Scenarios;
using AsuMech.Tests.Learn.Tools;
using NUnit.Framework;

namespace AsuMech.Tests.Learn;

// The gates that keep the Learn content from regressing: no lesson disappears, step keys still
// point at the strat lines they were cut from, a toolbox plan still agrees with its strat about as
// well as when the lesson was authored, and pinning a roll never shifts another.
public class LessonQualityTests
{
    private static readonly ScenarioCatalog Catalog = ScenarioCatalog.Create();

    // The repo root, for the strat sources and the baseline files beside this test.
    private static string RepoRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AsuMech.sln"))) dir = dir.Parent;
            return dir?.FullName ?? throw new InvalidOperationException("AsuMech.sln not found above the test binaries");
        }
    }

    private static string Baseline(string name) => Path.Combine(RepoRoot, "tests", "AsuMech.Tests", "Learn", name);

    [Test]
    public void NoLessonInTheBaselineDisappeared()
    {
        var baseline = File.ReadAllLines(Baseline("lessons-baseline.txt")).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('\t')).ToList();
        var missing = baseline.Where(b => !LessonLoader.All.Any(l => l.Scenario == b[0] && l.Strat == b[1])).Select(b => $"{b[0]} / {b[1]}").ToList();
        Assert.That(missing, Is.Empty, "a lesson in lessons-baseline.txt is gone; restore it or run `status --write-baseline` on purpose");
        Assert.That(baseline, Is.Not.Empty);
    }

    // "VowTarget": a State member's name. The three letters before the second capital let "AoEs" through.
    private static readonly System.Text.RegularExpressions.Regex CodeName = new(@"\b[A-Z][a-z]{2,}(?:[A-Z][a-z]+)+\b");

    // The key's line in the strat source holds the call the step was cut from (its time literal);
    // a strat edit that moves lines shows up here, and `rekey` follows the lines.
    // The draft chain's stand-in for a rule it couldn't read off the rolls; players see it as is.
    // Lessons still carrying it are listed in placeholder-rules-left.txt, which may only shrink.
    [Test]
    public void NoLessonShowsTheDraftPlaceholderRule()
    {
        static bool IsPlaceholder(string text) => text.Contains("Read the strat's") || text.Contains("rolls alone don't show") || (text.StartsWith("Depends on ") && text.Contains('→')) || CodeName.IsMatch(text);
        var left = File.ReadAllLines(Baseline("placeholder-rules-left.txt")).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('\t')).ToList();
        bool Listed(Lesson l) => left.Any(b => b[0] == l.Scenario && b[1] == l.Strat);
        var carrying = LessonLoader.All.Where(l => LessonTextTests.Texts(l).Any(t => IsPlaceholder(t.Text))).ToList();
        var bad = carrying.Where(l => !Listed(l) || LessonTextTests.Texts(l).Any(t => t.Text.Contains("Read the strat's")))
            .SelectMany(l => LessonTextTests.Texts(l).Where(t => IsPlaceholder(t.Text)).Select(t => t.Where)).ToList();
        Assert.That(bad, Is.Empty, "write the strat's real rule instead of the draft placeholder:\n" + string.Join("\n", bad));
        var cleaned = left.Where(b => !carrying.Any(l => l.Scenario == b[0] && l.Strat == b[1])).Select(b => $"{b[0]} / {b[1]}").ToList();
        Assert.That(cleaned, Is.Empty, "no placeholder left in these; drop them from placeholder-rules-left.txt");
    }

    [Test]
    public void StepKeysStillPointAtTheirStratLines()
    {
        var sources = Directory.EnumerateFiles(Path.Combine(RepoRoot, "AsuMech", "Scenarios"), "*.cs", SearchOption.AllDirectories)
            .ToDictionary(Path.GetFileNameWithoutExtension, f => f);
        foreach (var (name, file) in LessonHistory.NestedStratClasses(sources.Values.ToList())) sources.TryAdd(name, file);
        var stale = new List<string>();
        foreach (var lesson in LessonLoader.All)
        foreach (var step in lesson.Steps)
        {
            if (step.Key.Line is not { } line) continue;
            if (!sources.TryGetValue(step.Key.Cls, out var file)) { stale.Add($"{lesson.Scenario}: no source file named {step.Key.Cls}.cs"); continue; }
            var time = step.Key.Time ?? step.Key.From;
            var literal = time?.ToString("0.##", CultureInfo.InvariantCulture);
            // A subclass that overrides only the position function is keyed by its own name, while the
            // Move call sits on the base strat's line.
            var text = LineAt(file, line);
            if (text is null) { stale.Add($"{lesson.Scenario}: {step.Key.Cls}.cs has no line {line}"); continue; }
            if (!HoldsLiteral(text, literal) && LineAt(BaseFile(file, sources), line) is { } baseText && HoldsLiteral(baseText, literal)) continue;
            // A call whose time is computed (bait - 3f) cannot be checked for its literal; it still has to be a call.
            var holdsLiteral = HoldsLiteral(text, literal);
            if (!holdsLiteral && !LessonRekey.MayBeCallOf(text, step.Key))
                stale.Add($"{lesson.Scenario} / {lesson.Strat}: {step.Key.Cls}.cs:{line} no longer holds {literal} ({text.Trim()})");
        }
        Assert.That(stale, Is.Empty, "run: rekey-all --write");
    }

    public static IEnumerable<TestCaseData> EveryLesson()
        => LessonLoader.All.Select(l => new TestCaseData(l.Scenario, l.Strat).SetName($"StepKeysRunAtTheirTimes({l.Scenario},{l.Strat})"));

    // A computed time has no literal to check, so a key one call off only shows in a run.
    [TestCaseSource(nameof(EveryLesson))]
    public void StepKeysRunAtTheirTimes(string scenarioName, string strat)
    {
        var scenario = Catalog.Scenarios.Single(s => s.GetType().Name == scenarioName);
        var stratIndex = scenario.AiStrats.ToList().FindIndex(a => a.Name == strat);
        var lesson = LessonLoader.For(scenario, scenario.AiStrats[stratIndex])!;
        var orders = new List<DumpedOrder>();
        foreach (var role in new[] { PartyRole.MainTank, PartyRole.RegenHealer })
        {
            var sink = new Sink(1, orders);
            ScenarioRun.Execute(scenario.GetType(), stratIndex, 1, new ScenarioRunOptions { PlayerRole = role, WriteArtifactsOnFailure = false, Probe = p => p.World.Guidance ??= sink });
        }
        var misplaced = LessonRekey.Misplaced(lesson, new OrderDump(scenarioName, strat, stratIndex, orders)).Select(m => $"\"{m.Step.Title}\" is on line {m.Step.Key.Line}, its call is line {m.Line}").ToList();
        Assert.That(misplaced, Is.Empty, "run: rekey --lesson <file>\n" + string.Join("\n", misplaced));
    }

    // What rekey-all does without its recordings: nothing to move, nothing left open, and no step
    // sharing the key of a call that has no step. Also without history, as in a shallow clone.
    [TestCase(true)]
    [TestCase(false)]
    public void RekeyAllChangesNothing(bool withHistory)
    {
        var history = new LessonHistory(RepoRoot);
        var maps = new LineMapCache();
        var wrong = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(RepoRoot, "AsuMech", "Learn", "Lessons"), "*.json", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(file).Equals(Glossary.FileName, StringComparison.OrdinalIgnoreCase)) continue;
            var lesson = LessonLoader.Parse(File.ReadAllText(file));
            var name = Path.GetFileName(file);
            wrong.AddRange(LessonRekey.Follow(lesson, withHistory ? history.Versions(file, lesson) : [], history.StratFiles, null, maps).Steps
                .Where(s => s.Moved || s.Status != RekeyStatus.Followed).Select(s => $"{name} step {s.Index} \"{s.Step.Title}\" line {s.Step.Key.Line}: {(s.Moved ? $"now line {s.Key.Line}" : $"{s.Status}, {s.Note}")}"));
            wrong.AddRange(LessonRekey.UnclaimedTwins(lesson, history.StratFiles).Select(t => $"{name}: two steps on line {t.Key.Line}, none on line {t.Line} ({t.Text})"));
        }
        Assert.That(wrong, Is.Empty, "run: rekey-all --write\n" + string.Join("\n", wrong));
    }

    private static string? LineAt(string? file, int line)
    {
        if (file is null) return null;
        var lines = File.ReadAllLines(file);
        return line >= 1 && line <= lines.Length ? lines[line - 1] : null;
    }

    private static string? BaseFile(string file, Dictionary<string, string> sources)
    {
        var match = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(file), @"class\s+\w+(?:\([^)]*\))?\s*:\s*(\w+)");
        return match.Success && sources.TryGetValue(match.Groups[1].Value, out var baseFile) ? baseFile : null;
    }

    private static bool HoldsLiteral(string text, string? literal) => literal != null && LessonSkeleton.HoldsLiteral(text, literal);

    public static IEnumerable<TestCaseData> LessonsWithAResidual()
        => LessonLoader.All.SelectMany(l => l.Toolboxes.Select((t, i) => (Lesson: l, Link: t, Index: i))).Where(x => x.Link is { ExampleSeed: not null, Residual: not null })
            .Select(x => new TestCaseData(x.Lesson.Scenario, x.Lesson.Strat, x.Index).SetName($"ToolboxStillAgrees({x.Lesson.Scenario},{x.Lesson.Strat}{(x.Index > 0 ? $",{x.Index}" : "")})"));

    // The plan's example seed, every role: the mean residual over the aligned steps may not grow by
    // more than a metre past what the author saw.
    [TestCaseSource(nameof(LessonsWithAResidual))]
    public void ToolboxStillAgreesAsWellAsWhenAuthored(string scenarioName, string strat, int toolbox)
    {
        var scenario = Catalog.Scenarios.Single(s => s.GetType().Name == scenarioName);
        var stratIndex = scenario.AiStrats.ToList().FindIndex(a => a.Name == strat);
        var lesson = LessonLoader.For(scenario, scenario.AiStrats[stratIndex])!;
        var link = lesson.Toolboxes.ElementAt(toolbox);
        var plan = ToolboxPlans.Load(link.PlanId);
        Assert.That(plan, Is.Not.Null, $"plan {link.PlanId} is not embedded");
        var seed = link.ExampleSeed!.Value;
        var orders = new List<DumpedOrder>();
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            var sink = new Sink(seed, orders);
            ScenarioRun.Execute(scenario.GetType(), stratIndex, seed, new ScenarioRunOptions
            {
                PlayerRole = role, WriteArtifactsOnFailure = false,
                Overrides = lesson.Example is { Count: > 0 } example ? o => ExampleOverrides.Apply(o, example) : null,
                Probe = p => p.World.Guidance ??= sink,
            });
        }
        var dump = new OrderDump(scenarioName, strat, stratIndex, orders);
        var report = ToolboxOracle.Check(plan!, lesson, link, dump);
        var mean = report.Steps.Count == 0 ? 0f : report.TotalResidual / report.Steps.Count;
        Assert.That(mean, Is.LessThanOrEqualTo(link.Residual!.Value + 1f), $"authored at {link.Residual:F1} m, now {mean:F1} m: {string.Join("; ", report.Disagreements.Select(d => $"{d.Label} {d.Residual:F1} m"))}");
    }

    private sealed class Sink(int seed, List<DumpedOrder> into) : IPlayerGuidanceSink
    {
        public void OnMove(GuidanceOrder order) => into.Add(DumpedOrder.Of(order, seed));
    }

    public static IEnumerable<TestCaseData> ScenariosWithOverrides()
        => Catalog.Scenarios.Where(s => s.AiStrats.Count > 0 && s.SettingsOverrides != null)
            .Select(s => new TestCaseData(s.GetType()).SetName($"PinsDoNotShiftOtherRolls({s.GetType().Name})"));

    // A State that short-circuits its draw on a pin shifts the seed's other rolls; the ones known to
    // (overrides-known-shifts.txt) wait for their owner, any other is a regression.
    [TestCaseSource(nameof(ScenariosWithOverrides))]
    public void PinsDoNotShiftOtherRolls(Type scenarioType)
    {
        var known = File.ReadAllLines(Baseline("overrides-known-shifts.txt")).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('\t')).ToList();
        var report = OverridesCheck.Run(scenarioType);
        var shifting = report.Rows.Where(r => r.Status == PinStatus.Shifts).Select(r => r.Roll).ToList();
        var knownHere = known.Where(k => k[0] == scenarioType.Name).Select(k => k[1]).ToList();
        Assert.That(shifting.Except(knownHere), Is.Empty, report.Table());
        Assert.That(knownHere.Except(shifting), Is.Empty, $"{scenarioType.Name}: a known shift is gone; drop it from overrides-known-shifts.txt");
    }

    [Test]
    public void MetricsPrint()
    {
        TestContext.Out.WriteLine(LearnStatus.Metrics(LessonLoader.All));
    }
}
