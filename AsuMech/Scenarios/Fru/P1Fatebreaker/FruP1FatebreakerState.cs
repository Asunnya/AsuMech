using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P1Fatebreaker;

// The rolls of the mechanics a run plays, in the order the phase meets them. A practice rolls only
// its own mechanic. Every time is counted from 3s before the opening Cyclonic Break.
public sealed class FruP1FatebreakerState
{
    public const float CyclonicBaitAt = 10.1f;
    public const float SinboundAt = 45.79f;
    public const float ImageCyclonicBaitAt = 52.09f;
    public const float FirstPowderMarkHits = 19.96f;
    public const float SecondPowderMarkHits = 125.99f;

    public P1Practice Practice { get; }
    public UtopianSkyRolls? UtopianSky { get; }
    public TurnOfTheHeavensRolls? TurnOfTheHeavens { get; }
    public FallOfFaithRolls? FallOfFaith { get; }

    public FruP1FatebreakerState(Rng rng, PartyRole playerRole, FruP1FatebreakerStateOverrides overrides)
    {
        Practice = overrides.Practice;
        if (Plays(P1Practice.UtopianSky)) UtopianSky = new UtopianSkyRolls(rng, overrides);
        if (Plays(P1Practice.TurnOfTheHeavens)) TurnOfTheHeavens = new TurnOfTheHeavensRolls(rng, playerRole, overrides);
        if (Plays(P1Practice.FallOfFaith)) FallOfFaith = new FallOfFaithRolls(rng, playerRole, overrides);
    }

    // A peer's shadow of the host's roll (see IMultiplayerReplayable): nothing rolled.
    public FruP1FatebreakerState(P1Practice practice, UtopianSkyRolls? utopianSky, TurnOfTheHeavensRolls? turnOfTheHeavens, FallOfFaithRolls? fallOfFaith)
    {
        Practice = practice;
        UtopianSky = utopianSky;
        TurnOfTheHeavens = turnOfTheHeavens;
        FallOfFaith = fallOfFaith;
    }

    public bool Plays(P1Practice mechanic) => FruP1FatebreakerPractice.Plays(Practice, mechanic);

    // Cyclonic Break and Utopian Sky each fire or lightning; three of the eight images cut a line each,
    // one on every axis but the safe one; Sinbound Fire III lands on the tanks or on the healers.
    public sealed class UtopianSkyRolls
    {
        public bool CyclonicFire { get; }
        public bool UtopianFire { get; }
        // 0 N-S, 1 NE-SW, 2 E-W, 3 NW-SE.
        public int SafeAxis { get; }
        // Octants clockwise from north, one per unsafe axis.
        public IReadOnlyList<int> ActiveImages { get; }
        public bool FireOnTanks { get; }

        public UtopianSkyRolls(Rng rng, FruP1FatebreakerStateOverrides overrides)
        {
            var cyclonicFire = rng.NextBool();
            var utopianFire = rng.NextBool();
            var safeAxis = rng.Next(4);
            var farEnds = Enumerable.Range(0, 4).Select(_ => rng.NextBool()).ToList();
            var fireOnTanks = rng.NextBool();
            CyclonicFire = overrides.CyclonicFire ?? cyclonicFire;
            UtopianFire = overrides.UtopianFire ?? utopianFire;
            SafeAxis = overrides.SafeAxis ?? safeAxis;
            ActiveImages = UnsafeAxes(SafeAxis)
                .Select(axis => axis + (farEnds[axis] ? 4 : 0)).ToList();
            FireOnTanks = overrides.FireOnTanks ?? fireOnTanks;
        }

        // Only what the Ai reads.
        private UtopianSkyRolls(bool cyclonicFire, bool utopianFire, int safeAxis, int[] activeImages)
        {
            CyclonicFire = cyclonicFire;
            UtopianFire = utopianFire;
            SafeAxis = safeAxis;
            ActiveImages = activeImages;
        }

        public static UtopianSkyRolls? FromNetworkReplay(bool cyclonicFire, bool utopianFire, int safeAxis, IReadOnlyList<int>? activeImages)
            => safeAxis is >= 0 and < 4 && activeImages is not null && activeImages.All(octant => octant is >= 0 and < 8)
               && activeImages.Select(octant => octant % 4).SequenceEqual(UnsafeAxes(safeAxis))
                ? new(cyclonicFire, utopianFire, safeAxis, activeImages.ToArray())
                : null;

        private static IEnumerable<int> UnsafeAxes(int safeAxis) => Enumerable.Range(0, 4).Where(axis => axis != safeAxis);

        public static Vector3 ImagePosition(int octant) => FruP1Geometry.Point(octant, 20);

        public IEnumerable<PartyRole> FireTargets => FireOnTanks
            ? [PartyRole.MainTank, PartyRole.OffTank]
            : [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    }

    // The image's Cyclonic Break fire or lightning; Turn of the Heavens fire or lightning, the halos of
    // flame on the west or the east half; Bound of Faith on two random players.
    public sealed class TurnOfTheHeavensRolls
    {
        public bool CyclonicFire { get; }
        public bool HeavensFire { get; }
        public bool FlameWest { get; }
        public IReadOnlyList<PartyRole> Tethered { get; }

        public TurnOfTheHeavensRolls(Rng rng, PartyRole playerRole, FruP1FatebreakerStateOverrides overrides)
        {
            var cyclonicFire = rng.NextBool();
            var heavensFire = rng.NextBool();
            var flameWest = rng.NextBool();
            CyclonicFire = overrides.ImageCyclonicFire ?? cyclonicFire;
            HeavensFire = overrides.HeavensFire ?? heavensFire;
            FlameWest = overrides.FlameWest ?? flameWest;
            var duties = overrides.BoundOfFaith.Resolve(playerRole);
            var forced = duties.Where(d => d.Value == BoundOfFaithDuty.Tethered).Select(d => d.Role);
            var refused = duties.Where(d => d.Value == BoundOfFaithDuty.Untethered).Select(d => d.Role).ToList();
            Tethered = forced.Concat(rng.Shuffle(Enum.GetValues<PartyRole>()).Where(r => !refused.Contains(r)))
                .Concat(refused).Distinct().Take(2).ToList();
        }

        private TurnOfTheHeavensRolls(bool cyclonicFire, bool heavensFire, bool flameWest, PartyRole[] tethered)
        {
            CyclonicFire = cyclonicFire;
            HeavensFire = heavensFire;
            FlameWest = flameWest;
            Tethered = tethered;
        }

        public static TurnOfTheHeavensRolls? FromNetworkReplay(bool cyclonicFire, bool heavensFire, bool flameWest, IReadOnlyList<PartyRole>? tethered)
            => tethered is { Count: 2 } && tethered.All(Enum.IsDefined) && tethered[0] != tethered[1]
                ? new(cyclonicFire, heavensFire, flameWest, tethered.ToArray())
                : null;

        // The halos that don't match the element only blast their own spot: the safe half.
        public bool SmallHalosWest => HeavensFire ^ FlameWest;

        public bool IsTethered(PartyRole role) => Tethered.Contains(role);

        public static bool IsSupport(PartyRole role) => role < PartyRole.MeleeDpsA;
    }

    // Four Fall of Faith tethers on four random players, each fire or lightning; Burnt Strike fire or
    // lightning with its three towers on the west or the east edge, six soakers split 1/1/4, 1/2/3 or 2/2/2.
    public sealed class FallOfFaithRolls
    {
        public static readonly float[] FaithCastAt = [88.64f, 91.76f, 94.27f, 96.78f];
        public const float FaithCastSeconds = 8.98f;
        public static float FaithResolveAt(int k) => FaithCastAt[k] + FaithCastSeconds;
        public static float FaithHitAt(int k) => FaithResolveAt(k) + 4.07f;

        // North, middle, south.
        public static readonly int[][] TowerPatterns =
        [
            [1, 1, 4], [1, 4, 1], [4, 1, 1],
            [1, 2, 3], [1, 3, 2], [2, 1, 3], [2, 3, 1], [3, 1, 2], [3, 2, 1],
            [2, 2, 2],
        ];

        public IReadOnlyList<PartyRole> Tethered { get; }
        public IReadOnlyList<bool> FaithFire { get; }
        public bool TowersWest { get; }
        public bool TowersFire { get; }
        public IReadOnlyList<int> TowerSoakers { get; }

        public FallOfFaithRolls(Rng rng, PartyRole playerRole, FruP1FatebreakerStateOverrides overrides)
        {
            var duties = overrides.Tether.Resolve(playerRole);
            var refused = duties.Where(d => d.Value == FallOfFaithTether.None).Select(d => d.Role).ToList();
            var forced = duties.Where(d => d.Value != FallOfFaithTether.None).ToList();
            var free = rng.Shuffle(Enum.GetValues<PartyRole>())
                .Where(r => !refused.Contains(r) && forced.All(f => f.Role != r))
                .Concat(refused).ToList();
            var slots = new PartyRole[4];
            var taken = new bool[4];
            foreach (var (role, slot) in forced)
            {
                var index = (int)slot - 1;
                if (taken[index]) { free.Insert(0, role); continue; }
                slots[index] = role;
                taken[index] = true;
            }
            for (var i = 0; i < 4; i++)
            {
                if (taken[i]) continue;
                slots[i] = free[0];
                free.RemoveAt(0);
            }
            Tethered = slots;
            var faithFire = Enumerable.Range(0, 4).Select(_ => rng.NextBool()).ToList();
            var towersWest = rng.NextBool();
            var towersFire = rng.NextBool();
            var towerPattern = rng.Next(TowerPatterns.Length);
            FaithFire = Enumerable.Range(0, 4).Select(k => overrides.FaithFire.ElementAtOrDefault(k) ?? faithFire[k]).ToList();
            TowersWest = overrides.TowersWest ?? towersWest;
            TowersFire = overrides.TowersFire ?? towersFire;
            TowerSoakers = TowerPatterns[overrides.TowerPattern ?? towerPattern];
        }

        private FallOfFaithRolls(PartyRole[] tethered, bool[] faithFire, bool towersWest, bool towersFire, int[] towerSoakers)
        {
            Tethered = tethered;
            FaithFire = faithFire;
            TowersWest = towersWest;
            TowersFire = towersFire;
            TowerSoakers = towerSoakers;
        }

        public static FallOfFaithRolls? FromNetworkReplay(
            IReadOnlyList<PartyRole>? tethered, IReadOnlyList<bool>? faithFire, bool towersWest, bool towersFire, IReadOnlyList<int>? towerSoakers)
            => tethered is { Count: 4 } && tethered.All(Enum.IsDefined) && tethered.Distinct().Count() == 4 && faithFire is { Count: 4 }
               && towerSoakers is not null && TowerPatterns.Any(pattern => pattern.SequenceEqual(towerSoakers))
                ? new(tethered.ToArray(), faithFire.ToArray(), towersWest, towersFire, towerSoakers.ToArray())
                : null;

        public int FaithIndex(PartyRole role) => Array.IndexOf(Tethered.ToArray(), role);

        public float TowerSide => TowersWest ? -1f : 1f;

        public Vector3 Tower(int index) => index switch
        {
            0 => new(TowerSide * 13.11f, 0, -9.18f),
            1 => new(TowerSide * 16f, 0, 0),
            _ => new(TowerSide * 13.11f, 0, 9.18f),
        };
    }
}
