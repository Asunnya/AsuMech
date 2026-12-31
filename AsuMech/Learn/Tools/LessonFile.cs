using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using AsuMech.Learn.Toolbox;

namespace AsuMech.Learn.Tools;

// Changes the step keys inside a lesson file's own bytes, so nothing else in it is reformatted.
public static class LessonFile
{
    private sealed record Member(int Start, int ValueStart, int End);
    private sealed record KeyObject(int Start, int End, Dictionary<string, Member> Members);
    private static readonly byte[] Bom = [0xEF, 0xBB, 0xBF];

    public static byte[] WithKeys(byte[] file, IReadOnlyList<LessonStepKey> keys)
    {
        var bom = file.AsSpan().StartsWith(Bom) ? Bom.Length : 0;
        var json = file[bom..];
        var lesson = LessonLoader.Parse(Encoding.UTF8.GetString(json));
        if (lesson.Steps.Count != keys.Count) throw new ArgumentException($"{keys.Count} keys for {lesson.Steps.Count} steps");
        var (objects, stepIds) = Scan(json);

        var edits = new List<(int Start, int End, string Text)>();
        for (var i = 0; i < keys.Count; i++)
            if (keys[i] != lesson.Steps[i].Key) Rewrite(json, objects[i], lesson.Steps[i].Key, keys[i], edits);

        // Toolbox and picture pages are listed by step id, which carries the time.
        var staying = keys.Select(MasteryStore.StepId).ToHashSet();
        var renamed = lesson.Steps.Select((s, i) => (Old: MasteryStore.StepId(s.Key), New: MasteryStore.StepId(keys[i])))
            .Where(r => r.Old != r.New).DistinctBy(r => r.Old).ToDictionary(r => r.Old, r => r.New);
        foreach (var (start, end, name) in stepIds)
        {
            var link = ToolboxStepKey.Parse(name);
            var id = link.StepId;
            var to = renamed.TryGetValue(id, out var moved) && (!staying.Contains(id) || renamed.ContainsValue(id)) ? moved : id;
            var suffix = name[id.Length..];
            for (var i = 0; link.Line is { } line && i < keys.Count; i++)
            {
                if (lesson.Steps[i].Key.Line != line || MasteryStore.StepId(lesson.Steps[i].Key) != id) continue;
                to = MasteryStore.StepId(keys[i]);
                suffix = suffix.Replace($"#{line}", $"#{keys[i].Line}");
                break;
            }
            if (to + suffix != name) edits.Add((start, end, $"\"{to}{suffix}\""));
        }

        var result = new List<byte>(file);
        foreach (var (start, end, text) in edits.OrderByDescending(e => e.Start))
        {
            result.RemoveRange(bom + start, end - start);
            result.InsertRange(bom + start, Encoding.UTF8.GetBytes(text));
        }
        return result.ToArray();
    }

    private static void Rewrite(byte[] json, KeyObject at, LessonStepKey old, LessonStepKey key, List<(int, int, string)> edits)
    {
        var values = new[] { ("time", key.Time is { } t ? Number(t) : null), ("from", key.From is { } f ? Number(f) : null),
            ("to", key.To is { } to ? Number(to) : null), ("line", key.Line?.ToString(CultureInfo.InvariantCulture)) };
        if (key.Cls == old.Cls && values.All(v => v.Item2 != null == at.Members.ContainsKey(v.Item1)))
        {
            var before = new Dictionary<string, object?> { ["time"] = old.Time, ["from"] = old.From, ["to"] = old.To, ["line"] = old.Line };
            var after = new Dictionary<string, object?> { ["time"] = key.Time, ["from"] = key.From, ["to"] = key.To, ["line"] = key.Line };
            foreach (var (name, value) in values)
                if (value != null && !Equals(before[name], after[name])) edits.Add((at.Members[name].ValueStart, at.Members[name].End, value));
            return;
        }

        var first = at.Members.Values.Min(m => m.Start);
        var last = at.Members.Values.Max(m => m.End);
        var lead = Encoding.UTF8.GetString(json[(at.Start + 1)..first]);
        var members = new[] { ("cls", (string?)JsonSerializer.Serialize(key.Cls)) }.Concat(values).Where(v => v.Item2 != null).Select(v => $"\"{v.Item1}\": {v.Item2}");
        edits.Add((first, last, string.Join("," + (lead.Length > 0 ? lead : " "), members)));
    }

    private static string Number(float value) => JsonSerializer.Serialize(value);

    private static (List<KeyObject> Keys, List<(int Start, int End, string Id)> StepIds) Scan(byte[] json)
    {
        var keys = new List<KeyObject>();
        var ids = new List<(int, int, string)>();
        var reader = new Utf8JsonReader(json, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var path = new List<string>();
        var inArray = new Stack<bool>();
        var name = "";
        var nameStart = 0;
        KeyObject? open = null;
        while (reader.Read())
        {
            var start = (int)reader.TokenStartIndex;
            var end = (int)reader.BytesConsumed;
            switch (reader.TokenType)
            {
                case JsonTokenType.PropertyName:
                    name = reader.GetString()!.ToLowerInvariant();
                    nameStart = start;
                    if (path is ["", "toolbox" or "pictures", "steps"] or ["", "moretoolboxes", "", "steps"]) ids.Add((start, NameEnd(json, start), reader.GetString()!));
                    break;
                case JsonTokenType.StartObject or JsonTokenType.StartArray:
                    // Array items have no name of their own; whatever was read last is not it.
                    path.Add(path.Count == 0 || inArray.Peek() ? "" : name);
                    inArray.Push(reader.TokenType == JsonTokenType.StartArray);
                    if (path is ["", "steps", "", "key"]) open = new KeyObject(start, 0, []);
                    break;
                case JsonTokenType.EndObject or JsonTokenType.EndArray:
                    if (open != null) { keys.Add(open with { End = end }); open = null; }
                    path.RemoveAt(path.Count - 1);
                    inArray.Pop();
                    break;
                default:
                    open?.Members.Add(name, new Member(nameStart, start, end));
                    break;
            }
        }
        return (keys, ids);
    }

    private static int NameEnd(byte[] json, int start)
    {
        var i = start + 1;
        while (json[i] != '"') i += json[i] == '\\' ? 2 : 1;
        return i + 1;
    }
}
