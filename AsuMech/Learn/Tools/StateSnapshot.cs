using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Reflection;
using AsuMech.Scenarios;

namespace AsuMech.Learn.Tools;

// The scenario's rolled state as strings: every public member of each *State object the scenario
// holds, read by reflection so no scenario has to declare anything. Sim objects are skipped. A phase's
// rolls per mechanic (records nested in the State) are read too: "MirrorMirror.Pairs", counting
// the passes of one that repeats ("FulgentBlade2.Mirrored"), and just "Pairs" while no other holds a different one.
public static class StateSnapshot
{
    public static Dictionary<string, string> Of(object scenario)
    {
        var result = new Dictionary<string, string>();
        foreach (var field in scenario.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
        {
            if (!field.FieldType.Name.EndsWith("State", StringComparison.Ordinal)) continue;
            if (field.GetValue(scenario) is not { } state) continue;
            var type = state.GetType();
            var nested = new List<(string Name, string Roll, string Value)>();
            foreach (var p in type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(p => p.GetIndexParameters().Length == 0))
            {
                var value = Try(() => p.GetValue(state));
                if (p.PropertyType.DeclaringType == type && p.PropertyType.IsClass)
                {
                    if (value != null) nested.AddRange(Members(value).Select(m => (p.Name, m.Key, m.Value)));
                }
                else if (p.PropertyType.IsArray && p.PropertyType.GetElementType()!.DeclaringType == type)
                    nested.AddRange((value as Array ?? Array.Empty<object>()).Cast<object?>().SelectMany((v, i) => v is null ? [] : Members(v).Select(m => ($"{p.Name}{i + 1}", m.Key, m.Value))));
                else Add(result, p.Name, value);
            }
            foreach (var f in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
                Add(result, f.Name, Try(() => f.GetValue(state)));
            foreach (var (name, roll, value) in nested) result.TryAdd($"{name}.{roll}", value);
            foreach (var group in nested.GroupBy(n => n.Roll))
                if (group.Select(n => n.Value).Distinct().Count() == 1) result.TryAdd(group.Key, group.First().Value);
        }
        return result;
    }

    private static Dictionary<string, string> Members(object rolls)
    {
        var result = new Dictionary<string, string>();
        foreach (var p in rolls.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(p => p.GetIndexParameters().Length == 0))
            Add(result, p.Name, Try(() => p.GetValue(rolls)));
        return result;
    }

    private static object? Try(Func<object?> read)
    {
        try { return read(); }
        catch (TargetInvocationException) { return null; }
    }

    private static void Add(Dictionary<string, string> into, string name, object? value)
    {
        if (Describe(value) is { } text) into[name] = text;
    }

    // Null for values with nothing to compare across seeds (sim objects, delegates).
    public static string? Describe(object? value) => value switch
    {
        null => "null",
        string s => s,
        bool b => b ? "true" : "false",
        Enum e => e.ToString(),
        float f => f.ToString("0.##", CultureInfo.InvariantCulture),
        double d => d.ToString("0.##", CultureInfo.InvariantCulture),
        int or long or short or byte or uint or ushort => Convert.ToString(value, CultureInfo.InvariantCulture),
        Vector3 v => $"({v.X:0.#},{v.Z:0.#})",
        Vector2 v => $"({v.X:0.#},{v.Y:0.#})",
        Direction d => DirectionText(d),
        IEnumerable list => Join(list),
        _ when value.GetType().Namespace?.StartsWith("AsuMech.Core.SimObjects", StringComparison.Ordinal) == true => null,
        _ when value is Delegate => null,
        _ when value.GetType().IsValueType && !value.GetType().IsPrimitive => Tuple(value),
        _ when Named(value) is { } name => name,
        _ => value.ToString(),
    };

    // The static member's name for an enum-like record (OmegaAttack.Pile), else null.
    private static string? Named(object value)
    {
        foreach (var (name, candidate) in Toolbox.ExampleOverrides.NamedValues(value.GetType()))
            if (ReferenceEquals(candidate, value) || candidate.Equals(value)) return name;
        return null;
    }

    // A compass name when the direction sits on an octant, else degrees clockwise from north.
    private static string DirectionText(Direction d)
    {
        var octant = d.Index() * MathF.PI / 4f;
        var off = MathF.Abs(d.RadiansFromNorth - octant);
        if (off > MathF.PI) off = 2f * MathF.PI - off;
        return off < 0.01f ? d.Name() : (d.RadiansFromNorth * 180f / MathF.PI).ToString("0.#", CultureInfo.InvariantCulture) + "°";
    }

    // A record struct (a lane, a pair) or a value tuple as "(a,b,c)" so list features can name one.
    private static string? Tuple(object value)
    {
        var parts = new List<string>();
        var type = value.GetType();
        foreach (var p in type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(p => p.GetIndexParameters().Length == 0))
        {
            if (Describe(Try(() => p.GetValue(value))) is not { } text) return null;
            parts.Add(text);
        }
        foreach (var f in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
            if (Describe(Try(() => f.GetValue(value))) is not { } text) return null;
            parts.Add(text);
        }
        return parts.Count == 0 ? value.ToString() : "(" + string.Join(",", parts) + ")";
    }

    private static string? Join(IEnumerable list)
    {
        var parts = new List<string>();
        foreach (var item in list)
        {
            if (Describe(item) is not { } text) return null;
            parts.Add(text);
        }
        return "[" + string.Join(",", parts) + "]";
    }
}
