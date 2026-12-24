using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P3OracleOfDarkness;

// Short fire: two DPS and a support; medium: a DPS and a support; long: two supports and a DPS.
// Either the long DPS or the short support holds Dark Blizzard instead of fire.
public enum RelativityDebuff { ShortDps, ShortSupport, MediumDps, MediumSupport, LongSupport, LongDps }

// The rolls of the mechanics a run plays, in the order the phase meets them. A practice rolls only
// its own mechanic. Every time is counted from the Ice Veil's fall.
public sealed class FruP3OracleOfDarknessState
{
    public const float HellsJudgmentAt = 26.77f;
    public const float OracleTakesTheCentreAt = 33.91f;

    public FruP3Practice Practice { get; }
    public UltimateRelativityRolls? UltimateRelativity { get; }
    public ApocalypseRolls? Apocalypse { get; }

    public FruP3OracleOfDarknessState(Rng rng, PartyRole playerRole, FruP3OracleOfDarknessStateOverrides overrides)
    {
        Practice = overrides.Practice;
        if (Plays(FruP3Practice.UltimateRelativity)) UltimateRelativity = new UltimateRelativityRolls(rng, playerRole, overrides);
        if (Plays(FruP3Practice.Apocalypse)) Apocalypse = new ApocalypseRolls(rng, playerRole, overrides);
    }

    // A peer's shadow of the host's roll (see IMultiplayerReplayable): nothing rolled.
    public FruP3OracleOfDarknessState(FruP3Practice practice, UltimateRelativityRolls? ultimateRelativity, ApocalypseRolls? apocalypse)
    {
        Practice = practice;
        UltimateRelativity = ultimateRelativity;
        Apocalypse = apocalypse;
    }

    public bool Plays(FruP3Practice mechanic) => Practice == FruP3Practice.WholePhase || Practice == mechanic;

    // Three waves of fire and Unholy Darkness, each followed by the hourglasses of that wave
    // lasering their nearest player and sweeping. Short and medium players save their Return after
    // the first sweep, long players after the second; everyone is then stunned, rewound, and resolves
    // Shadoweye (long), Dark Eruption (short, medium support) or Dark Water (medium DPS).
    public sealed class UltimateRelativityRolls
    {
        public const float CastAt = 35.03f;
        public const float AssignAt = 45.84f;
        public static float FireAt(int wave) => wave switch { 0 => 56.92f, 1 => 66.89f, _ => 76.9f };
        public static float LaserStartAt(int wave) => wave switch { 0 => 57.99f, 1 => 68f, _ => 79f };
        public static float HourglassFlowAt(int wave) => wave switch { 0 => 55.89f, 1 => 60.9f, _ => 65.9f };
        public static float LaserHitAt(int wave, int shot) => (wave switch { 0 => 62.06f, 1 => 72.07f, _ => 83.07f }) + (shot == 0 ? 0f : 2.05f + (shot - 1) * 1.07f);
        public const int LaserShots = 10;
        public static float ReturnAt(bool earlyReturn) => earlyReturn ? 61.83f : 71.81f;
        public const float StunAt = 85.84f;
        public const float RewindAt = 86.86f;
        public const float FinalAt = 88.92f;
        public const float StunEndAt = 89.84f;
        public const float ShellCrusherAt = 93.17f;

        private readonly Dictionary<PartyRole, RelativityDebuff> debuffs = new();
        private readonly PartyRole[] darkness = new PartyRole[3];

        public bool DpsIce { get; }
        // Eighths of a turn the hourglass layout is turned from its base.
        public int North { get; }
        public int ClockwiseMask { get; }
        public PartyRole ShellCrusherTarget { get; }

        public UltimateRelativityRolls(Rng rng, PartyRole playerRole, FruP3OracleOfDarknessStateOverrides overrides)
        {
            var dps = rng.Shuffle(PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps);
            var supports = rng.Shuffle(PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer);
            var deck = new RelativityDebuff[8];
            deck[(int)dps[0]] = RelativityDebuff.LongDps;
            deck[(int)dps[1]] = RelativityDebuff.MediumDps;
            deck[(int)dps[2]] = RelativityDebuff.ShortDps;
            deck[(int)dps[3]] = RelativityDebuff.ShortDps;
            deck[(int)supports[0]] = RelativityDebuff.ShortSupport;
            deck[(int)supports[1]] = RelativityDebuff.MediumSupport;
            deck[(int)supports[2]] = RelativityDebuff.LongSupport;
            deck[(int)supports[3]] = RelativityDebuff.LongSupport;
            // A pick names its seat's own group's debuff, so a seat only ever trades within its group.
            var forced = overrides.Fire.Resolve(playerRole).Select(f => (f.Role, Debuff(f.Role, f.Value))).ToList();
            foreach (var (role, debuff) in ForcedDeal.Swap(rng, deck, forced, (wanted, card) => card == wanted))
                DiagnosticLog.Warn($"[FruP3OracleOfDarkness] {role} asked for {debuff}, already held by other seats -- leaving {role} to the roll.");
            foreach (var role in dps.Concat(supports)) debuffs[role] = deck[(int)role];
            if (overrides.Debuffs is { } pinned)
                foreach (var (role, debuff) in pinned) debuffs[role] = debuff;
            DpsIce = overrides.DpsIce ?? rng.NextBool();
            North = overrides.North ?? rng.Next(8);
            ClockwiseMask = overrides.ClockwiseMask ?? rng.Next(256);
            for (var wave = 0; wave < 3; wave++)
            {
                var w = wave;
                var valid = Enum.GetValues<PartyRole>().Where(role => CanTakeDarkness(role, w) && !darkness.Take(w).Contains(role)).ToArray();
                darkness[wave] = overrides.Darkness?[wave] ?? valid[rng.Next(valid.Length)];
            }
            ShellCrusherTarget = overrides.ShellCrusherTarget ?? rng.NextRole();
        }

        private UltimateRelativityRolls(IReadOnlyList<RelativityDebuff> debuffs, bool dpsIce, int north, int clockwiseMask)
        {
            foreach (var role in Enum.GetValues<PartyRole>()) this.debuffs[role] = debuffs[(int)role];
            DpsIce = dpsIce;
            North = north;
            ClockwiseMask = clockwiseMask;
        }

        private static readonly RelativityDebuff[] SupportDeal =
            [RelativityDebuff.ShortSupport, RelativityDebuff.MediumSupport, RelativityDebuff.LongSupport, RelativityDebuff.LongSupport];
        private static readonly RelativityDebuff[] DpsDeal =
            [RelativityDebuff.ShortDps, RelativityDebuff.ShortDps, RelativityDebuff.MediumDps, RelativityDebuff.LongDps];

        public static UltimateRelativityRolls? FromNetworkReplay(IReadOnlyList<RelativityDebuff>? debuffs, bool dpsIce, int north, int clockwiseMask)
            => debuffs is { Count: 8 } && debuffs.Take(4).Order().SequenceEqual(SupportDeal) && debuffs.Skip(4).Order().SequenceEqual(DpsDeal)
               && north is >= 0 and < 8 && clockwiseMask is >= 0 and < 256
                ? new(debuffs, dpsIce, north, clockwiseMask)
                : null;

        public RelativityDebuff Debuff(PartyRole role) => debuffs[role];

        private static RelativityDebuff Debuff(PartyRole role, RelativityFire fire) => (fire, role.IsDps()) switch
        {
            (RelativityFire.Short, true) => RelativityDebuff.ShortDps,
            (RelativityFire.Short, false) => RelativityDebuff.ShortSupport,
            (RelativityFire.Medium, true) => RelativityDebuff.MediumDps,
            (RelativityFire.Medium, false) => RelativityDebuff.MediumSupport,
            (_, true) => RelativityDebuff.LongDps,
            _ => RelativityDebuff.LongSupport,
        };

        public PartyRole IceHolder => debuffs.First(d => d.Value == (DpsIce ? RelativityDebuff.LongDps : RelativityDebuff.ShortSupport)).Key;

        public PartyRole Darkness(int wave) => darkness[wave];

        public static int FireWave(RelativityDebuff debuff) => debuff switch
        {
            RelativityDebuff.ShortDps or RelativityDebuff.ShortSupport => 0,
            RelativityDebuff.MediumDps or RelativityDebuff.MediumSupport => 1,
            _ => 2,
        };

        public bool HasFire(PartyRole role, int wave) => role != IceHolder && FireWave(Debuff(role)) == wave;

        public bool EarlyReturn(PartyRole role) => FireWave(Debuff(role)) < 2;
        public bool Shadoweye(PartyRole role) => !EarlyReturn(role);
        public bool DarkWater(PartyRole role) => Debuff(role) == RelativityDebuff.MediumDps;
        public bool DarkEruption(PartyRole role) => EarlyReturn(role) && !DarkWater(role);

        private bool CanTakeDarkness(PartyRole role, int wave) => FireWave(Debuff(role)) != wave;

        // Clock 0 = north before the layout's turn; the hourglasses of each wave sit at fixed clocks.
        public static int Wave(int clock) => clock switch { 7 or 1 or 4 => 0, 5 or 3 or 0 => 1, _ => 2 };
        public bool Clockwise(int clock) => (ClockwiseMask & (1 << clock)) != 0;

        public Vector3 Direction(int clock)
            => new(MathF.Sin((clock + North) * MathF.PI / 4), 0, -MathF.Cos((clock + North) * MathF.PI / 4));

        public Vector3 Hourglass(int clock) => Direction(clock) * 9.5f;
        public byte HourglassSlot(int clock) => (byte)(FruConstants.MapEffect.RelativityFirstHourglass + (clock + North) % 8);
    }

    // Dark Water at three durations on two players each (two get none), the Apocalypse lights rolling
    // around the ring from a random spoke, Spirit Taker on a random player, and Darkest Dance on the
    // farthest.
    public sealed class ApocalypseRolls
    {
        public const float BlackHaloAt = 104.42f;
        public const float RingRadius = 14f;
        public const float WaterTargetedAt = 126.98f;
        public const float WaterAppliedAt = 127.47f;
        public static float WaterAt(int duration) => duration switch { 1 => 137.53f, 2 => 156.56f, _ => 165.54f };
        public static float WaterMarkerAt(int duration) => duration switch { 1 => 132.43f, 2 => 150.44f, _ => 160.44f };
        public const float SpiritTakerAt = 139.59f;
        public const float DarkEruptionAt = 150.75f;
        public static float WaveAt(int wave) => 147.98f + 2.01f * wave;
        public const int WaveCount = 6;
        public static float LightBeatAt(int beat) => 136.87f + 2f * beat;
        public const int LightBeatCount = 5;
        public const float DarkestDanceAt = 158.66f;
        public const float DanceLandsAt = 159.76f;

        // Eighths of a turn from north where the first lights go up.
        public int Rotation { get; }
        public bool Clockwise { get; }
        // Indexed by PartyRole: 0 = no Dark Water, else its duration slot 1-3.
        public IReadOnlyList<int> WaterDurations { get; }
        public PartyRole SpiritTakerTarget { get; }

        public ApocalypseRolls(Rng rng, PartyRole playerRole, FruP3OracleOfDarknessStateOverrides overrides)
        {
            Rotation = overrides.Rotation ?? rng.Next(4);
            Clockwise = overrides.Clockwise ?? rng.NextBool();
            if (overrides.WaterDurations is { } pinned) WaterDurations = pinned;
            else
            {
                var waters = rng.Shuffle(WaterDeal).ToArray();
                foreach (var (role, water) in ForcedDeal.Swap(rng, waters, overrides.DarkWater.Resolve(playerRole), (wanted, duration) => duration == (int)wanted))
                    DiagnosticLog.Warn($"[FruP3OracleOfDarkness] {role} asked for {FruP3OracleOfDarknessStateOverrides.Label(water)}, already held by "
                        + $"{FruP3OracleOfDarknessStateOverrides.SeatsPerWater} seats -- leaving {role} to the roll.");
                WaterDurations = waters;
            }
            SpiritTakerTarget = overrides.SpiritTakerTarget ?? rng.NextRole();
        }

        private ApocalypseRolls(IReadOnlyList<int> waterDurations, int rotation, bool clockwise)
        {
            WaterDurations = waterDurations;
            Rotation = rotation;
            Clockwise = clockwise;
        }

        private static readonly int[] WaterDeal = [0, 0, 1, 1, 2, 2, 3, 3];

        public static ApocalypseRolls? FromNetworkReplay(IReadOnlyList<int>? waterDurations, int rotation, bool clockwise)
            => waterDurations != null && waterDurations.Order().SequenceEqual(WaterDeal) && rotation is >= 0 and < 4
                ? new(waterDurations.ToList(), rotation, clockwise)
                : null;

        public int WaterDuration(PartyRole role) => WaterDurations[(int)role];

        public IEnumerable<PartyRole> WaterHolders(int duration)
            => Enum.GetValues<PartyRole>().Where(role => WaterDuration(role) == duration);

        // The center goes off in the first two waves, twice each, then each step's pair of opposite
        // spokes, three steps at a time.
        public IEnumerable<Vector3> Explosions(int wave)
        {
            if (wave < 2)
            {
                yield return Vector3.Zero;
                yield return Vector3.Zero;
            }
            for (var step = Math.Max(0, wave - 2); step <= wave; step++)
            {
                yield return SpokePosition(Spoke(step));
                yield return SpokePosition(Spoke(step) + 4);
            }
        }

        // Eighths of a turn clockwise from north.
        public int Spoke(int step) => ((Rotation + (Clockwise ? step : -step)) % 8 + 8) % 8;

        public static Vector3 SpokePosition(int spoke)
        {
            var angle = spoke * MathF.PI / 4;
            return new Vector3(MathF.Sin(angle), 0, -MathF.Cos(angle)) * RingRadius;
        }

        // The light beats run ahead of the explosions; the last wave's spokes never light up.
        public static IEnumerable<int> LitSteps(int beat)
            => new[] { beat - 2, beat - 1, beat - 1, beat }.Where(step => step >= 0);
    }
}
