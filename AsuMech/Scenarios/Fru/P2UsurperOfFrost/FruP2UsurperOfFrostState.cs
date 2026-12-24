using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P2UsurperOfFrost;

// The rolls of the mechanics a run plays, in the order the phase meets them. A practice rolls only
// its own mechanic. Every time is counted from the Usurper's spawn.
public sealed class FruP2UsurperOfFrostState
{
    public const float TargetableAt = 4.1f;
    public const float FirstSlapAt = 10.35f;
    public const float SecondSlapAt = 16.98f;
    public const float SecondSlapHits = 19.55f;

    public P2Practice Practice { get; }
    public DiamondDustRolls? DiamondDust { get; }
    public MirrorMirrorRolls? MirrorMirror { get; }
    public LightRampantRolls? LightRampant { get; }
    public IceVeilRolls? IceVeil { get; }

    public FruP2UsurperOfFrostState(Rng rng, PartyRole playerRole, FruP2UsurperOfFrostStateOverrides overrides, IReadOnlyList<PartyRole>? chainRing = null)
    {
        Practice = overrides.Practice;
        if (Plays(P2Practice.DiamondDust)) DiamondDust = new DiamondDustRolls(rng, overrides);
        if (Plays(P2Practice.MirrorMirror)) MirrorMirror = new MirrorMirrorRolls(rng, overrides);
        if (Plays(P2Practice.LightRampant)) LightRampant = new LightRampantRolls(rng, playerRole, overrides, chainRing);
        if (Plays(P2Practice.IceVeil)) IceVeil = new IceVeilRolls(rng);
    }

    // A peer's shadow of the host's roll (see IMultiplayerReplayable): nothing rolled.
    public FruP2UsurperOfFrostState(P2Practice practice, DiamondDustRolls? diamondDust, MirrorMirrorRolls? mirrorMirror, LightRampantRolls? lightRampant, IceVeilRolls? iceVeil)
    {
        Practice = practice;
        DiamondDust = diamondDust;
        MirrorMirror = mirrorMirror;
        LightRampant = lightRampant;
        IceVeil = iceVeil;
    }

    public bool Plays(P2Practice mechanic) => Practice == P2Practice.WholePhase || Practice == mechanic;

    // Octants clockwise from north.
    public static Vector3 Point(float octant, float radius)
        => new(MathF.Sin(octant * MathF.PI / 4) * radius, 0, -MathF.Cos(octant * MathF.PI / 4) * radius);

    // Axe or Scythe Kick, four Frigid Stone markers on the supports or the DPS, icicles walking in
    // from a random intercard, the Frozen Mirror on a random spoke, the gaze from another, and Twin
    // Stillness or Silence.
    public sealed class DiamondDustRolls
    {
        public static float HolyAt(int wave) => 55.68f + wave * (4.7f / 3f);
        public const int HolyWaves = 4;
        public const float PuddleShowsAfterHoly = 0.9f;
        public const float PuddleFadesAfterShowing = 10.86f;
        public static float PuddleFadesAt(int wave) => HolyAt(wave) + PuddleShowsAfterHoly + PuddleFadesAfterShowing;
        public const float IceStart = 64.15f;
        public const float IceEnd = 76.43f;

        public int FirstIcicle { get; }
        public bool SupportsMarked { get; }
        public bool Axe { get; }
        public int MirrorOctant { get; }
        public bool Stillness { get; }
        public int GazeOctant { get; }

        public DiamondDustRolls(Rng rng, FruP2UsurperOfFrostStateOverrides overrides)
        {
            FirstIcicle = overrides.FirstIcicle ?? rng.Next(4);
            SupportsMarked = overrides.SupportsMarked ?? rng.NextBool();
            Axe = overrides.Axe ?? rng.NextBool();
            MirrorOctant = overrides.MirrorOctant ?? rng.Next(8);
            Stillness = overrides.Stillness ?? rng.NextBool();
            GazeOctant = overrides.GazeOctant ?? rng.Next(8);
        }

        private DiamondDustRolls(int firstIcicle, bool supportsMarked, bool axe, int mirrorOctant, bool stillness, int gazeOctant)
        {
            FirstIcicle = firstIcicle;
            SupportsMarked = supportsMarked;
            Axe = axe;
            MirrorOctant = mirrorOctant;
            Stillness = stillness;
            GazeOctant = gazeOctant;
        }

        public static DiamondDustRolls? FromNetworkReplay(int firstIcicle, bool supportsMarked, bool axe, int mirrorOctant, bool stillness, int gazeOctant)
            => firstIcicle is >= 0 and < 4 && mirrorOctant is >= 0 and < 8 && gazeOctant is >= 0 and < 8
                ? new(firstIcicle, supportsMarked, axe, mirrorOctant, stillness, gazeOctant)
                : null;

        public Vector3 MirrorPosition => Point(MirrorOctant, 10);
        public Vector3 GazePosition => Point(GazeOctant, 20);

        public bool Marked(PartyRole role) => ((int)role < 4) == SupportsMarked;

        public IEnumerable<Vector3> Icicles(int wave)
        {
            int[] offsets = wave == 0 ? [0, 4] : wave == 1 ? [1, 3, 5, 7] : [2, 6];
            return offsets.Select(offset => Point(FirstIcicle + offset, 16));
        }
    }

    // Hallowed Ray on anyone; the blue mirror on any spoke, the two reds 90° apart on two others;
    // Banish as pairs or spreads.
    public sealed class MirrorMirrorRolls
    {
        public const float MirrorRadius = 20f;
        public const float BossDistance = 7.5f;
        private const int ClearRedSpots = 6;

        public int BlueOctant { get; }
        public int FirstRedOctant { get; }
        public PartyRole RayTarget { get; }
        public bool Pairs { get; }
        public bool SupportPairs { get; }

        public MirrorMirrorRolls(Rng rng, FruP2UsurperOfFrostStateOverrides overrides)
        {
            var blue = rng.Next(8);
            var red = rng.Next(ClearRedSpots);
            var rayTarget = (PartyRole)rng.Next(8);
            var pairs = rng.NextBool();
            var supportPairs = rng.NextBool();
            BlueOctant = overrides.BlueOctant ?? blue;
            var reds = Enumerable.Range(0, 8).Where(r => RedsClearOfBlue(r, BlueOctant)).ToArray();
            FirstRedOctant = overrides.FirstRedOctant is { } forced && RedsClearOfBlue(forced, BlueOctant) ? forced : reds[red];
            RayTarget = overrides.RayTarget ?? rayTarget;
            Pairs = overrides.MirrorBanishPairs ?? pairs;
            SupportPairs = overrides.MirrorBanishSupportPairs ?? supportPairs;
        }

        private MirrorMirrorRolls(int blueOctant, int firstRedOctant, PartyRole rayTarget, bool pairs)
        {
            BlueOctant = blueOctant;
            FirstRedOctant = firstRedOctant;
            RayTarget = rayTarget;
            Pairs = pairs;
        }

        public static MirrorMirrorRolls? FromNetworkReplay(int blueOctant, int firstRedOctant, PartyRole rayTarget, bool pairs)
            => blueOctant is >= 0 and < 8 && firstRedOctant is >= 0 and < 8 && RedsClearOfBlue(firstRedOctant, blueOctant) && Enum.IsDefined(rayTarget)
                ? new(blueOctant, firstRedOctant, rayTarget, pairs)
                : null;

        private static bool RedsClearOfBlue(int first, int blue) => first != blue && (first + 2) % 8 != blue;

        public int[] RedOctants => [FirstRedOctant, (FirstRedOctant + 2) % 8];

        public Vector3 Blue => Point(BlueOctant, MirrorRadius);
        // Where a bot holding her lets her walk for the kicks; a person drags her.
        public Vector3 BossSpot => Point(BlueOctant + 4, BossDistance);
    }

    // Two Luminous Hammer baiters; the other six chained in a loop that takes the six towers, two of
    // them neighbours on the loop marked for Powerful Light; two waves of orbs, north or south first;
    // Banish as pairs or spreads. The slots number the loop the strat's ring makes (the NA conga, or
    // the ring the strat names); the chains themselves follow where the six stand.
    public sealed class LightRampantRolls
    {
        public const float CastAt = 127.84f;
        public const float CursesAt = 143.59f;
        public const float TowerAt = 144f;
        public const float PowerfulLightAt = 149.73f;
        public const float CursesEndAt = 152.64f;
        public static float HammerAt(int wave) => 140.69f + 1.58f * wave;
        public const int HammerWaves = 5;
        public const float TowerRadius = 4f;

        private static readonly PartyRole[] PuddlePriority =
            [PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.ShieldHealer,
             PartyRole.MeleeDpsA, PartyRole.MainTank, PartyRole.MeleeDpsB, PartyRole.OffTank];

        // 0-5: the strat's chained loop, alternating north and south group; 6-7: the hammer baiters.
        private readonly PartyRole[] slots;

        public IReadOnlyList<PartyRole> InitiallySteeped { get; }
        public int WeightSlot { get; }
        public PartyRole ChainStartsBeside { get; }
        public bool NorthOrbsFirst { get; }
        public bool Pairs { get; }
        public bool SupportPairs { get; }
        public bool PreFormation { get; }

        public LightRampantRolls(Rng rng, PartyRole playerRole, FruP2UsurperOfFrostStateOverrides overrides, IReadOnlyList<PartyRole>? chainRing = null)
        {
            var roles = rng.Shuffle(Enum.GetValues<PartyRole>());
            var duties = overrides.Duty.Resolve(playerRole);
            var baits = duties.Where(d => d.Value == LightRampantDuty.Bait).Select(d => d.Role);
            var tethers = duties.Where(d => d.Value == LightRampantDuty.Tether).Select(d => d.Role).ToList();
            var free = roles.Where(r => !tethers.Contains(r));
            if (overrides.Baiters is { } baiters)
            {
                var (dps, supports) = FruP2UsurperOfFrostStateOverrides.BaiterCounts(baiters);
                free = free.Where(r => r.IsDps()).Take(dps).Concat(free.Where(r => !r.IsDps()).Take(supports));
            }
            var puddles = baits.Concat(free).Concat(roles).Distinct().Take(2)
                               .OrderBy(r => Array.IndexOf(PuddlePriority, r)).ToArray();
            InitiallySteeped = overrides.InitiallySteeped ?? rng.Shuffle(Enum.GetValues<PartyRole>()).Take(4).ToList();
            WeightSlot = overrides.WeightSlot ?? rng.Next(6);
            NorthOrbsFirst = overrides.NorthOrbsFirst ?? rng.NextBool();
            Pairs = overrides.Pairs ?? rng.NextBool();
            SupportPairs = overrides.SupportPairs ?? rng.NextBool();
            PreFormation = overrides.PreFormation;

            var north = new[] { PartyRole.OffTank, PartyRole.MainTank, PartyRole.ShieldHealer, PartyRole.RegenHealer }.Except(puddles).ToList();
            var south = new[] { PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB }.Except(puddles).ToList();
            if (north.Count == 4) { south.Add(north[0]); north.RemoveAt(0); }
            if (south.Count == 4) { north.Add(south[0]); south.RemoveAt(0); }
            slots = chainRing is null ? [.. north, .. south, .. puddles] : [.. chainRing.Except(puddles), .. puddles];
            ChainStartsBeside = overrides.ChainStartsBeside is { } beside && puddles.Contains(beside) ? beside : puddles[rng.Next(2)];
        }

        private LightRampantRolls(PartyRole[] slots, bool northOrbsFirst, bool pairs, bool preFormation)
        {
            this.slots = slots;
            InitiallySteeped = [];
            NorthOrbsFirst = northOrbsFirst;
            Pairs = pairs;
            PreFormation = preFormation;
        }

        public static LightRampantRolls? FromNetworkReplay(IReadOnlyList<PartyRole>? slots, bool northOrbsFirst, bool pairs, bool preFormation = false)
            => slots is { Count: 8 } && slots.All(Enum.IsDefined) && slots.Distinct().Count() == 8
                ? new(slots.ToArray(), northOrbsFirst, pairs, preFormation)
                : null;

        public PartyRole Slot(int index) => slots[index];
        public int Index(PartyRole role) => Array.IndexOf(slots, role);
        public bool BaitsHammer(PartyRole role) => Index(role) >= 6;
        public bool NorthGroup(PartyRole role) => Index(role) % 2 == 0;

        public IEnumerable<PartyRole> Chained => slots.Take(6);
        public IEnumerable<PartyRole> HammerBaiters => slots.Skip(6);

        public int InitialStacks(PartyRole role) => (InitiallySteeped.Contains(role) ? 1 : 0) + (BaitsHammer(role) ? 1 : 0);

        public static Vector3 Tower(int index) => index switch
        {
            0 => new(-8 * MathF.Sqrt(3), 0, -8),
            1 => new(0, 0, 16),
            2 => new(8 * MathF.Sqrt(3), 0, -8),
            3 => new(-8 * MathF.Sqrt(3), 0, 8),
            4 => new(0, 0, -16),
            _ => new(8 * MathF.Sqrt(3), 0, 8),
        };

        public Vector3[] Orbs(bool first)
            => first == NorthOrbsFirst ? [Tower(4), Tower(5), Tower(3)] : [Tower(1), Tower(2), Tower(0)];
    }

    // The order the party brings the four Crystals of Light down in.
    //
    // Simplification: the sim deals no damage, so the crystals and the Ice Veil fall on the clock of
    // a clearing party. A Crystal of Light a Sinbound Blizzard reached never falls.
    public sealed class IceVeilRolls
    {
        public const float AbsoluteZeroAt = 179.26f;
        public const float CrystalsSpawnAt = 211.19f;
        public const float CrystalsTetheredAt = 215.09f;
        public const float EndlessIceAgeAt = 216.05f;
        public const float LightTethersAt = 227.05f;
        public const float IcecrusherAt = 251.86f;
        // Retail's falls as Endless Ice Age's bar ends; a second sooner here, so the cast is cut.
        public const float VeilFallsAt = 255.16f;
        public const float LightRadius = 15f;
        public const float DarkRadius = 8f;

        public static readonly float[] StormAt = [222.08f, 225.53f, 228.81f, 232.12f, 235.42f, 238.72f];
        public static readonly float[] BlizzardAt = [221.19f, 226.58f, 231.96f, 237.38f, 242.67f, 247.98f];
        public static readonly float[] HiemalRayAt = [231.91f, 233.84f, 235.93f];
        private static readonly float[] FallTimes = [235.81f, 236.44f, 238.68f, 240.63f];

        // Light i stands on cardinal i clockwise from north; dark i on the intercard after it.
        public IReadOnlyList<int> FallOrder => fallOrder;
        private readonly int[] fallOrder;

        public IceVeilRolls(Rng rng)
        {
            fallOrder = rng.Shuffle(Enumerable.Range(0, 4).ToArray()).ToArray();
        }

        private IceVeilRolls(int[] fallOrder) => this.fallOrder = fallOrder;

        public static IceVeilRolls? FromNetworkReplay(IReadOnlyList<int>? fallOrder)
            => fallOrder is not null && fallOrder.Order().SequenceEqual(Enumerable.Range(0, 4)) ? new(fallOrder.ToArray()) : null;

        public float LightFallsAt(int light) => FallTimes[Array.IndexOf(fallOrder, light)];
        public static float LastLightFallsAt => FallTimes[^1];

        public static Vector3 LightCrystal(int light) => Point(light * 2, LightRadius);
        public static Vector3 DarkCrystal(int dark) => Point(dark * 2 + 1, DarkRadius);
    }
}
