using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using AsuMech.Core.EnemyActions;
using AsuMech.Core.Native.Interfaces;

namespace AsuMech.Core.Game.Trace;

// What a scenario's EnemyActions say an action does, read off their static definitions: the
// headless runs follow the strat, so a lethal area nobody stands in never shows up in them.
public sealed record ActionTraits(uint ActionId)
{
    public bool Defined { get; init; }
    // Every definition has an unconditional Damage of Each, no vulns, Lethal, on an area that hits whoever stands in it.
    public bool AlwaysLethal { get; init; }
    // No definition has a way to kill: no Lethal or tank buster, no split, no vulns, no gaze, no ruin, no custom effect.
    public bool NeverLethal { get; init; }
    public bool HasDamage { get; init; }
    public HashSet<ushort> Statuses { get; init; } = [];
    public HashSet<uint> KnockbackRows { get; init; } = [];
    public List<float> PushDistances { get; init; } = [];
    public bool Custom { get; init; }

    // Every static EnemyAction of the scenario's family (AsuMech.Scenarios.<Family>.*) and of Core's
    // common actions, by action id.
    public static Dictionary<uint, ActionTraits> Of(Type scenarioType)
    {
        var ns = scenarioType.Namespace ?? "";
        var parts = ns.Split('.');
        var family = parts.Length >= 3 ? string.Join('.', parts.Take(3)) : ns;
        var actions = new List<EnemyAction>();
        foreach (var type in scenarioType.Assembly.GetTypes().Where(t => t.Namespace is { } n
                     && (n == family || n.StartsWith(family + ".", StringComparison.Ordinal) || n == typeof(EnemyAction).Namespace)))
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            if (type.ContainsGenericParameters) continue;
            foreach (var field in type.GetFields(flags).Where(f => f.FieldType == typeof(EnemyAction)))
                if (Read(() => field.GetValue(null)) is EnemyAction a) actions.Add(a);
            foreach (var prop in type.GetProperties(flags).Where(p => p.PropertyType == typeof(EnemyAction) && p.GetIndexParameters().Length == 0))
                if (Read(() => prop.GetValue(null)) is EnemyAction a) actions.Add(a);
        }
        return actions.GroupBy(a => a.ActionId).ToDictionary(g => g.Key, g => FromDefinitions(g.Key, g.ToList()));
    }

    private static object? Read(Func<object?> get)
    {
        try { return get(); }
        catch (Exception) { return null; }
    }

    private static ActionTraits FromDefinitions(uint actionId, IReadOnlyList<EnemyAction> definitions)
    {
        var statuses = new HashSet<ushort>();
        var rows = new HashSet<uint>();
        var pushes = new List<float>();
        var alwaysLethal = true;
        var neverLethal = true;
        var hasDamage = false;
        var custom = false;
        foreach (var definition in definitions)
        {
            var lethalHere = false;
            foreach (var effect in definition.Effects)
            {
                if (effect is DamageEffect d && d.Severity.Kind == SeverityKind.Lethal && d.Split == Distribution.Each && d.Vulns == VulnSpec.None)
                    lethalHere = true;
                Walk(effect, conditional: false);
            }
            alwaysLethal &= lethalHere && definition.Area.AdjustTargets is null;
        }
        return new ActionTraits(actionId)
        {
            Defined = true,
            AlwaysLethal = alwaysLethal && definitions.Count > 0,
            NeverLethal = neverLethal && !custom,
            HasDamage = hasDamage,
            Statuses = statuses,
            KnockbackRows = rows,
            PushDistances = pushes,
            Custom = custom,
        };

        void Walk(IEnemyActionEffect effect, bool conditional)
        {
            switch (effect)
            {
                case DamageEffect d:
                    hasDamage = true;
                    if (d.Severity.Kind is SeverityKind.Lethal or SeverityKind.TankBuster || d.Severity.MinMitigation > 0 || d.Split != Distribution.Each || d.Vulns != VulnSpec.None) neverLethal = false;
                    break;
                case ApplyStatusEffect s:
                    statuses.Add(s.StatusId);
                    break;
                case KnockbackEffect k:
                    if (k.Row is { } row) rows.Add(row);
                    else if (k.FixedPush is { } p) pushes.Add(p);
                    break;
                case FilteredEffect f:
                    foreach (var inner in f.Inner) Walk(inner, conditional: true);
                    break;
                case GazeEffect or ApplyRuinEffect:
                    neverLethal = false;
                    break;
                case DefeatCasterEffect or RemoveStatusEffect:
                    break;
                default:
                    custom = true;
                    neverLethal = false;
                    break;
            }
        }
    }
}

public enum ParityStrength
{
    // The recordings settle it: the sim is wrong or the difference is a choice worth writing down.
    Hard,
    // Few samples or a strat-dependent count: read it, don't fail on it.
    Soft,
}

public sealed record ParityFinding(ParityStrength Strength, string Key, string Message);

// A scenario's headless runs against every recorded pull of its stretch of the fight, action by
// action: damage, lethality, statuses and knockbacks the ActionEffects carry, how many the
// party's volleys hit, and which classes an enemy status lands on.
public static class RecordingParity
{
    public const int MinRealHits = 3;
    // Damage at or over max HP: the hit kills whatever mitigation the target had up.
    public const float KillingFraction = 1f;
    public const float SurvivableFraction = 0.9f;
    // A row's distance and a scripted push's agree within this.
    public const float PushSlack = 1f;
    public const float MostVolleys = 0.5f;
    // A scripted push this soon after a volley is that volley's.
    public const float VolleyPush = 0.5f;

    public static List<ParityFinding> Compare(IReadOnlyList<PullMechanics> sim, IReadOnlyList<PullMechanics> real, IReadOnlyDictionary<uint, ActionTraits> traits)
    {
        var findings = new List<ParityFinding>();
        var simActions = sim.SelectMany(p => p.Volleys.Select(v => v.ActionId).Concat(p.CastActions)).ToHashSet();
        var realVolleys = real.SelectMany(p => p.Volleys).Where(v => simActions.Contains(v.ActionId)).GroupBy(v => v.ActionId);
        foreach (var group in realVolleys.OrderBy(g => g.Key))
        {
            var id = group.Key;
            var name = group.First().Name is { Length: > 0 } n ? n : id.ToString(CultureInfo.InvariantCulture);
            var label = $"{name} ({id})";
            var reals = group.ToList();
            var sims = sim.SelectMany(p => p.Volleys).Where(v => v.ActionId == id).ToList();
            var trait = traits.GetValueOrDefault(id) ?? new ActionTraits(id);
            // Damage, statuses and knockbacks only from recordings that carry the effect entries.
            var detailed = reals.Where(v => v.Detailed).ToList();
            var realHits = detailed.SelectMany(v => v.Hits).ToList();
            var simHits = sims.SelectMany(v => v.Hits).ToList();
            var withHits = detailed.Where(v => v.Hits.Count > 0).ToList();
            // Part of the mechanic when most volleys with the party whole reach someone; otherwise
            // only mistakes get hit, and the sim may punish them its own way (death over Damage Down).
            var whole = detailed.Where(v => v.Alive == PullMechanics.PartySize).ToList();
            var basis = whole.Count >= 2 ? whole : detailed;
            var intended = basis.Count > 0 && basis.Count(v => v.Hits.Count > 0) >= basis.Count * MostVolleys;
            var mistake = intended ? "" : " (only mistakes get hit: the sim may punish them its own way)";
            var simKills = trait.AlwaysLethal;

            // Reaching the party at all: a damage-free recording's hit list still says who it touched.
            var reaching = reals.Count(v => v.Hits.Count > 0);
            var simDoesNothing = !trait.HasDamage && trait.Statuses.Count == 0 && trait.KnockbackRows.Count == 0 && trait.PushDistances.Count == 0 && !trait.Custom && simHits.Count == 0;
            if (reaching >= 2 && reaching >= reals.Count * MostVolleys && simDoesNothing)
            {
                var pct = realHits.Where(h => h.Damage > 0).Select(h => h.HpFraction).Max();
                findings.Add(new(ParityStrength.Soft, $"{id} no-effect",
                    $"{label}: real reaches the party in {reaching}/{reals.Count} volleys (hits {string.Join("/", reals.Select(v => v.Hits.Count).Distinct().Order())}{(pct is null ? "" : $", up to {Pct(pct)} of max HP")}); the sim's action carries no effect (a scenario's own DamageSolver hits don't show here)"));
            }

            var nonTank = realHits.Where(h => h.Class != RoleClass.Tank && h.Damage > 0 && h.HpFraction is not null).ToList();
            var survived = nonTank.Where(h => h.HpFraction < SurvivableFraction && !h.DiedSoon).ToList();
            var killed = nonTank.Where(h => h.HpFraction >= KillingFraction).ToList();
            if (trait.AlwaysLethal && survived.Count >= MinRealHits && killed.Count == 0)
                findings.Add(new(intended ? ParityStrength.Hard : ParityStrength.Soft, $"{id} too-lethal",
                    $"{label}: the sim always kills; real non-tank hits survived {survived.Count}/{nonTank.Count} times at {Pct(survived.Min(h => h.HpFraction))}-{Pct(survived.Max(h => h.HpFraction))} of max HP{mistake}"));
            // What a hit leaves on a target it kills anyway doesn't matter.
            var realKills = killed.Count >= 2 && killed.Count >= nonTank.Count * MostVolleys;
            if (trait.Defined && trait.NeverLethal && killed.Count >= 2 && killed.Count >= nonTank.Count * 0.8f)
                findings.Add(new(ParityStrength.Hard, $"{id} not-lethal",
                    $"{label}: real non-tank hits took {Pct(killed.Min(h => h.HpFraction))}-{Pct(killed.Max(h => h.HpFraction))} of max HP ({killed.Count}/{nonTank.Count} at or over 100%); the sim never kills with it"));

            // Statuses the action itself puts on whoever it hits.
            var simStatuses = trait.Statuses.Concat(simHits.SelectMany(h => h.Statuses)).ToHashSet();
            foreach (var status in realHits.SelectMany(h => h.Statuses).Distinct().Order())
            {
                var volleys = withHits.Count(v => v.Hits.Any(h => h.Statuses.Contains(status)));
                if (volleys < 2 || volleys < withHits.Count * MostVolleys || simStatuses.Contains(status)) continue;
                if (sim.Any(p => p.Waves.Any(w => w.StatusId == status && sims.Any(v => MathF.Abs(w.T - v.T) <= PullMechanics.WaveGap)))) continue;
                if (simKills || realKills) continue;
                findings.Add(new(intended ? ParityStrength.Hard : ParityStrength.Soft, $"{id} status {status}",
                    $"{label}: real gives status {status} in {volleys}/{withHits.Count} volleys that hit; the sim never does{mistake}"));
            }
            var realStatuses = realHits.SelectMany(h => h.Statuses).ToHashSet();
            foreach (var status in simStatuses.Where(s => !realStatuses.Contains(s)).Order())
                if (withHits.Count >= MinRealHits)
                    findings.Add(new(ParityStrength.Soft, $"{id} extra-status {status}",
                        $"{label}: the sim gives status {status}; none of {withHits.Count} real volleys that hit did"));

            var realRows = realHits.SelectMany(h => h.Knockbacks).Distinct().ToList();
            var simRows = trait.KnockbackRows.Concat(simHits.SelectMany(h => h.Knockbacks)).ToHashSet();
            var simPushes = trait.PushDistances.Concat(sim.SelectMany(p => p.Pushes.Where(x => sims.Any(v => x.T >= v.T - 0.05f && x.T <= v.T + VolleyPush)).Select(x => x.Distance))).Distinct().ToList();
            foreach (var row in realRows)
            {
                var volleys = withHits.Count(v => v.Hits.Any(h => h.Knockbacks.Contains(row)));
                if (volleys < 2 || volleys < withHits.Count * MostVolleys || simRows.Contains(row)) continue;
                var sheet = Natives.Data.Knockback(row);
                if (sheet is not null && simPushes.Any(d => MathF.Abs(d - sheet.Distance) <= PushSlack)) continue;
                if (simKills || realKills) continue;
                var ours = simRows.Count > 0 ? $"row {string.Join("/", simRows)}" : simPushes.Count > 0 ? $"a push of {string.Join("/", simPushes.Select(d => F(d)))}y" : "no knockback";
                findings.Add(new(intended ? ParityStrength.Hard : ParityStrength.Soft, $"{id} knockback {row}",
                    $"{label}: real knocks back by row {row}{(sheet is null ? "" : $" ({F(sheet.Distance)}y at {F(sheet.Speed)})")} in {volleys}/{withHits.Count} volleys that hit; the sim has {ours}{mistake}"));
            }
            if (realRows.Count == 0 && withHits.Count >= MinRealHits && (simRows.Count > 0 || simPushes.Count > 0)
                && !real.Any(p => p.Pushes.Any(x => detailed.Any(v => x.T >= v.T - 0.05f && x.T <= v.T + VolleyPush))))
                findings.Add(new(ParityStrength.Soft, $"{id} extra-knockback",
                    $"{label}: the sim pushes; none of {withHits.Count} real volleys that hit carried a knockback (a scripted move may stand in for one)"));

            // How many a volley hits, the party whole.
            var realCounts = reals.Where(v => v.Alive == PullMechanics.PartySize && v.Hits.Count > 0).Select(v => v.Hits.Count).ToList();
            var simCounts = sims.Where(v => v.Hits.Count > 0).Select(v => v.Hits.Count).Distinct().Order().ToList();
            if (realCounts.Count >= 2 && simCounts.Any(c => c > realCounts.Max()))
                findings.Add(new(ParityStrength.Soft, $"{id} hit-count",
                    $"{label}: sim volleys hit {string.Join("/", simCounts)}; real ones with all eight alive hit {string.Join("/", realCounts.Distinct().Order())}"));
        }

        // Which classes, and how many, an enemy status lands on.
        var simWaves = sim.SelectMany(p => p.Waves).GroupBy(w => w.StatusId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var group in real.SelectMany(p => p.Waves).GroupBy(w => w.StatusId).OrderBy(g => g.Key))
        {
            if (!simWaves.TryGetValue(group.Key, out var ours)) continue;
            var whole = group.Where(w => w.Alive == PullMechanics.PartySize).ToList();
            var realHolders = whole.SelectMany(w => w.Holders).Where(c => c != RoleClass.Unknown).ToList();
            if (realHolders.Count >= 6)
                foreach (var cls in ours.SelectMany(w => w.Holders).Distinct().Where(c => c != RoleClass.Unknown && !realHolders.Contains(c)))
                    findings.Add(new(ParityStrength.Soft, $"status {group.Key} class {cls}",
                        $"status {group.Key}: the sim puts it on a {cls}; none of {realHolders.Count} real holders was one ({Classes(realHolders)})"));
            var realSizes = whole.Select(w => w.Holders.Count).Distinct().Order().ToList();
            var simSizes = ours.Select(w => w.Holders.Count).Distinct().Order().ToList();
            if (whole.Count >= 2 && simSizes.Except(realSizes).Any())
                findings.Add(new(ParityStrength.Soft, $"status {group.Key} holders",
                    $"status {group.Key}: sim waves land on {string.Join("/", simSizes)} players; real ones with all eight alive on {string.Join("/", realSizes)}"));
        }
        return findings;
    }

    // Per action both sides share: volleys, hits per volley, damage range, statuses, knockback rows.
    public static string Summary(IReadOnlyList<PullMechanics> sim, IReadOnlyList<PullMechanics> real)
    {
        var text = new StringBuilder();
        var ids = sim.SelectMany(p => p.Volleys.Select(v => v.ActionId)).Concat(real.SelectMany(p => p.Volleys.Select(v => v.ActionId))).ToHashSet();
        foreach (var id in ids.Order())
        {
            var line = new StringBuilder();
            foreach (var (side, pulls) in new[] { ("sim", sim), ("real", real) })
            {
                var volleys = pulls.SelectMany(p => p.Volleys).Where(v => v.ActionId == id).ToList();
                var hits = volleys.SelectMany(v => v.Hits).ToList();
                var pct = hits.Where(h => h.HpFraction is not null && h.Damage > 0).Select(h => h.HpFraction!.Value).ToList();
                line.Append($"  {side}: {volleys.Count}v hits {string.Join("/", volleys.Select(v => v.Hits.Count).Distinct().Order())}");
                if (side == "real" && pct.Count > 0) line.Append($" dmg {Pct(pct.Min())}-{Pct(pct.Max())} died {hits.Count(h => h.DiedSoon)}");
                if (side == "sim" && hits.Any(h => h.Damage > 0)) line.Append(" dmg");
                var st = hits.SelectMany(h => h.Statuses).Distinct().Order().ToList();
                if (st.Count > 0) line.Append($" st {string.Join(",", st)}");
                var kb = hits.SelectMany(h => h.Knockbacks).Distinct().Order().ToList();
                if (kb.Count > 0) line.Append($" kb {string.Join(",", kb)}");
            }
            var name = sim.Concat(real).SelectMany(p => p.Volleys).First(v => v.ActionId == id).Name;
            text.AppendLine($"{name} ({id}){line}");
        }
        return text.ToString();
    }

    public static string Report(IEnumerable<ParityFinding> findings)
    {
        var text = new StringBuilder();
        foreach (var f in findings.OrderBy(f => f.Strength).ThenBy(f => f.Key, StringComparer.Ordinal))
            text.AppendLine($"{(f.Strength == ParityStrength.Hard ? "HARD" : "soft")}  {f.Message}  [{f.Key}]");
        return text.ToString();
    }

    private static string Classes(IEnumerable<RoleClass> holders)
        => string.Join(" ", holders.GroupBy(c => c).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"));

    private static string Pct(float? fraction) => fraction is { } f ? (f * 100f).ToString("0", CultureInfo.InvariantCulture) + "%" : "?";
    private static string F(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);
}
