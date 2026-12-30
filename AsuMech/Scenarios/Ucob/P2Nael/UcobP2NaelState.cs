using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Ucob.P2Nael;

// Push: the party kills her phase off after Ravensbeak and she leaves. NoPush: the divebombs follow.
// DivebombsOnly: NoPush from just before that Ravensbeak.
public enum NaelPush { Push, NoPush, DivebombsOnly }

// Where the three divebombs are baited. FixedMarkers: markers A, B and C in turn, moved only where the
// dragons make one unsafe.
public enum DivebombBaits { StratsOwn, FixedMarkers, ReadTheDragons }

public sealed class UcobP2NaelState
{
    // The first three quotes each pick from their own pair.
    public static readonly NaelQuote[][] QuoteChoices =
    [
        [
            new(6493, "O hallowed moon, take fire and scorch my foes!", NaelMove.LunarDynamo, NaelMove.ThermionicBeam),
            new(6492, "O hallowed moon, shine you the iron path!", NaelMove.LunarDynamo, NaelMove.IronChariot),
        ],
        [
            new(6495, "Take fire, O hallowed moon!", NaelMove.ThermionicBeam, NaelMove.LunarDynamo),
            new(6494, "Blazing path, lead me to iron rule!", NaelMove.ThermionicBeam, NaelMove.IronChariot),
        ],
        [
            new(6497, "From on high I descend, the hallowed moon to call!", NaelMove.RavenDive, NaelMove.LunarDynamo),
            new(6496, "From on high I descend, the iron path to walk!", NaelMove.RavenDive, NaelMove.IronChariot),
        ],
    ];

    public static readonly NaelQuote[] DivebombQuoteChoices =
    [
        new(6500, "Fleeting light! 'Amid a rain of stars, exalt you the red moon!'", NaelMove.MeteorStream, NaelMove.DalamudDive),
        new(6501, "Fleeting light! 'Neath the red moon, scorch you the earth!'", NaelMove.DalamudDive, NaelMove.ThermionicBeam),
    ];

    public const float MeteorStreamRadius = 4f;
    public const float DalamudDiveRadius = 5f;
    public const float LunarDynamoInner = UcobConstants.Geometry.LunarDynamoInner;
    public const float IronChariotRadius = UcobConstants.Geometry.IronChariotRadius;
    public const float ThermionicBeamRadius = 4f;
    public const int ThermionicBeamMinimumStack = 4;
    public const float RavenDiveRadius = 3f;
    public const float ThunderstruckRadius = 5f;
    public const float DragonFireballRadius = 4f;
    public const float WingsRadius = 4f;
    public const float CleanseRadius = 1.5f; // UNVERIFIED
    public const float DragonDistance = 24f;
    public const float CauterizeLength = 48f;
    public const float CauterizeHalfWidth = 10f;
    public const float HypernovaRadius = 5f;
    // UNVERIFIED: the puddle burns as wide as the hit that drops it.
    public const float HypernovaPuddleRadius = 5f;

    public static readonly int[] ThunderCounts = [2, 2, 2, 2];
    public static readonly int[] DoomCounts = [2, 3, 3];
    public static readonly float[][] DoomSeconds = [[6f, 10f], [6f, 10f, 16f], [6f, 10f, 16f]];
    public static readonly int[] WingsCounts = [2, 3, 3];
    public const int FireTethers = 4;
    // The second fire is taken alone; the rest are shared by the whole party.
    public const int FireTakenAlone = 1;
    public const int DragonCount = 5;
    public const int DragonBearings = 8;
    public const int Divebombs = 3;
    public const int DivebombSpreadCount = 4;

    public IReadOnlyList<NaelQuote> Quotes { get; }
    public IReadOnlyList<PartyRole> MeteorOrder { get; }
    public IReadOnlyList<PartyRole> IceOrder { get; }
    public IReadOnlyList<PartyRole> FireTargets { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> ThunderTargets { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> DoomTargets { get; }
    // Simplification: the puddles fall on players with neither that set's Doom nor its Thunderstruck.
    public IReadOnlyList<IReadOnlyList<PartyRole>> WingsTargets { get; }
    public IReadOnlyList<PartyRole> BeamTargets { get; }
    public PartyRole RavenDiveTarget { get; }
    // Bearings, in 45° steps clockwise from north, of the five dragons.
    public IReadOnlyList<int> DragonSlots { get; }

    // Takes the opening Dalamud Dive and Claws and holds her until Bahamut's Favor; the strat's choice.
    public PartyRole OpeningTank { get; set; } = PartyRole.MainTank;

    public NaelPush Push { get; }
    public bool HasDivebombs => Push != NaelPush.Push;
    public DivebombBaits DivebombBaits { get; }
    public NaelQuote DivebombQuote { get; }
    public IReadOnlyList<PartyRole> DivebombTargets { get; }
    // Slots each divebomb sends, from north clockwise: the first two, the third, the last two.
    public IReadOnlyList<IReadOnlyList<int>> DiveDragons { get; }
    public IReadOnlyList<PartyRole> DivebombSpreads { get; }
    public PartyRole DivebombStackTarget { get; }

    public UcobP2NaelState(Rng rng, UcobP2NaelStateOverrides? overrides = null)
    {
        overrides ??= new UcobP2NaelStateOverrides();
        var roles = Enum.GetValues<PartyRole>();
        Quotes = QuoteChoices.Select((choices, i) => overrides.Quotes[i] is { } pick ? choices[pick] : rng.NextObj(choices)).ToList();
        MeteorOrder = overrides.MeteorOrder ?? rng.Shuffle(roles).ToList();
        IceOrder = overrides.IceOrder ?? rng.Shuffle(roles).ToList();
        FireTargets = overrides.FireTargets ?? RollFire(rng, overrides.FirePicks);
        ThunderTargets = overrides.ThunderTargets ?? RollDistinct(rng, ThunderCounts, overrides.ThunderIncludes);
        DoomTargets = overrides.DoomTargets ?? RollDistinct(rng, DoomCounts, overrides.DoomIncludes);
        WingsTargets = overrides.WingsTargets
            ?? WingsCounts.Select((count, set) =>
            {
                var busy = DoomTargets[set].Concat(set == 0 ? [] : ThunderTargets[set + 1]).ToHashSet();
                var pool = roles.Where(r => !busy.Contains(r)).ToArray();
                return (IReadOnlyList<PartyRole>)Enumerable.Range(0, count).Select(_ => rng.NextObj(pool)).ToList();
            }).ToList();
        BeamTargets = overrides.BeamTargets ?? Enumerable.Range(0, 3).Select(_ => rng.NextObj(roles)).ToList();
        RavenDiveTarget = overrides.RavenDiveTarget ?? rng.NextObj(roles);
        var rolledSlots = PickDragons(rng.Shuffle(Enumerable.Range(0, DragonBearings)), overrides.DragonPicks);
        DragonSlots = overrides.DragonSlots ?? rolledSlots;

        Push = overrides.Push;
        DivebombBaits = overrides.DivebombBaits;
        var rolledQuote = rng.NextObj(DivebombQuoteChoices);
        DivebombQuote = overrides.DivebombQuote is { } quote ? DivebombQuoteChoices[quote] : rolledQuote;
        DivebombTargets = RollDivebombs(rng, overrides.DivebombPicks);
        DiveDragons = DiveOrder(DragonSlots);
        var rolledSpreads = rng.Shuffle(roles).Take(DivebombSpreadCount).ToList();
        DivebombSpreads = overrides.DivebombSpreads ?? rolledSpreads;
        var rolledStack = rng.NextObj(roles);
        DivebombStackTarget = overrides.DivebombStackTarget ?? rolledStack;
    }

    private UcobP2NaelState(IReadOnlyList<NaelQuote> quotes, IReadOnlyList<PartyRole> fireTargets, IReadOnlyList<IReadOnlyList<PartyRole>> thunderTargets,
        IReadOnlyList<IReadOnlyList<PartyRole>> doomTargets, IReadOnlyList<IReadOnlyList<PartyRole>> wingsTargets, PartyRole ravenDiveTarget,
        IReadOnlyList<int> dragonSlots, NaelPush push, NaelQuote divebombQuote, IReadOnlyList<PartyRole> divebombTargets,
        IReadOnlyList<PartyRole> divebombSpreads, PartyRole divebombStackTarget, DivebombBaits divebombBaits)
    {
        Quotes = quotes;
        FireTargets = fireTargets;
        ThunderTargets = thunderTargets;
        DoomTargets = doomTargets;
        WingsTargets = wingsTargets;
        RavenDiveTarget = ravenDiveTarget;
        DragonSlots = dragonSlots;
        Push = push;
        DivebombQuote = divebombQuote;
        DivebombTargets = divebombTargets;
        DiveDragons = DiveOrder(dragonSlots);
        DivebombSpreads = divebombSpreads;
        DivebombStackTarget = divebombStackTarget;
        DivebombBaits = divebombBaits;
        MeteorOrder = IceOrder = BeamTargets = [];
    }

    // quotes: each an index into its own pair; divebombQuote: into DivebombQuoteChoices.
    public static UcobP2NaelState? FromNetworkReplay(int[]? quotes, PartyRole[]? fireTargets, PartyRole[]?[]? thunderTargets, PartyRole[]?[]? doomTargets,
        PartyRole[]?[]? wingsTargets, PartyRole ravenDiveTarget, int[]? dragonSlots, NaelPush push, int divebombQuote, PartyRole[]? divebombTargets,
        PartyRole[]? divebombSpreads, PartyRole divebombStackTarget, DivebombBaits divebombBaits)
    {
        if (quotes is null || quotes.Length != QuoteChoices.Length || quotes.Any(q => q is not (0 or 1)) || divebombQuote is not (0 or 1)) return null;
        if (fireTargets is not { Length: FireTethers } || !fireTargets.All(Enum.IsDefined)) return null;
        if (!AreSets(thunderTargets, ThunderCounts, distinct: true) || !AreSets(doomTargets, DoomCounts, distinct: true) || !AreSets(wingsTargets, WingsCounts, distinct: false)) return null;
        if (dragonSlots is not { Length: DragonCount } || dragonSlots.Distinct().Count() != DragonCount || dragonSlots.Any(s => s is < 0 or > 7)) return null;
        if (!Enum.IsDefined(push) || !Enum.IsDefined(ravenDiveTarget) || !Enum.IsDefined(divebombStackTarget) || !Enum.IsDefined(divebombBaits)) return null;
        if (!UcobReplay.AreDistinct(divebombTargets, Divebombs) || !UcobReplay.AreDistinct(divebombSpreads, DivebombSpreadCount)) return null;
        return new(quotes.Select((q, i) => QuoteChoices[i][q]).ToList(), fireTargets, thunderTargets!, doomTargets!, wingsTargets!, ravenDiveTarget, dragonSlots,
            push, DivebombQuoteChoices[divebombQuote], divebombTargets!, divebombSpreads!, divebombStackTarget, divebombBaits);
    }

    private static bool AreSets(PartyRole[]?[]? sets, int[] counts, bool distinct)
        => sets is not null && sets.Length == counts.Length && sets.Zip(counts).All(s =>
            distinct ? UcobReplay.AreDistinct(s.First, s.Second) : s.First is { } roles && roles.Length == s.Second && roles.All(Enum.IsDefined));

    // The picked bearings keep a dragon and the roll fills the rest; which dragon stands where stays rolled.
    private static List<int> PickDragons(IReadOnlyList<int> rolled, bool[] picks)
    {
        var there = rolled.OrderByDescending(slot => picks[slot]).Take(DragonCount).ToHashSet();
        return rolled.Where(there.Contains).ToList();
    }

    private static IReadOnlyList<IReadOnlyList<int>> DiveOrder(IReadOnlyList<int> dragonSlots)
    {
        var clockwise = dragonSlots.Order().ToList();
        return [clockwise.Take(2).ToList(), clockwise.Skip(2).Take(1).ToList(), clockwise.Skip(3).ToList()];
    }

    private static IReadOnlyList<PartyRole> RollDivebombs(Rng rng, PartyRole?[] picks)
    {
        var kept = picks.Select((p, i) => p is { } role && Array.IndexOf(picks, role) == i ? p : null).ToArray();
        var pool = rng.Shuffle(Enum.GetValues<PartyRole>()).Where(r => !kept.Contains(r)).ToList();
        var next = 0;
        return kept.Select(p => p ?? pool[next++]).ToList();
    }

    // UNVERIFIED: the third fire never tethers the one still Firescorched from the second.
    private static IReadOnlyList<PartyRole> RollFire(Rng rng, PartyRole?[] picks)
    {
        var roles = Enum.GetValues<PartyRole>();
        var fire = new List<PartyRole>();
        for (var i = 0; i < FireTethers; i++)
        {
            var pool = i == 2 ? roles.Where(r => r != fire[FireTakenAlone]).ToArray() : roles;
            fire.Add(picks[i] is { } pick && pool.Contains(pick) ? pick : rng.NextObj(pool));
        }
        return fire;
    }

    // The sets share out the whole party; a role picked for two sets keeps the first.
    private static IReadOnlyList<IReadOnlyList<PartyRole>> RollDistinct(Rng rng, int[] counts, PartyRole?[] includes)
    {
        var kept = includes.Select((p, i) => p is { } role && Array.IndexOf(includes, role) == i ? p : null).ToArray();
        var pool = new Queue<PartyRole>(rng.Shuffle(Enum.GetValues<PartyRole>()).Where(r => !kept.Contains(r)));
        return counts.Select((count, set) =>
        {
            var picked = kept[set] is { } role ? new List<PartyRole> { role } : [];
            while (picked.Count < count) picked.Add(pool.Dequeue());
            return (IReadOnlyList<PartyRole>)picked;
        }).ToList();
    }

    public static Vector2 DragonPosition(int slot)
    {
        var angle = slot * MathF.PI / 4f;
        return new Vector2(MathF.Sin(angle), -MathF.Cos(angle)) * DragonDistance;
    }
}
