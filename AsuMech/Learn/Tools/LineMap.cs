using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AsuMech.Learn.Tools;

// Where the lines of one version of a source file went in another. More than one line for a call
// means the two versions alone cannot tell which it is.
public sealed class LineMap
{
    private const int CallWeight = 10;
    private const float SameGapScore = 0.25f;
    private const float AnywhereScore = 0.5f;
    private const float ClearLead = 0.1f;
    private const float NumberWeight = 0.5f;

    private readonly string[] old;
    private readonly string[] now;
    private readonly bool identical;
    // Best alignment weight of old[..i] with now[..j], and of old[i..] with now[j..].
    private readonly int[,] head = new int[0, 0];
    private readonly int[,] tail = new int[0, 0];
    private readonly int[] nowOf = [];
    private readonly int[] oldOf = [];
    private readonly Dictionary<string, int> tokenCount = [];

    public LineMap(IEnumerable<string> oldLines, IEnumerable<string> nowLines)
    {
        old = oldLines.Select(l => l.Trim()).ToArray();
        now = nowLines.Select(l => l.Trim()).ToArray();
        identical = old.SequenceEqual(now);
        if (identical) return;

        int n = old.Length, m = now.Length;
        var ids = new Dictionary<string, int>();
        int Id(string line) => ids.TryGetValue(line, out var id) ? id : ids[line] = ids.Count;
        var a = old.Select(Id).ToArray();
        var b = now.Select(Id).ToArray();
        var weight = old.Select(Weight).ToArray();
        head = new int[n + 1, m + 1];
        tail = new int[n + 1, m + 1];
        for (var i = 1; i <= n; i++)
        for (var j = 1; j <= m; j++)
        {
            var best = Math.Max(head[i - 1, j], head[i, j - 1]);
            head[i, j] = a[i - 1] == b[j - 1] ? Math.Max(best, head[i - 1, j - 1] + weight[i - 1]) : best;
        }
        for (var i = n - 1; i >= 0; i--)
        for (var j = m - 1; j >= 0; j--)
        {
            var best = Math.Max(tail[i + 1, j], tail[i, j + 1]);
            tail[i, j] = a[i] == b[j] ? Math.Max(best, tail[i + 1, j + 1] + weight[i]) : best;
        }

        nowOf = Enumerable.Repeat(-1, n).ToArray();
        oldOf = Enumerable.Repeat(-1, m).ToArray();
        for (int i = 0, j = 0; i < n && j < m;)
        {
            if (old[i] == now[j] && tail[i, j] == tail[i + 1, j + 1] + Weight(old[i])) { nowOf[i] = j; oldOf[j] = i; i++; j++; }
            else if (tail[i + 1, j] >= tail[i, j + 1]) i++;
            else j++;
        }
        foreach (var token in old.Concat(now).SelectMany(l => Tokens(l).Distinct()))
            tokenCount[token] = tokenCount.GetValueOrDefault(token) + 1;
    }

    // Lines in the new version the old line may be now, the likeliest first; 1-based.
    public IReadOnlyList<int> Follow(int line)
    {
        var i = line - 1;
        if (i < 0 || i >= old.Length) return [];
        if (identical) return [line];

        var same = Enumerable.Range(0, now.Length).Where(j => now[j] == old[i]).ToList();
        if (same.Count == 1 && old.Count(l => l == old[i]) == 1) return [same[0] + 1];

        var aligned = same.Where(j => head[i, j] + Weight(old[i]) + tail[i + 1, j + 1] == tail[0, 0]).ToList();
        if (aligned.Count == 1 && !MayBeUnaligned(i)) return [aligned[0] + 1];
        if (aligned.Count > 0)
            return aligned.Concat(same.Where(j => oldOf[j] < 0)).Distinct().OrderBy(j => j == nowOf[i] ? 0 : 1).ThenBy(j => j).Select(j => j + 1).ToList();

        var moved = same.Where(j => oldOf[j] < 0).ToList();
        return moved.Count > 0 ? moved.Select(j => j + 1).ToList() : Edited(i);
    }

    // False when the pair of versions leaves more than one place for the line, or a place and none.
    public bool Certain(int line)
    {
        if (identical) return true;
        var i = line - 1;
        if (i < 0 || i >= old.Length || Follow(line).Count != 1) return false;
        var same = now.Count(l => l == old[i]);
        return same == 0 || old.Count(l => l == old[i]) == 1 || (nowOf[i] >= 0 && !MayBeUnaligned(i));
    }

    private bool MayBeUnaligned(int i)
    {
        for (var j = 0; j <= now.Length; j++)
            if (head[i, j] + tail[i + 1, j] == tail[0, 0]) return true;
        return false;
    }

    // The line's text is gone: the rewritten call beside its old neighbours, or a close one elsewhere.
    private List<int> Edited(int i)
    {
        var before = i - 1;
        while (before >= 0 && nowOf[before] < 0) before--;
        var after = i + 1;
        while (after < old.Length && nowOf[after] < 0) after++;
        var from = before < 0 ? 0 : nowOf[before] + 1;
        var to = after >= old.Length ? now.Length : nowOf[after];

        var gap = Enumerable.Range(from, Math.Max(0, to - from)).ToList();
        var near = Closest(i, gap, SameGapScore);
        return near.Count > 0 ? near : Closest(i, Enumerable.Range(0, now.Length).ToList(), AnywhereScore);
    }

    private List<int> Closest(int i, List<int> among, float atLeast)
    {
        var scored = among.Where(j => oldOf[j] < 0 && LessonSkeleton.LooksLikeCall(now[j]))
            .Select(j => (Line: j, Score: Score(old[i], now[j])))
            .Where(c => c.Score >= atLeast && !BelongsToAnotherLine(i, c.Line, c.Score))
            .OrderByDescending(c => c.Score).ToList();
        return scored.Where(c => c.Score > scored[0].Score - ClearLead).Select(c => c.Line + 1).ToList();
    }

    private bool BelongsToAnotherLine(int i, int j, float score)
    {
        for (var other = 0; other < old.Length; other++)
            if (other != i && nowOf[other] < 0 && Score(old[other], now[j]) > score) return true;
        return false;
    }

    // Shared tokens, the rare ones (a method's name, a time) counting more than the call's boilerplate.
    private float Score(string a, string b)
    {
        var left = Tokens(a).Distinct().ToList();
        var right = Tokens(b).Distinct().ToList();
        var total = left.Sum(TokenWeight) + right.Sum(TokenWeight);
        return total <= 0f ? 0f : 2f * left.Intersect(right).Sum(TokenWeight) / total;
    }

    private float TokenWeight(string token)
        => (char.IsDigit(token[0]) ? NumberWeight : 1f) / Math.Max(1, tokenCount.GetValueOrDefault(token));

    // Names whole and by word: a renamed method usually keeps most of its words.
    private static IEnumerable<string> Tokens(string text)
        => Regex.Matches(text, @"[A-Za-z_]\w*|\d+(?:\.\d+)?").Select(m => m.Value)
            .SelectMany(name => Regex.Matches(name, @"[A-Z][a-z]+").Select(w => w.Value).Prepend(name)).Distinct();

    // Braces and blank lines repeat everywhere, so they may not outweigh a call.
    private static int Weight(string text) => text.Any(char.IsLetterOrDigit) ? CallWeight : 1;
}
