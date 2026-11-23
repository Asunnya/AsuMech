using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AsuMech.Core.Game.Trace;

public enum RoleClass
{
    Unknown,
    Tank,
    Healer,
    Dps,
}

// One party member an enemy action reached: what it took, as the ActionEffect entries carry it.
public sealed record PartyHit(uint Target, RoleClass Class, uint Damage, float? HpFraction, IReadOnlyList<ushort> Statuses, IReadOnlyList<uint> Knockbacks, bool DiedSoon);

// Every ActionEffect of one enemy action within VolleyGap of its first: a spread fired by eight helpers is one volley.
// Detailed: the rows carried each target's effect entries; an older recording names only the targets.
public sealed record Volley(float T, uint ActionId, string Name, IReadOnlyList<PartyHit> Hits, int Alive, bool Detailed);

// One enemy status landing on the party within WaveGap of its first holder.
public sealed record StatusWave(float T, ushort StatusId, IReadOnlyList<RoleClass> Holders, int Alive);

// What the enemies did to the party in one pull (a recording's or a headless run's rows), on the
// scenario's clock: rows outside [from, to] after the shift are dropped.
public sealed class PullMechanics
{
    public const float VolleyGap = 0.5f;
    public const float WaveGap = 1f;
    // A hit's target dead this soon after counts as killed by it.
    public const float DeathWindow = 1.5f;
    public const int PartySize = 8;

    public List<Volley> Volleys { get; } = [];
    public List<StatusWave> Waves { get; } = [];
    public HashSet<uint> CastActions { get; } = [];
    // ActorControlSelf 0xE1 to the local player: a push no Knockback row describes, distance in yalms.
    public List<(float T, float Distance)> Pushes { get; } = [];

    public static PullMechanics Read(IReadOnlyList<Dictionary<string, string>> rows, float shift = 0f, float from = float.MinValue, float to = float.MaxValue)
    {
        var classes = Classes(rows);
        var maxHp = new Dictionary<uint, uint>();
        var deaths = new List<(float T, uint Id, bool Dead)>();
        foreach (var row in rows)
        {
            var kind = row.GetValueOrDefault("kind");
            if (kind == "hp" && Hex(row, "actor") is var hpId and not 0 && uint.TryParse(row.GetValueOrDefault("name"), out var max) && max > 0) maxHp[hpId] = max;
            else if (kind == "member" && Hex(row, "actor") is var mId and not 0 && Detail(row, "hp") is { } hp && hp.Split('/') is [_, var m] && uint.TryParse(m, out var mMax) && mMax > 0) maxHp.TryAdd(mId, mMax);
            else if (kind is "death" or "raise" && Hex(row, "actor") is var dId && IsPlayer(dId)) deaths.Add((SimTimeline.Time(row) - shift, dId, kind == "death"));
        }

        var party = classes.Keys.ToHashSet();
        var names = rows.Where(r => r.GetValueOrDefault("kind") is "member" or "hp" or "spawn_doppel" && IsPlayer(Hex(r, "actor")))
            .GroupBy(r => r.GetValueOrDefault("actor_name", "")).Where(g => g.Key.Length > 0)
            .ToDictionary(g => g.Key, g => Hex(g.First(), "actor"));
        int AliveAt(float t) => party.Count(id => !(deaths.LastOrDefault(d => d.Id == id && d.T <= t) is { Dead: true }));
        bool DiesSoon(uint id, float t) => deaths.Any(d => d.Id == id && d.Dead && d.T >= t - 0.05f && d.T <= t + DeathWindow);

        var pull = new PullMechanics();
        var open = new Dictionary<uint, (float T, string Name, Dictionary<uint, PartyHit> Hits, bool Detailed)>();
        void Close(uint action)
        {
            if (!open.Remove(action, out var v)) return;
            pull.Volleys.Add(new Volley(v.T, action, v.Name, v.Hits.Values.ToList(), AliveAt(v.T - 0.05f), v.Detailed));
        }

        var waves = new Dictionary<ushort, (float T, List<RoleClass> Holders, HashSet<uint> Ids)>();
        void CloseWave(ushort status)
        {
            if (!waves.Remove(status, out var w)) return;
            pull.Waves.Add(new StatusWave(w.T, status, w.Holders, AliveAt(w.T - 0.05f)));
        }

        foreach (var row in rows)
        {
            var t = SimTimeline.Time(row) - shift;
            if (t < from || t > to) continue;
            var kind = row.GetValueOrDefault("kind");
            var actor = Hex(row, "actor");
            if (kind == "ac_self" && row.GetValueOrDefault("id") == "0xE1" && row.GetValueOrDefault("p", "").Split(',') is [_, var d, ..]
                && uint.TryParse(d.Replace("0x", ""), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var tenThousandths))
                pull.Pushes.Add((t, tenThousandths / 10000f));
            if (kind == "cast" && IsEnemy(actor) && uint.TryParse(row.GetValueOrDefault("id"), out var castAction)) pull.CastActions.Add(castAction);
            if (kind == "ability" && IsEnemy(actor) && uint.TryParse(row.GetValueOrDefault("id"), out var action))
            {
                if (open.TryGetValue(action, out var current) && t - current.T > VolleyGap) Close(action);
                if (!open.TryGetValue(action, out current))
                    open[action] = current = (t, row.GetValueOrDefault("name", ""), [], row.ContainsKey("effects"));
                var detailed = row.ContainsKey("effects");
                var targets = detailed ? Effects(row.GetValueOrDefault("effects", ""))
                    : HitIds(row, names).Select(x => (x, new List<Entry> { new(0x03, 0, 0, 0, 0, 0, 0) }));
                foreach (var (target, entries) in targets)
                {
                    if (!IsPlayer(target)) continue;
                    var damage = entries.Where(e => e.Type == 0x03).Select(Amount).DefaultIfEmpty(0u).Max();
                    var statuses = entries.Where(e => e.Type == 0x0E && (e.P4 & 0x80) == 0).Select(e => (ushort)e.Value).ToList();
                    var knockbacks = entries.Where(e => e.Type == 0x1F).Select(e => (uint)e.Value).ToList();
                    if (damage == 0 && statuses.Count == 0 && knockbacks.Count == 0 && !entries.Any(e => e.Type == 0x03)) continue;
                    float? fraction = detailed && maxHp.TryGetValue(target, out var hpMax) ? damage / (float)hpMax : null;
                    var hit = new PartyHit(target, classes.GetValueOrDefault(target), damage, fraction, statuses, knockbacks, DiesSoon(target, t));
                    current.Hits[target] = current.Hits.TryGetValue(target, out var before) ? Merge(before, hit) : hit;
                }
            }
            else if (kind == "status_gain" && IsPlayer(actor) && Hex(row, "target") is var source && (IsEnemy(source) || source is 0 or 0xE0000000) && ushort.TryParse(row.GetValueOrDefault("id"), out var status))
            {
                if (waves.TryGetValue(status, out var wave) && t - wave.T > WaveGap) CloseWave(status);
                if (!waves.TryGetValue(status, out wave)) waves[status] = wave = (t, [], []);
                if (wave.Ids.Add(actor)) wave.Holders.Add(classes.GetValueOrDefault(actor));
            }
        }
        foreach (var action in open.Keys.ToList()) Close(action);
        foreach (var status in waves.Keys.ToList()) CloseWave(status);
        pull.Volleys.Sort((a, b) => a.T.CompareTo(b.T));
        pull.Waves.Sort((a, b) => a.T.CompareTo(b.T));
        return pull;
    }

    private static PartyHit Merge(PartyHit a, PartyHit b) => a with
    {
        Damage = Math.Max(a.Damage, b.Damage),
        HpFraction = a.HpFraction is { } x && b.HpFraction is { } y ? Math.Max(x, y) : a.HpFraction ?? b.HpFraction,
        Statuses = a.Statuses.Concat(b.Statuses).Distinct().ToList(),
        Knockbacks = a.Knockbacks.Concat(b.Knockbacks).Distinct().ToList(),
        DiedSoon = a.DiedSoon || b.DiedSoon,
    };

    // Party members by class: a recording names each one's job in its `member` rows, a headless run
    // in its doppels' `spawn_doppel` rows; the local player of a run, who has none, takes the class the
    // 2 tanks, 2 healers, 4 DPS party is short of.
    public static Dictionary<uint, RoleClass> Classes(IReadOnlyList<Dictionary<string, string>> rows)
    {
        var classes = new Dictionary<uint, RoleClass>();
        var seen = new HashSet<uint>();
        foreach (var row in rows)
        {
            var kind = row.GetValueOrDefault("kind");
            var actor = Hex(row, "actor");
            if (!IsPlayer(actor)) continue;
            if (kind is "member" or "spawn_doppel" && uint.TryParse(row.GetValueOrDefault("id"), out var job)) classes[actor] = ClassOf(job);
            else if (kind is "set_pos" or "pos" or "ac_self") seen.Add(actor);
        }
        var missing = seen.Where(id => !classes.ContainsKey(id)).ToList();
        if (missing.Count == 1 && classes.Count == PartySize - 1)
        {
            var count = (RoleClass c) => classes.Values.Count(v => v == c);
            classes[missing[0]] = count(RoleClass.Tank) < 2 ? RoleClass.Tank : count(RoleClass.Healer) < 2 ? RoleClass.Healer : RoleClass.Dps;
        }
        return classes;
    }

    public static RoleClass ClassOf(uint classJob) => classJob switch
    {
        1 or 3 or 19 or 21 or 32 or 37 => RoleClass.Tank,
        6 or 24 or 28 or 33 or 40 => RoleClass.Healer,
        0 => RoleClass.Unknown,
        _ => RoleClass.Dps,
    };

    // The `targets` column, or in a recording older than it, the names `hits=N [a b c]` lists, matched
    // longest first since a name may hold spaces.
    private static IEnumerable<uint> HitIds(IReadOnlyDictionary<string, string> row, IReadOnlyDictionary<string, uint> names)
    {
        if (row.TryGetValue("targets", out var column))
            return column.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => uint.TryParse(x, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id) ? id : 0u).Where(id => id != 0).ToList();
        var detail = row.GetValueOrDefault("detail", "");
        var open = detail.IndexOf('[');
        var close = detail.LastIndexOf(']');
        if (open < 0 || close <= open) return [];
        var rest = detail[(open + 1)..close];
        var ids = new List<uint>();
        var ordered = names.Keys.OrderByDescending(n => n.Length).ToList();
        while (rest.Length > 0)
        {
            rest = rest.TrimStart();
            var name = ordered.FirstOrDefault(n => rest.StartsWith(n, StringComparison.Ordinal) && (rest.Length == n.Length || rest[n.Length] == ' '));
            if (name is null)
            {
                var space = rest.IndexOf(' ');
                rest = space < 0 ? "" : rest[(space + 1)..];
                continue;
            }
            ids.Add(names[name]);
            rest = rest[name.Length..];
        }
        return ids;
    }

    public readonly record struct Entry(byte Type, byte P0, byte P1, byte P2, byte P3, byte P4, ushort Value);

    public static uint Amount(Entry e) => (e.P4 & 0x40) != 0 ? (uint)e.P3 << 16 | e.Value : e.Value;

    // "ID:TT.P0.P1.P2.P3.P4.VVVV+... ID:..." as PullRecorder writes it.
    public static IEnumerable<(uint Target, List<Entry> Entries)> Effects(string column)
    {
        foreach (var part in column.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var colon = part.IndexOf(':');
            if (colon <= 0 || !uint.TryParse(part[..colon], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var target)) continue;
            var entries = new List<Entry>();
            foreach (var raw in part[(colon + 1)..].Split('+', StringSplitOptions.RemoveEmptyEntries))
            {
                var f = raw.Split('.');
                if (f.Length != 7) continue;
                var b = new byte[6];
                var ok = true;
                for (var i = 0; i < 6; i++) ok &= byte.TryParse(f[i], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b[i]);
                if (ok && ushort.TryParse(f[6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
                    entries.Add(new Entry(b[0], b[1], b[2], b[3], b[4], b[5], value));
            }
            yield return (target, entries);
        }
    }

    private static uint Hex(IReadOnlyDictionary<string, string> row, string column)
        => uint.TryParse(row.GetValueOrDefault(column), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id) ? id : 0;

    private static string? Detail(IReadOnlyDictionary<string, string> row, string key)
        => row.GetValueOrDefault("detail", "").Split(' ').FirstOrDefault(p => p.StartsWith(key + "=", StringComparison.Ordinal))?[(key.Length + 1)..];

    public static bool IsPlayer(uint id) => id >> 28 == 1;
    public static bool IsEnemy(uint id) => id >> 28 == 4;
}
