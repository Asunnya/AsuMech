using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AsuMech.Core.Game;
using AsuMech.Core.Native.Interfaces;

namespace AsuMech.Tests;

public enum ShapeKind { Circle, Cone, Rect, Donut, Cross }

// Circle(radius), Cone(radius, half angle in degrees), Rect(length, half width), Donut(inner, outer),
// Cross(length from centre, half width). A rect's length is front plus back: where it starts depends
// on who casts it, which the sim and the reference may place differently.
public sealed record AoeShape(ShapeKind Kind, float A, float B = 0f)
{
    public override string ToString() => Kind switch
    {
        ShapeKind.Circle => $"circle r{A:0.##}",
        ShapeKind.Cone => $"cone r{A:0.##} {B * 2:0.#}°",
        ShapeKind.Rect => $"rect {A:0.##}x{B * 2:0.##}",
        ShapeKind.Donut => $"donut {A:0.##}-{B:0.##}",
        _ => $"cross {A:0.##}x{B * 2:0.##}",
    };

    // Within a quarter yalm or 3%, and 1.5° for a cone.
    public bool Matches(AoeShape other)
        => Kind == other.Kind && Close(A, other.A, Kind == ShapeKind.Donut) && (Kind == ShapeKind.Circle || Close(B, other.B, Kind == ShapeKind.Cone));

    private static bool Close(float a, float b, bool angleOrInner)
        => MathF.Abs(a - b) <= (angleOrInner ? 1.5f : MathF.Max(0.25f, 0.03f * MathF.Max(a, b)));
}

public sealed record ReferenceShape(AoeShape Shape, string Source);

// The shape each action has in the reference module sources (datalogs/reference-shapes): a
// component's declaration that names actions and one literal shape, a class that names one action
// and builds one shape, or a line that does. Shapes built from expressions are left out.
public static class ReferenceShapes
{
    private static readonly Regex ClassStart = new(@"^\s*(?:public\s+|internal\s+|sealed\s+|abstract\s+|partial\s+)*class\s+(\w+)", RegexOptions.Multiline);
    private static readonly Regex AidRef = new(@"\bAID\.(\w+)");
    private static readonly Regex EnumAid = new(@"enum\s+AID\b[^{]*\{(?<body>[^}]*)\}", RegexOptions.Singleline);
    private static readonly Regex EnumEntry = new(@"^\s*(\w+)\s*=\s*(0x[0-9A-Fa-f]+|\d+)[^\S\n]*,?[^\S\n]*(?://(?<note>[^\n]*))?", RegexOptions.Multiline);
    private const string Num = @"(\d+(?:\.\d+)?)(?:\+R)?";
    private static readonly (Regex Pattern, Func<GroupCollection, AoeShape> Build)[] Notes =
    [
        (new($@"range {Num} circle"), g => new(ShapeKind.Circle, F(g[1]))),
        (new($@"range {Num} (\d+(?:\.\d+)?)-degree cone"), g => new(ShapeKind.Cone, F(g[1]), F(g[2]) / 2f)),
        (new($@"range {Num} width (\d+(?:\.\d+)?) rect"), g => new(ShapeKind.Rect, F(g[1]), F(g[2]) / 2f)),
        (new($@"range {Num} width (\d+(?:\.\d+)?) cross"), g => new(ShapeKind.Cross, F(g[1]), F(g[2]) / 2f)),
        (new(@"range (\d+(?:\.\d+)?)-(\d+(?:\.\d+)?) donut"), g => new(ShapeKind.Donut, F(g[1]), F(g[2]))),
    ];

    private static float F(Group g) => float.Parse(g.Value, CultureInfo.InvariantCulture);
    private static readonly Regex TypedField = new(@"AOEShape(Circle|Cone|Rect|Donut|Cross)\s+\w+\s*=\s*new\s*\(");
    private static readonly Regex Inline = new(@"new\s+AOEShape(Circle|Cone|Rect|Donut|Cross)\s*\(");

    public static string? Dir()
    {
        var env = Environment.GetEnvironmentVariable("ANOMECH_REFERENCE_SHAPES");
        if (!string.IsNullOrEmpty(env)) return Directory.Exists(env) ? env : null;
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AsuMech.sln"))) dir = dir.Parent;
        var repo = dir == null ? null : Path.Combine(dir.FullName, "datalogs", "reference-shapes");
        return repo != null && Directory.Exists(repo) ? repo : null;
    }

    private static Dictionary<uint, List<ReferenceShape>>? cache;

    public static Dictionary<uint, List<ReferenceShape>> Load(string root)
    {
        if (cache != null) return cache;
        var byId = new Dictionary<uint, List<ReferenceShape>>();
        var files = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains($"{Path.DirectorySeparatorChar}.git")).ToList();
        var texts = files.ToDictionary(f => f, File.ReadAllText);
        var aidsByDir = new Dictionary<string, Dictionary<string, uint>>();
        foreach (var (file, text) in texts)
            foreach (Match e in EnumAid.Matches(text))
            {
                var dir = Path.GetDirectoryName(file)!;
                if (!aidsByDir.TryGetValue(dir, out var map)) aidsByDir[dir] = map = [];
                foreach (Match m in EnumEntry.Matches(e.Groups["body"].Value))
                {
                    var v = m.Groups[2].Value;
                    var id = v.StartsWith("0x") ? Convert.ToUInt32(v, 16) : uint.Parse(v);
                    map.TryAdd(m.Groups[1].Value, id);
                    // The action list notes what the game showed: its range, and a cone's angle when known.
                    foreach (var (pattern, build) in Notes)
                        if (pattern.Match(m.Groups["note"].Value) is { Success: true } note)
                            Add(byId, id, build(note.Groups), $"{Label(root, file)}:{m.Groups[1].Value}");
                }
            }

        foreach (var (file, text) in texts)
        {
            if (Aids(aidsByDir, Path.GetDirectoryName(file)!, root) is not { } aids) continue;
            var label = Label(root, file);
            var starts = ClassStart.Matches(text).Cast<Match>().ToList();
            for (var i = 0; i < starts.Count; i++)
            {
                var body = text[starts[i].Index..(i + 1 < starts.Count ? starts[i + 1].Index : text.Length)];
                var source = $"{label}:{starts[i].Groups[1].Value}";
                var header = Header(body);
                if (Shapes(header).Distinct().ToList() is [var declared] && AidRef.Matches(header) is { Count: > 0 } named)
                    Add(byId, aids, named, declared, source);
                else if (Shapes(body).Distinct().ToList() is [var only] && AidRef.Matches(body).Select(r => r.Groups[1].Value).Distinct().Count() == 1)
                    Add(byId, aids, AidRef.Matches(body), only, source);
                else
                    foreach (var line in body.Split('\n'))
                        if (Shapes(line).Distinct().ToList() is [var one] && AidRef.Matches(line).Select(r => r.Groups[1].Value).Distinct().Count() == 1)
                            Add(byId, aids, AidRef.Matches(line), one, source);
            }
        }
        return cache = byId;
    }

    private static string Label(string root, string file)
    {
        var parts = Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar, '/');
        return $"{parts[0]}:{string.Join('/', parts[^2..])}";
    }

    private static void Add(Dictionary<uint, List<ReferenceShape>> byId, Dictionary<string, uint> aids, MatchCollection refs, AoeShape shape, string source)
    {
        foreach (var id in refs.Select(r => aids.TryGetValue(r.Groups[1].Value, out var v) ? v : 0u).Where(v => v != 0).Distinct())
            Add(byId, id, shape, source);
    }

    private static void Add(Dictionary<uint, List<ReferenceShape>> byId, uint id, AoeShape shape, string source)
    {
        if (!byId.TryGetValue(id, out var list)) byId[id] = list = [];
        if (!list.Any(s => s.Shape == shape && s.Source == source)) list.Add(new(shape, source));
    }

    // The declaration up to its body: a component's base call names its actions and shape there.
    private static string Header(string body)
    {
        var depth = 0;
        for (var i = 0; i < body.Length; i++)
        {
            var c = body[i];
            if (c == '(') depth++;
            else if (c == ')') depth--;
            else if (depth == 0 && c is '{' or ';') return body[..i];
        }
        return body;
    }

    // The nearest enclosing folder's AID enum.
    private static Dictionary<string, uint>? Aids(Dictionary<string, Dictionary<string, uint>> byDir, string dir, string root)
    {
        for (var d = dir; d != null && d.Length >= root.Length; d = Path.GetDirectoryName(d))
            if (byDir.TryGetValue(d, out var map)) return map;
        return null;
    }

    private static IEnumerable<AoeShape> Shapes(string text)
    {
        foreach (var regex in new[] { TypedField, Inline })
            foreach (Match m in regex.Matches(text))
                if (Args(text, m.Index + m.Length) is { } args && Build(m.Groups[1].Value, args) is { } shape)
                    yield return shape;
    }

    // The literal arguments of the call whose '(' ends at `open`; null if any is not a literal.
    private static List<float>? Args(string text, int open)
    {
        var depth = 1;
        var end = open;
        for (; end < text.Length && depth > 0; end++)
            depth += text[end] switch { '(' => 1, ')' => -1, _ => 0 };
        if (depth != 0) return null;
        var inner = text[open..(end - 1)];
        var parts = new List<string>();
        var level = 0;
        var start = 0;
        for (var i = 0; i < inner.Length; i++)
        {
            if (inner[i] == '(') level++;
            else if (inner[i] == ')') level--;
            else if (inner[i] == ',' && level == 0) { parts.Add(inner[start..i]); start = i + 1; }
        }
        parts.Add(inner[start..]);
        var values = new List<float>();
        foreach (var raw in parts.Select(p => p.Trim()).Where(p => p.Length > 0))
        {
            var p = raw.Contains(':') ? raw[(raw.IndexOf(':') + 1)..].Trim() : raw;
            if (p.StartsWith("invertForbiddenZone") || p is "true" or "false") continue;
            p = p.Replace(".Degrees()", "");
            p = p.TrimEnd('f', 'F', 'd', 'D');
            if (!float.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) return null;
            values.Add(v);
        }
        return values;
    }

    private static AoeShape? Build(string kind, List<float> a) => (kind, a.Count) switch
    {
        ("Circle", 1) => new(ShapeKind.Circle, a[0]),
        ("Cone", 2) => new(ShapeKind.Cone, a[0], a[1]),
        ("Rect", 2) => new(ShapeKind.Rect, a[0], a[1]),
        ("Rect", 3) => new(ShapeKind.Rect, a[0] + a[2], a[1]),
        ("Donut", 2) => new(ShapeKind.Donut, a[0], a[1]),
        ("Cross", 2) => new(ShapeKind.Cross, a[0], a[1]),
        _ => null,
    };

    // The sim's area for a query, with and without the caster's hitbox where the cast type adds it.
    public static IEnumerable<AoeShape> SimShapes(AoeQuery q)
    {
        if (Natives.Data.Action(q.ActionId) is not { } action) yield break;
        var castType = q.CastTypeOverride ?? action.CastType;
        var halfWidth = action.XAxisModifier > 0 ? action.XAxisModifier * 0.5f : action.EffectRange;
        var hitbox = castType.AddsCasterHitbox() ? q.CasterHitboxRadius : 0f;
        foreach (var range in hitbox > 0f ? new[] { action.EffectRange + hitbox, action.EffectRange } : [action.EffectRange])
        {
            AoeShape? shape = castType switch
            {
                CastType.Circle or CastType.Circle2 or CastType.Custom => new(ShapeKind.Circle, range),
                CastType.Cone or CastType.Cone2 => new(ShapeKind.Cone, range, (q.Size ?? MathF.PI / 6f) * 180f / MathF.PI),
                CastType.Rectangle or CastType.Rectangle2 => new(ShapeKind.Rect, range, halfWidth),
                CastType.Donut => new(ShapeKind.Donut, q.Size ?? 0f, range),
                CastType.Cross => new(ShapeKind.Cross, range, halfWidth),
                _ => null,
            };
            if (shape != null) yield return shape;
        }
    }
}
