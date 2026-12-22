using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace AsuMech.Learn.Tools;

public enum RekeyStatus
{
    Followed,
    // Two or more calls fit and nothing tells them apart.
    Ambiguous,
    // No call left for the step.
    Orphan,
}

// Triggered: whether the recording ran the step's call; null without a recording.
public sealed record RekeyedStep(int Index, LessonStep Step, LessonStepKey Key, RekeyStatus Status, bool? Triggered,
    IReadOnlyList<LessonStepKey> Candidates, string? Note = null)
{
    public bool Moved => Key != Step.Key;
}

// The key a step had in some version, and that version's strat files by name (without extension).
public sealed record KeyedVersion(string Name, LessonStepKey Key, Func<string, string[]?> File);

public sealed record RekeyResult(IReadOnlyList<RekeyedStep> Steps)
{
    public IEnumerable<RekeyedStep> Of(RekeyStatus status) => Steps.Where(s => s.Status == status);
    public IEnumerable<RekeyedStep> Untriggered => Steps.Where(s => s.Status == RekeyStatus.Followed && s.Triggered == false && !s.Step.Skip);
    public int Moved => Steps.Count(s => s.Moved);

    // The likeliest candidate for every ambiguous step.
    public RekeyResult Forced() => LessonRekey.WithoutNewSharedKeys(Steps.Select(s =>
        s.Status == RekeyStatus.Ambiguous && s.Candidates.Count > 0 ? s with { Key = s.Candidates[0], Status = RekeyStatus.Followed, Triggered = null } : s).ToList());
}

// Moves a lesson's step keys to where their calls are after a strat edit. The strat file as it was
// when the lesson was last keyed says which call each key meant; times only decide without it, or
// between copies of the same line.
public static class LessonRekey
{
    public const float TimeSlack = 0.006f;

    // `files`: the strat class's file and its base classes' files, as they are now.
    public static RekeyResult Follow(Lesson lesson, IReadOnlyList<KeyedVersion?> versions, Func<string, IReadOnlyList<(string Name, string[] Lines)>> files,
        OrderDump? dump, LineMapCache? maps = null)
    {
        maps ??= new LineMapCache();
        var steps = lesson.Steps.Select((step, i) =>
        {
            var version = i < versions.Count ? versions[i] : null;
            var key = version?.Key ?? step.Key;
            var orders = dump?.Orders.Where(o => o.Cls == key.Cls).ToList();
            var none = new RekeyedStep(i, step, step.Key, RekeyStatus.Orphan, dump is null ? null : false, []);
            if (key.Line is not { } line)
                return orders is null || orders.Any(o => key.Matches(o.Key))
                    ? none with { Status = RekeyStatus.Followed, Triggered = orders is null ? null : true }
                    : none with { Note = "it has no line and no order at its time" };

            var sources = files(key.Cls);
            if (sources.Count == 0) return none with { Note = $"no source file named {key.Cls}.cs" };
            return (version is null ? null : FromVersion(none, key, line, version, lesson, sources, orders, maps))
                   ?? FromTimes(none, key, line, lesson, sources, orders, version?.Name);
        }).ToList();
        return WithoutNewSharedKeys(steps);
    }

    private static RekeyedStep? FromVersion(RekeyedStep step, LessonStepKey key, int line, KeyedVersion version, Lesson lesson,
        IReadOnlyList<(string Name, string[] Lines)> sources, List<DumpedOrder>? orders, LineMapCache maps)
    {
        var recorded = orders?.Select(SourceName).Distinct().ToList();
        var then = sources.Where(s => recorded is not { Count: > 0 } || recorded.Contains(s.Name))
            .Select(s => (s.Name, Now: s.Lines, Then: version.File(s.Name)))
            .Where(s => s.Then is { } lines && line >= 1 && line <= lines.Length)
            .Select(s => (s.Name, s.Now, Then: s.Then!)).ToList();
        var at = then.FindIndex(s => HoldsTime(s.Then[line - 1], key));
        if (at < 0) at = then.FindIndex(s => MayBeCallOf(s.Then[line - 1], key));
        if (at < 0) return null;

        var (name, now, old) = then[at];
        var map = maps.Between(version.Name, name, old, now);
        var lines = map.Follow(line).ToList();
        if (lines.Count == 0) return step with { Note = $"its call is gone since {version.Name}: {old[line - 1].Trim()}" };
        if (!map.Certain(line) && orders != null)
        {
            var running = lines.Where(l => orders.Any(o => o.Line == l && SourceName(o) == name && key.Matches(o.Key))).ToList();
            if (running.Count == 1) return Timed(step, key, running[0], old[line - 1], now, name, orders, lesson, changed: true);
        }
        if (!map.Certain(line))
            return step with { Status = RekeyStatus.Ambiguous, Candidates = lines.Select(l => key with { Line = l }).ToList(), Note = $"several lines fit {old[line - 1].Trim()}" };
        return Timed(step, key, lines[0], old[line - 1], now, name, orders, lesson, changed: !old.Select(l => l.Trim()).SequenceEqual(now.Select(l => l.Trim())));
    }

    // The step's call is on `line`; its time follows the literal the call holds, else the recording.
    private static RekeyedStep Timed(RekeyedStep step, LessonStepKey key, int line, string? oldText, string[] now, string file, List<DumpedOrder>? orders, Lesson lesson, bool changed)
    {
        key = key with { Line = line };
        var done = step with { Key = key, Status = RekeyStatus.Followed };
        var times = orders?.Where(o => o.Line == line && SourceName(o) == file).Select(o => o.Time).Distinct().OrderBy(t => t).ToList();
        if (times != null && times.Any(t => MatchesTime(key, t))) return done with { Triggered = true };

        var text = now[line - 1];
        bool? ran = orders is null ? null : false;
        var elsewhere = orders is null ? [] : Unclaimed(lesson, key, orders.Where(o => o.Line != line && SourceName(o) == file));
        // The number may be there for something else, when the line runs at other times only.
        if (HoldsTime(text, key) && (times is not { Count: > 0 } || elsewhere.Count == 0)) return done with { Triggered = ran };
        if (oldText != null && key.Time is { } time)
        {
            var before = Numbers(oldText);
            var after = Numbers(text);
            var at = before.FindIndex(n => Same(n, time));
            if (at >= 0 && before.Count == after.Count && !Same(after[at], time))
                return done with { Key = key with { Time = after[at] }, Triggered = times?.Any(t => Same(t, after[at])), Note = "its time changed" };
        }
        if (orders is null) return done;

        if (times!.Count == 0)
            return elsewhere.Count == 0
                ? done with { Triggered = false }
                : step with { Status = RekeyStatus.Ambiguous, Candidates = [.. elsewhere.Select(l => key with { Line = l }), key], Note = $"line {line} never runs, and another call runs at its time" };

        var candidates = key.Time is null
            ? [times.Count == 1 ? key with { Time = times[0], From = null, To = null } : key with { Time = null, From = times[0], To = times[^1] }]
            : times.Select(t => key with { Time = t }).ToList();
        var edited = oldText is null || !Numbers(oldText).SequenceEqual(Numbers(text));
        if (edited && candidates.Count == 1 && elsewhere.Count == 0) return done with { Key = candidates[0], Triggered = true, Note = "its time changed" };
        // A computed time the line never ran at: another roll's, unless the strat was edited since or
        // the time is another call's.
        if (!changed && elsewhere.Count == 1) return done with { Key = key with { Line = elsewhere[0] }, Triggered = true, Note = $"line {line} never runs at its time" };
        candidates.InsertRange(0, elsewhere.Select(l => key with { Line = l }));
        return changed || elsewhere.Count > 0
            ? step with { Status = RekeyStatus.Ambiguous, Candidates = candidates, Note = $"line {line} runs, but never at its time" }
            : done with { Triggered = false };
    }

    // No version to follow: only a time that a single call holds is safe to move.
    private static RekeyedStep FromTimes(RekeyedStep step, LessonStepKey key, int line, Lesson lesson,
        IReadOnlyList<(string Name, string[] Lines)> sources, List<DumpedOrder>? orders, string? staleIn)
    {
        var stale = staleIn != null;
        var blind = stale ? $"its line was not its call in {staleIn} either, matched by time only" : "no earlier version to follow, matched by time only";
        var recorded = orders?.Where(o => MatchesTime(key, o.Time)).ToList() ?? [];
        var file = sources.FirstOrDefault(s => recorded.Any(o => SourceName(o) == s.Name));
        if (file.Lines is null) file = sources.FirstOrDefault(s => At(s.Lines, line) is { } t && HoldsTime(t, key));
        if (file.Lines is null) file = sources[0];

        var text = At(file.Lines, line);
        var holding = Enumerable.Range(1, file.Lines.Length).Where(l => HoldsTime(file.Lines[l - 1], key) && LessonSkeleton.LooksLikeCall(file.Lines[l - 1])).ToList();
        var running = recorded.Where(o => SourceName(o) == file.Name).Select(o => o.Line).Distinct().OrderBy(l => l).ToList();
        var both = holding.Intersect(running).ToList();
        var fits = both.Count > 0 ? both.Union(holding.Contains(line) ? [line] : []).OrderBy(l => l).ToList() : running.Count > 0 ? running : holding;
        // Unrecorded, a call that computes its time may be the step's: a helper runs it at the literal its caller holds.
        if (orders is null && text != null && !holding.Contains(line) && MayBeCallOf(text, key)) fits = [];

        // Steps at the same time: if one of them is off its line, the others may be off too.
        var siblings = lesson.Steps.Where(s => s.Key.Cls == key.Cls && s.Key.Time == key.Time && s.Key.From == key.From && s.Key.Line != null).Select(s => s.Key.Line!.Value).ToList();
        if (fits.Contains(line) && (fits.Count == 1 || siblings.All(fits.Contains)) || fits.Count == 1)
            return Timed(step, key, fits.Contains(line) ? line : fits[0], null, file.Lines, file.Name, orders, lesson, changed: true) with { Note = blind };
        if (fits.Count > 1)
        {
            var rank = siblings.Distinct().OrderBy(l => l).ToList().IndexOf(line);
            var likeliest = rank >= 0 && rank < fits.Count ? fits[rank] : fits.OrderBy(l => Math.Abs(l - line)).First();
            return step with
            {
                Status = RekeyStatus.Ambiguous, Note = blind,
                Candidates = fits.OrderBy(l => l == likeliest ? 0 : 1).Select(l => key with { Line = l }).ToList(),
            };
        }
        // Without a version a call at another literal may be this one with its time edited; with one it was already another's.
        var mayBe = text != null && (MayBeCallOf(text, key) || !stale && LessonSkeleton.LooksLikeCall(text) && orders?.Any(o => o.Line == line && SourceName(o) == file.Name) == true);
        if (mayBe) return Timed(step, key, line, null, file.Lines, file.Name, orders, lesson, changed: true) with { Note = blind };
        return step with { Note = "no call on its line and none at its time" };
    }

    // Two steps on one key would show the same text twice; only steps that shared theirs may.
    internal static RekeyResult WithoutNewSharedKeys(List<RekeyedStep> steps)
    {
        for (var again = true; again;)
        {
            again = false;
            foreach (var shared in steps.GroupBy(s => s.Key).Where(g => g.Select(s => s.Step.Key).Distinct().Count() > 1).ToList())
            {
                foreach (var s in shared.Where(s => s.Moved))
                {
                    steps[s.Index] = s with
                    {
                        Key = s.Step.Key, Status = RekeyStatus.Ambiguous, Candidates = s.Candidates.Count > 0 ? s.Candidates : [s.Key],
                        Note = $"would share its key with step {shared.First(o => o.Index != s.Index).Index}",
                    };
                    again = true;
                }
            }
        }
        return new RekeyResult(steps);
    }

    // Calls that run at the key's time and have no step of their own, nearest first.
    private static List<int> Unclaimed(Lesson lesson, LessonStepKey key, IEnumerable<DumpedOrder> orders)
        => orders.Where(o => key.Matches(o.Key) && !lesson.Steps.Any(s => s.Key.Line == o.Line && s.Key.Matches(o.Key)))
            .Select(o => o.Line).Distinct().OrderBy(l => Math.Abs(l - (key.Line ?? 0))).ToList();

    // Steps whose line runs only at other times, while a call without a step runs at theirs: enough
    // to know the key is wrong from a single seed.
    public static IEnumerable<(LessonStep Step, int Line)> Misplaced(Lesson lesson, OrderDump dump)
    {
        foreach (var step in lesson.Steps.Where(s => s.Key.Line != null))
        {
            var orders = dump.Orders.Where(o => o.Cls == step.Key.Cls).ToList();
            var own = orders.Where(o => o.Line == step.Key.Line).ToList();
            if (own.Count == 0 || own.Any(o => step.Key.Matches(o.Key))) continue;
            foreach (var line in Unclaimed(lesson, step.Key, orders).Take(1)) yield return (step, line);
        }
    }

    // Calls no step is keyed to, at the time of steps that share one key: one of those steps is
    // most likely that call's.
    public static IEnumerable<(LessonStepKey Key, int Line, string Text)> UnclaimedTwins(Lesson lesson, Func<string, IReadOnlyList<(string Name, string[] Lines)>> files, OrderDump? dump = null)
    {
        foreach (var key in lesson.Steps.GroupBy(s => s.Key).Where(g => g.Key.Line != null && g.Count() > 1).Select(g => g.Key))
        {
            var ran = dump?.Orders.Where(o => key.Matches(o.Key)).Select(o => o.Line).ToHashSet() ?? [];
            if (files(key.Cls).FirstOrDefault(f => At(f.Lines, key.Line!.Value) is { } t && MayBeCallOf(t, key)).Lines is not { } lines) continue;
            var literal = HoldsTime(lines[key.Line!.Value - 1], key);
            for (var line = 1; line <= lines.Length; line++)
                if ((ran.Contains(line) || literal && HoldsTime(lines[line - 1], key) && LessonSkeleton.LooksLikeCall(lines[line - 1]))
                    && !lesson.Steps.Any(s => s.Key.Cls == key.Cls && s.Key.Line == line))
                    yield return (key, line, lines[line - 1].Trim());
        }
    }

    // A call that holds the key's time, or computes it; an AiManager call at another literal is
    // another order's. A strat helper's literal may be shifted inside the helper.
    public static bool MayBeCallOf(string text, LessonStepKey key)
        => HoldsTime(text, key) || LessonSkeleton.LooksLikeCall(text) && !Regex.IsMatch(text, @"\b(ai\.\w+|Events\.Add)\(\s*\d+(\.\d+)?f?\s*,");

    private static bool Same(float a, float b) => Math.Abs(a - b) < TimeSlack;
    private static bool MatchesTime(LessonStepKey key, float time) => key.Matches(new(key.Cls, time, "", null));
    private static bool HoldsTime(string text, LessonStepKey key) => (key.Time ?? key.From) is { } time && Numbers(text).Any(n => Same(n, time));
    private static string SourceName(DumpedOrder order) => order.Source[..Math.Max(0, order.Source.LastIndexOf(':'))].Replace(".cs", "", StringComparison.Ordinal);
    private static string? At(string[] lines, int line) => line >= 1 && line <= lines.Length ? lines[line - 1] : null;

    public static List<float> Numbers(string text)
        => Regex.Matches(text, @"(?<![\w.])\d+(?:\.\d+)?").Select(m => float.Parse(m.Value, CultureInfo.InvariantCulture)).ToList();
}

// One alignment per strat file and version, for the steps and lessons that share it; only the last
// few, since each one is as large as the two files multiplied.
public sealed class LineMapCache
{
    private const int Kept = 3;
    private readonly List<(string Version, string File, string[] Now, LineMap Map)> maps = [];

    public LineMap Between(string version, string file, string[] old, string[] now)
    {
        var at = maps.FindIndex(m => m.Version == version && m.File == file && ReferenceEquals(m.Now, now));
        var found = at >= 0 ? maps[at] : (version, file, now, new LineMap(old, now));
        if (at >= 0) maps.RemoveAt(at);
        else if (maps.Count == Kept) maps.RemoveAt(0);
        maps.Add(found);
        return found.Item4;
    }
}
