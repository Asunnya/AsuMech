using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P3OracleOfDarkness.FruP3OracleOfDarknessState;
using static AsuMech.Scenarios.Fru.P3OracleOfDarkness.FruP3OracleOfDarknessState.UltimateRelativityRolls;
using static AsuMech.Scenarios.Fru.P3OracleOfDarkness.FruP3OracleOfDarknessState.ApocalypseRolls;

namespace AsuMech.Scenarios.Fru.P3OracleOfDarkness;

public sealed class FruP3OracleOfDarknessAi : IScenarioAi<FruP3OracleOfDarknessState>
{
    public string Name { get; }
    public string Group { get; }

    private readonly Action<UltimateRelativityRolls, SimWorld> ultimateRelativity;
    private readonly Action<ApocalypseRolls, SimWorld> apocalypse;

    private FruP3OracleOfDarknessAi(string name, string group, Action<UltimateRelativityRolls, SimWorld> ultimateRelativity, Action<ApocalypseRolls, SimWorld> apocalypse)
    {
        Name = name;
        Group = group;
        this.ultimateRelativity = ultimateRelativity;
        this.apocalypse = apocalypse;
    }

    public static FruP3OracleOfDarknessAi Na() => new("NA", "NA",
        new UltimateRelativity(UltimateRelativity.Layout.Na).Run, new Apocalypse().Run);

    public static FruP3OracleOfDarknessAi JpMana() => new("JP · Mana", "JP",
        new UltimateRelativityJp().Run, new ApocalypseBoxes(ApocalypseBoxes.Layout.Mana).Run);

    public static FruP3OracleOfDarknessAi EuLpdu() => new("EU · LPDU", "EU",
        new UltimateRelativity(UltimateRelativity.Layout.Lpdu).Run, new ApocalypseBoxes(ApocalypseBoxes.Layout.Lpdu).Run);

    public static FruP3OracleOfDarknessAi Kr() => new("KR · 09STOP", "KR",
        new UltimateRelativity(UltimateRelativity.Layout.SingleYellowNorth).Run, new ApocalypseBoxes(ApocalypseBoxes.Layout.MeleeAlwaysInFront).Run);

    public void Run(FruP3OracleOfDarknessState state, SimWorld world)
    {
        if (state.UltimateRelativity is { } relativityRolls) ultimateRelativity(relativityRolls, world);
        if (state.Apocalypse is { } apocalypseRolls) apocalypse(apocalypseRolls, world);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

    private static Vector3? BlackHaloSpot(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.OffTank ? new Vector3(0, 0, -4) : new Vector3(0, 0, 5);

    private static Vector3 OraclePosition(SimWorld world)
        => world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.OracleP3)?.Position ?? Vector3.Zero;

    internal sealed class UltimateRelativity(UltimateRelativity.Layout priority)
    {
        private const float S = 1f / 2.358f;

        private UltimateRelativityRolls state = null!;

        public void Run(UltimateRelativityRolls stateParam, SimWorld world)
        {
            state = stateParam;
            var ai = new AiManager(world);
            ai.Move(34.03f, () => ByRole(CenterSpot));
            ai.Move(53.23f, () => ByRole(role => FireSpot(role, 0)), arrivalTime: FireAt(0));
            ai.Move(57.99f, () => ByRole(role => BaitSpot(role, 0)), jitter: 0f, arrivalTime: ReturnAt(earlyReturn: true));
            LeaveNowOthersArriveBy(ai, 62.71f, role => BaitedLaser(role, 0), role => FireSpot(role, 1, intermediate: true), arrivalTime: 64.71f);
            ai.Move(64.71f, () => ByRole(role => FireSpot(role, 1)), jitter: 0f, arrivalTime: FireAt(1));
            LeaveNowOthersArriveBy(ai, 68f, role => FireWave(state.Debuff(role)) == 1, role => BaitSpot(role, 1), arrivalTime: ReturnAt(earlyReturn: false));
            LeaveNowOthersArriveBy(ai, 72.77f, role => BaitedLaser(role, 1), role => FireSpot(role, 2), arrivalTime: FireAt(2));
            ai.Move(79.05f, () => ByRole(role => BaitSpot(role, 2)), arrivalTime: LaserHitAt(2, 0));
            LeaveNowOthersArriveBy(ai, 83.17f, role => BaitedLaser(role, 2), CenterSpot, arrivalTime: 85.09f);
            world.Events.Add(85.09f, () => FaceOutwardForShadoweye(world));
            ai.Move(StunEndAt + 0.1f, () => ByRole(role => Direction(role) * 0.5f), arrivalTime: ShellCrusherAt);
        }

        private static void LeaveNowOthersArriveBy(AiManager ai, float time, Func<PartyRole, bool> leaveNow, Func<PartyRole, Vector3?> at, float arrivalTime)
        {
            ai.Move(time, () => ByRole(role => leaveNow(role) ? at(role) : null));
            ai.Move(time, () => ByRole(role => leaveNow(role) ? null : at(role)), arrivalTime: arrivalTime);
        }

        private bool BaitedLaser(PartyRole role, int wave) => Wave(Clock(role)) == wave;

        private void FaceOutwardForShadoweye(SimWorld world)
        {
            foreach (var role in Enum.GetValues<PartyRole>())
                if (world.Party.Get(role) is { } member && member.IsAlive() && world.Party.IsBotDriven(member))
                {
                    member.StopMoving();
                    member.Face(member.Position + Direction(role) * 100f);
                }
        }

        private int Clock(PartyRole role)
        {
            var debuff = state.Debuff(role);
            return debuff switch
            {
                RelativityDebuff.ShortDps => IsWestOfPair(role, priority.ShortDpsWestFirst) ? 5 : 3,
                RelativityDebuff.ShortSupport => 0,
                RelativityDebuff.MediumDps => priority.MediumDpsClock,
                RelativityDebuff.MediumSupport => (priority.MediumDpsClock + 4) % 8,
                RelativityDebuff.LongSupport => IsWestOfPair(role, priority.LongSupportWestFirst) ? 7 : 1,
                _ => 4,
            };
        }

        private bool IsWestOfPair(PartyRole role, PartyRole[] westFirst)
            => westFirst.First(r => state.Debuff(r) == state.Debuff(role)) == role;

        private Vector3 Direction(PartyRole role) => state.Direction(Clock(role));
        private Vector3 At(PartyRole role, float radius) => Direction(role) * radius;

        private Vector3 Bait(PartyRole role)
        {
            var direction = Direction(role);
            var tangent = new Vector3(-direction.Z, 0f, direction.X);
            return direction * (23f * S) + tangent * (state.Clockwise(Clock(role)) ? -1f : 1f) * (4.1f * S);
        }

        private Vector3? FireSpot(PartyRole role, int wave, bool intermediate = false)
            => At(role, state.HasFire(role, wave) ? (intermediate ? 20.5f : 32.5f) * S : 3f * S);

        private Vector3? BaitSpot(PartyRole role, int wave)
        {
            if (BaitedLaser(role, wave)) return Bait(role);
            if (wave == 0) return At(role, state.DarkEruption(role) ? EruptionRewind(role) : 3f * S);
            return At(role, 3f * S);
        }

        private float EruptionRewind(PartyRole role) => (state.Debuff(role) == RelativityDebuff.ShortDps ? 22f : 20.5f) * S;

        private Vector3? CenterSpot(PartyRole role) => At(role, 3f * S);

        public sealed record Layout(PartyRole[] ShortDpsWestFirst, PartyRole[] LongSupportWestFirst)
        {
            public int MediumDpsClock { get; init; } = 2;

            public static readonly Layout Na = new(
                [PartyRole.CasterDps, PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB],
                [PartyRole.ShieldHealer, PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank]);

            public static readonly Layout Lpdu = new(
                [PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.CasterDps],
                [PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.ShieldHealer]);

            public static readonly Layout SingleYellowNorth = new(
                [PartyRole.CasterDps, PartyRole.PhysRangedDps, PartyRole.MeleeDpsB, PartyRole.MeleeDpsA],
                [PartyRole.ShieldHealer, PartyRole.OffTank, PartyRole.MainTank, PartyRole.RegenHealer]) { MediumDpsClock = 6 };
        }
    }

    internal sealed class UltimateRelativityJp
    {
        private const float S = 1f / 2.358f;
        private const float FirstPressEarliest = 1f;
        private const float FirstPressLatest = 2f;
        private const float GapBetweenPressesShortest = 0.3f;
        private const float GapBetweenPressesLongest = 1f;

        private UltimateRelativityRolls state = null!;
        private readonly Dictionary<PartyRole, Sign> selfMarks = new();

        public void Run(UltimateRelativityRolls stateParam, SimWorld world)
        {
            state = stateParam;
            SelfMarkInTheOrderEveryonePressesTheirMacro(world);
            var ai = new AiManager(world);
            ai.Move(34.03f, () => ByRole(CenterSpot));
            ai.Move(53.23f, () => ByRole(role => FireSpot(role, 0)), arrivalTime: FireAt(0));
            ai.Move(57.99f, () => ByRole(role => BaitSpot(role, 0)), jitter: 0f, arrivalTime: ReturnAt(earlyReturn: true));
            LeaveLaserNowOthersArriveBy(ai, 62.71f, 0, role => FireSpot(role, 1, intermediate: true), arrivalTime: 64.71f);
            ai.Move(64.71f, () => ByRole(role => FireSpot(role, 1)), jitter: 0f, arrivalTime: FireAt(1));
            ai.Move(68f, () => ByRole(role => BaitSpot(role, 1)), arrivalTime: ReturnAt(earlyReturn: false));
            LeaveLaserNowOthersArriveBy(ai, 72.77f, 1, role => FireSpot(role, 2), arrivalTime: FireAt(2));
            ai.Move(79.05f, () => ByRole(role => BaitSpot(role, 2)), arrivalTime: LaserHitAt(2, 0));
            LeaveLaserNowOthersArriveBy(ai, 83.17f, 2, CenterSpot, arrivalTime: 85.09f);
            world.Events.Add(85.09f, () => FaceOutwardForShadoweye(world));
            ai.Move(StunEndAt + 0.1f, () => ByRole(role => Direction(role) * 0.5f), arrivalTime: ShellCrusherAt);
            world.Events.Add(StunEndAt + 1f, world.Party.ClearMarks);
        }

        private void SelfMarkInTheOrderEveryonePressesTheirMacro(SimWorld world)
        {
            selfMarks.Clear();
            var reactions = new Rng(PressOrderSeed());
            var pressedAfter = Between(reactions, FirstPressEarliest, FirstPressLatest);
            foreach (var role in reactions.Shuffle(Enum.GetValues<PartyRole>()))
            {
                var sign = MacroMark(role);
                selfMarks[role] = sign;
                world.Events.Add(AssignAt + pressedAfter, () =>
                {
                    if (world.Party.Get(role) is { } member && member.IsAlive() && world.Party.IsBotDriven(member))
                        world.Party.Mark(sign, member);
                });
                pressedAfter += Between(reactions, GapBetweenPressesShortest, GapBetweenPressesLongest);
            }
        }

        private int PressOrderSeed() => Enum.GetValues<PartyRole>().Aggregate(state.ClockwiseMask * 16 + state.North * 2 + (state.DpsIce ? 1 : 0), (seed, role) => seed * 7 + (int)state.Debuff(role));

        private static float Between(Rng rng, float shortest, float longest) => shortest + rng.NextSingle() * (longest - shortest);

        private Sign MacroMark(PartyRole role) => state.Debuff(role) switch
        {
            RelativityDebuff.ShortDps => NextFree(Sign.Attack1, Sign.Attack2),
            RelativityDebuff.ShortSupport => Sign.Attack3,
            RelativityDebuff.MediumSupport => Sign.Ignore1,
            RelativityDebuff.MediumDps => Sign.Ignore2,
            RelativityDebuff.LongSupport => NextFree(Sign.Bind1, Sign.Bind2),
            _ => Sign.Bind3,
        };

        private Sign NextFree(params Sign[] numbered) => numbered.First(sign => !selfMarks.ContainsValue(sign));

        private void LeaveLaserNowOthersArriveBy(AiManager ai, float time, int laserWave, Func<PartyRole, Vector3?> at, float arrivalTime)
        {
            ai.Move(time, () => ByRole(role => BaitedLaser(role, laserWave) ? at(role) : null));
            ai.Move(time, () => ByRole(role => BaitedLaser(role, laserWave) ? null : at(role)), arrivalTime: arrivalTime);
        }

        private bool BaitedLaser(PartyRole role, int wave) => Wave(HourglassClock(role)) == wave;

        private void FaceOutwardForShadoweye(SimWorld world)
        {
            foreach (var role in Enum.GetValues<PartyRole>())
                if (world.Party.Get(role) is { } member && member.IsAlive() && world.Party.IsBotDriven(member))
                {
                    member.StopMoving();
                    member.Face(member.Position + Direction(role) * 100f);
                }
        }

        private static int HourglassClockFromSingleYellowTetherNorth(int manaClock) => (manaClock + 4) % 8;

        private int HourglassClock(PartyRole role) => HourglassClockFromSingleYellowTetherNorth(state.Debuff(role) switch
        {
            RelativityDebuff.LongDps => 0,
            RelativityDebuff.ShortDps => selfMarks[role] == Sign.Attack1 ? 7 : 1,
            RelativityDebuff.MediumDps => 2,
            RelativityDebuff.LongSupport => selfMarks[role] == Sign.Bind1 ? 5 : 3,
            RelativityDebuff.ShortSupport => 4,
            _ => 6,
        });

        private Vector3 Direction(PartyRole role) => state.Direction(HourglassClock(role));
        private Vector3 At(PartyRole role, float radius) => Direction(role) * radius;

        private Vector3 Bait(PartyRole role)
        {
            var direction = Direction(role);
            var tangent = new Vector3(-direction.Z, 0f, direction.X);
            return direction * (23f * S) + tangent * (state.Clockwise(HourglassClock(role)) ? -1f : 1f) * (4.1f * S);
        }

        private Vector3? FireSpot(PartyRole role, int wave, bool intermediate = false)
        {
            var fireWave = FireWave(state.Debuff(role));
            if (wave == 0 && state.Debuff(role) == RelativityDebuff.ShortSupport && !state.DpsIce) return At(role, 20.5f * S);
            return At(role, fireWave == wave ? (intermediate ? 20.5f : 32.5f) * S : 3f * S);
        }

        private Vector3? BaitSpot(PartyRole role, int wave)
        {
            if (BaitedLaser(role, wave)) return Bait(role);
            if (wave == 0) return At(role, state.DarkEruption(role) ? 20.5f * S : 3f * S);
            if (wave == 1 && state.Debuff(role) is RelativityDebuff.MediumDps or RelativityDebuff.MediumSupport) return At(role, 10.25f * S);
            return At(role, 3f * S);
        }

        private Vector3? CenterSpot(PartyRole role) => At(role, 3f * S);
    }

    internal sealed class Apocalypse
    {
        private const float Scale = 20f / 47.4f;

        private ApocalypseRolls state = null!;
        private SimWorld world = null!;
        private readonly int[] slots = new int[8];

        public void Run(ApocalypseRolls stateParam, SimWorld worldParam)
        {
            state = stateParam;
            world = worldParam;
            AdjustWaterGroups();
            var ai = new AiManager(world);
            ai.Move(101.42f, () => ByRole(BlackHaloSpot), arrivalTime: 104.3f);
            ai.Move(116.89f, () => ByRole(role => Setup(role, adjusted: false)), arrivalTime: WaterTargetedAt);
            ai.Move(131.59f, () => ByRole(role => Setup(role)), arrivalTime: 134.89f);
            ai.Move(134.89f, () => ByRole(FirstStack), arrivalTime: WaterAt(1));
            ai.Move(137.58f, () => ByRole(role => Setup(role, spread: true)), arrivalTime: SpiritTakerAt);
            ai.Move(139.64f, () => ByRole(role => Setup(role, adjusted: false, spread: true)), arrivalTime: 142.69f);
            ai.Move(142.69f, () => ByRole(Spread), arrivalTime: WaveAt(0));
            ai.Move(150.8f, () => ByRole(PostEruption));
            ai.Move(151.69f, () => ByRole(SecondStack), arrivalTime: WaveAt(3));
            ai.Move(156.46f, () => ByRole(role => role == PartyRole.OffTank ? TankBait(near: true) : null), sprint: true);
            ai.Move(156.76f, () => ByRole(role => role == PartyRole.OffTank ? TankBait(near: false) : null), sprint: true);
            ai.Move(156.76f, () => ByRole(role => role == PartyRole.OffTank ? null : Vector3.Zero), arrivalTime: DarkestDanceAt);
            ai.Move(159.81f, () => ByRole(KnockbackStack), jitter: 0f);
            ai.Move(163.09f, () => ByRole(ReturnStack), jitter: 0f);
        }

        private void AdjustWaterGroups()
        {
            for (var i = 0; i < slots.Length; i++) slots[i] = i;
            var supports = Adjusters(0);
            var dps = Adjusters(4);
            for (var i = 0; i < supports.Length; i++)
                (slots[supports[i]], slots[dps[i]]) = (slots[dps[i]], slots[supports[i]]);
        }

        private int[] Adjusters(int start) => Enumerable.Range(0, 4)
            .Where(duration => Enumerable.Range(start, 4).Count(i => state.WaterDurations[i] == duration) == 2)
            .Select(duration => Enumerable.Range(start, 4).First(i => state.WaterDurations[i] == duration))
            .ToArray();

        private int Slot(PartyRole role, bool adjusted = true) => adjusted ? slots[(int)role] : (int)role;
        private bool SupportGroup(PartyRole role) => Slot(role) < 4;

        private float SpreadRotation => (state.Clockwise ? new[] { -45, 0, -135, -90 } : new[] { -135, -90, -45, 0 })[state.Rotation];

        private static Vector3 Reference(float x, float z, float degrees = 0)
        {
            var angle = degrees * MathF.PI / 180;
            return new Vector3(x * MathF.Sin(angle) + z * MathF.Cos(angle), 0, -x * MathF.Cos(angle) + z * MathF.Sin(angle)) * Scale;
        }

        private Vector3? Setup(PartyRole role, bool adjusted = true, bool spread = false)
        {
            var slot = Slot(role, adjusted);
            var support = slot < 4;
            var local = slot % 4;
            var x = (local % 2 == 0 ? 1 : -1) * (support ? 1 : -1) * (spread ? 8 : 4);
            var z = (support ? -1 : 1) * (spread ? (local < 2 ? 9 : 27) : (local < 2 ? 8 : 16));
            return Reference(x, z);
        }

        private Vector3? FirstStack(PartyRole role) => Reference(0, SupportGroup(role) ? -12 : 12);

        private Vector3? Spread(PartyRole role)
        {
            var slot = Slot(role, adjusted: false);
            var side = slot < 4 ? 1 : -1;
            var (x, z) = (slot % 4) switch
            {
                0 => state.Clockwise ? (23f, 0f) : (16.23f, 16.23f),
                1 => state.Clockwise ? (16.23f, -16.23f) : (23f, 0f),
                2 => (44f, 8f),
                _ => (44f, -8f),
            };
            return Reference(x * side, z * side, SpreadRotation);
        }

        private Vector3? PostEruption(PartyRole role)
        {
            var slot = Slot(role, adjusted: false);
            return Reference((slot < 4 ? 1 : -1) * (slot % 4 < 2 ? 10 : 33), 0, SpreadRotation);
        }

        private Vector3? SecondStack(PartyRole role) => Reference(SupportGroup(role) ? 10 : -10, 0, SpreadRotation);

        private Vector3 TankBait(bool near)
        {
            var angle = (state.Clockwise ? new[] { -45, 0, -135, -90 } : new[] { -45, 0, 45, 90 })[state.Rotation];
            if (Slot(PartyRole.OffTank) >= 4) angle += 180;
            return Reference(near ? 10 : 30, near ? -10 : -30, angle);
        }

        private Vector3? KnockbackStack(PartyRole role)
        {
            var boss = OraclePosition(world);
            var inward = boss.LengthSquared() > 0.01f ? Vector3.Normalize(-boss) : Vector3.UnitZ;
            var angle = (SupportGroup(role) ? 30 : -30) * MathF.PI / 180;
            var direction = new Vector3(inward.X * MathF.Cos(angle) - inward.Z * MathF.Sin(angle), 0,
                inward.X * MathF.Sin(angle) + inward.Z * MathF.Cos(angle));
            return boss + direction * 2;
        }

        private Vector3? ReturnStack(PartyRole role)
        {
            var boss = OraclePosition(world);
            var inward = boss.LengthSquared() > 0.01f ? Vector3.Normalize(-boss) : Vector3.UnitZ;
            var right = new Vector3(inward.Z, 0, -inward.X);
            return boss + inward * 2 + right * (SupportGroup(role) ? -4 : 4);
        }
    }

    internal sealed class ApocalypseBoxes(ApocalypseBoxes.Layout layout)
    {
        private const float SpiritTakerFront = 6f;
        private const float SpiritTakerBack = 15.5f;
        private const float SpiritTakerHalfWidth = 4.75f;
        private const float NearSpreadRadius = 10f;
        private const float EdgeSpreadRadius = 19f;
        private const float EdgeSpreadOctants = 12.5f / 45f;
        private const float SafePathRadius = 16f;
        private const float CenterStackRadius = 4.5f;
        private const float DanceBaitRadius = 18f;

        private ApocalypseRolls state = null!;
        private SimWorld world = null!;
        private readonly int[] slots = new int[8];

        public void Run(ApocalypseRolls stateParam, SimWorld worldParam)
        {
            state = stateParam;
            world = worldParam;
            if (layout.SwapsByPriorityKeepingMeleeInFront) SwapInPriorityOrderKeepingMeleeInFront();
            else SwapHigherPriorityDuplicates();
            var ai = new AiManager(world);
            ai.Move(101.42f, () => ByRole(BlackHaloSpot), arrivalTime: 104.3f);
            ai.Move(116.89f, () => ByRole(role => BoxSpot(role, afterSwaps: false)), arrivalTime: WaterTargetedAt);
            ai.Move(131.59f, () => ByRole(role => BoxSpot(role, afterSwaps: true)), arrivalTime: 134.89f);
            ai.Move(134.89f, () => ByRole(FirstWaterStack), arrivalTime: WaterAt(1));
            ai.Move(137.58f, () => ByRole(SpiritTakerSpread), arrivalTime: SpiritTakerAt);
            ai.Move(142.69f, () => ByRole(ApocalypseSpread), arrivalTime: WaveAt(0));
            ai.Move(150.8f, () => ByRole(role => IsOnTheEdge(role) ? OntoTheSafeSpoke(role) : CenterStack(role)));
            ai.Move(151.6f, () => ByRole(role => IsOnTheEdge(role) ? CenterStack(role) : null));
            if (layout.BaitsDarkestDanceAcrossTheCenter)
                ai.Move(156.46f, () => ByRole(role => role == layout.DarkestDanceTank ? Vector3.Zero : null), jitter: 0f);
            else
                ai.Move(156.46f, () => ByRole(role => role == layout.DarkestDanceTank ? DarkestDanceBait() : null), sprint: true);
            ai.Move(156.76f, () => ByRole(role => role == layout.DarkestDanceTank ? null : Vector3.Zero), arrivalTime: DarkestDanceAt);
            if (layout.BaitsDarkestDanceAcrossTheCenter)
                ai.Move(157.26f, () => ByRole(role => role == layout.DarkestDanceTank ? DarkestDanceBait() : null), jitter: 0f, sprint: true);
            ai.Move(159.81f, () => ByRole(KnockbackStack), jitter: 0f);
            ai.Move(163.09f, () => ByRole(ReturnStack), jitter: 0f);
        }

        private void SwapHigherPriorityDuplicates()
        {
            for (var i = 0; i < slots.Length; i++) slots[i] = i;
            var supports = HigherPriorityDuplicates(0);
            var dps = HigherPriorityDuplicates(4);
            for (var i = 0; i < supports.Length; i++)
                (slots[supports[i]], slots[dps[i]]) = (slots[dps[i]], slots[supports[i]]);
        }

        private void SwapInPriorityOrderKeepingMeleeInFront()
        {
            for (var i = 0; i < slots.Length; i++) slots[i] = i;
            foreach (var (support, dps) in HigherPriorityDuplicates(0).Order().Zip(HigherPriorityDuplicates(4).Order()))
                (slots[support], slots[dps]) = (slots[dps], slots[support]);
            foreach (var melee in new[] { (int)PartyRole.MeleeDpsA, (int)PartyRole.MeleeDpsB }.Where(m => slots[m] is 2 or 3))
            {
                var tankInFront = new[] { (int)PartyRole.MainTank, (int)PartyRole.OffTank }.First(t => slots[t] is 0 or 1);
                (slots[melee], slots[tankInFront]) = (slots[tankInFront], slots[melee]);
            }
        }

        private int[] HigherPriorityDuplicates(int start) => Enumerable.Range(0, 4)
            .Where(duration => Enumerable.Range(start, 4).Count(i => state.WaterDurations[i] == duration) == 2)
            .Select(duration => Enumerable.Range(start, 4).First(i => state.WaterDurations[i] == duration))
            .ToArray();

        private int Slot(PartyRole role, bool afterSwaps) => afterSwaps ? slots[(int)role] : (int)role;

        private bool InTankHealerGroup(PartyRole role, bool afterSwaps = true) => Slot(role, afterSwaps) < 4;

        private int SpotInGroup(PartyRole role, bool afterSwaps = true)
        {
            if (layout.ZOrder is not { } zOrder) return Slot(role, afterSwaps) % 4;
            var group = InTankHealerGroup(role, afterSwaps);
            return zOrder.Where(r => InTankHealerGroup(r, afterSwaps) == group).ToList().IndexOf(role);
        }

        private static Vector3 AtOctant(float octant, float radius)
            => new(MathF.Sin(octant * MathF.PI / 4) * radius, 0, -MathF.Cos(octant * MathF.PI / 4) * radius);

        private static Vector3 FacingTheCenter(float octant, float outward, float clockwiseSide)
        {
            var angle = octant * MathF.PI / 4;
            var radial = new Vector3(MathF.Sin(angle), 0, -MathF.Cos(angle));
            var clockwise = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
            return radial * outward + clockwise * clockwiseSide;
        }

        private float GroupOctant(bool tankHealers) => tankHealers ? layout.SupportBoxOctant : layout.SupportBoxOctant - 4;

        private Vector3? BoxSpot(PartyRole role, bool afterSwaps)
        {
            var spot = SpotInGroup(role, afterSwaps);
            return FacingTheCenter(GroupOctant(InTankHealerGroup(role, afterSwaps)),
                layout.BoxCenterRadius + (spot < 2 ? -layout.BoxHalfSize : layout.BoxHalfSize),
                spot % 2 == 0 ? layout.BoxHalfSize : -layout.BoxHalfSize);
        }

        private Vector3? FirstWaterStack(PartyRole role) => FacingTheCenter(GroupOctant(InTankHealerGroup(role)), layout.BoxCenterRadius, 0);

        private Vector3? SpiritTakerSpread(PartyRole role)
        {
            var spot = SpotInGroup(role);
            return FacingTheCenter(GroupOctant(InTankHealerGroup(role)),
                spot < 2 ? SpiritTakerFront : SpiritTakerBack,
                spot % 2 == 0 ? SpiritTakerHalfWidth : -SpiritTakerHalfWidth);
        }

        private int AgainstTheLights => Layout.AgainstTheLights(state);

        private int SafeSpoke(PartyRole role) => layout.SafeSpoke(state, InTankHealerGroup(role));

        private Vector3? ApocalypseSpread(PartyRole role)
        {
            var safe = SafeSpoke(role);
            var further = safe + AgainstTheLights;
            var furtherIsClockwise = AgainstTheLights > 0;
            return SpotInGroup(role) switch
            {
                0 => AtOctant(furtherIsClockwise ? further : safe, NearSpreadRadius),
                1 => AtOctant(furtherIsClockwise ? safe : further, NearSpreadRadius),
                2 => AtOctant(safe + EdgeSpreadOctants, EdgeSpreadRadius),
                _ => AtOctant(safe - EdgeSpreadOctants, EdgeSpreadRadius),
            };
        }

        private bool IsOnTheEdge(PartyRole role) => SpotInGroup(role) >= 2;

        private Vector3? OntoTheSafeSpoke(PartyRole role) => AtOctant(SafeSpoke(role), SafePathRadius);

        private Vector3? CenterStack(PartyRole role) => AtOctant(SafeSpoke(role), CenterStackRadius);

        private Vector3 DarkestDanceBait()
            => AtOctant(SafeSpoke(layout.DarkestDanceTank) + AgainstTheLights + (layout.BaitsDarkestDanceAcrossTheCenter ? 4 : 0), DanceBaitRadius);

        private Vector3? KnockbackStack(PartyRole role)
        {
            var boss = OraclePosition(world);
            var inward = boss.LengthSquared() > 0.01f ? Vector3.Normalize(-boss) : Vector3.UnitZ;
            var angle = SideOfTheOracle(role) * 30 * MathF.PI / 180;
            var direction = new Vector3(inward.X * MathF.Cos(angle) - inward.Z * MathF.Sin(angle), 0,
                inward.X * MathF.Sin(angle) + inward.Z * MathF.Cos(angle));
            return boss + direction * 2;
        }

        private Vector3? ReturnStack(PartyRole role)
        {
            var boss = OraclePosition(world);
            var inward = boss.LengthSquared() > 0.01f ? Vector3.Normalize(-boss) : Vector3.UnitZ;
            var right = new Vector3(inward.Z, 0, -inward.X);
            return boss + inward * 2 + right * SideOfTheOracle(role) * -4;
        }

        private int SideOfTheOracle(PartyRole role) => InTankHealerGroup(role) != layout.SupportsRightOfTheOracle ? 1 : -1;

        public sealed record Layout(
            float SupportBoxOctant,
            float BoxCenterRadius,
            float BoxHalfSize,
            PartyRole[]? ZOrder,
            Func<ApocalypseRolls, bool, int> SafeSpoke,
            PartyRole DarkestDanceTank,
            bool BaitsDarkestDanceAcrossTheCenter)
        {
            public bool SwapsByPriorityKeepingMeleeInFront { get; init; }
            public bool SupportsRightOfTheOracle { get; init; }

            public static readonly Layout Mana = new(
                SupportBoxOctant: 7.5f, BoxCenterRadius: 11f, BoxHalfSize: 2.25f,
                ZOrder:
                [
                    PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.MainTank, PartyRole.OffTank,
                    PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.ShieldHealer,
                ],
                SafeSpoke: OneSpokeAgainstTheFirstLights,
                DarkestDanceTank: PartyRole.OffTank, BaitsDarkestDanceAcrossTheCenter: false);

            public static readonly Layout Lpdu = new(
                SupportBoxOctant: 7f, BoxCenterRadius: 10f, BoxHalfSize: 2.5f,
                ZOrder: null,
                SafeSpoke: LastToExplodeOnTheGroupsWaymarkColors,
                DarkestDanceTank: PartyRole.MainTank, BaitsDarkestDanceAcrossTheCenter: true);

            public static readonly Layout MeleeAlwaysInFront = new(
                SupportBoxOctant: 0.5f, BoxCenterRadius: 9f, BoxHalfSize: 2.25f,
                ZOrder: null,
                SafeSpoke: LastToExplodeOnTheGroupsHalf,
                DarkestDanceTank: PartyRole.MainTank, BaitsDarkestDanceAcrossTheCenter: false)
            {
                SwapsByPriorityKeepingMeleeInFront = true,
                SupportsRightOfTheOracle = true,
            };

            public static int AgainstTheLights(ApocalypseRolls state) => state.Clockwise ? -1 : 1;

            public static int OneSpokeAgainstTheFirstLights(ApocalypseRolls state, bool supports)
            {
                var supportLight = state.Rotation <= 1 ? state.Rotation : state.Rotation + 4;
                return supportLight + AgainstTheLights(state) + (supports ? 0 : 4);
            }

            public static int LastToExplodeOnTheGroupsWaymarkColors(ApocalypseRolls state, bool supports)
            {
                var lastToExplode = state.Spoke(3);
                return IsRedOrPurpleWaymark(lastToExplode) == supports ? lastToExplode : (lastToExplode + 4) % 8;
            }

            public static int LastToExplodeOnTheGroupsHalf(ApocalypseRolls state, bool supports)
            {
                var lastToExplode = state.Spoke(3);
                return (lastToExplode is 7 or 0 or 1 or 2) == supports ? lastToExplode : (lastToExplode + 4) % 8;
            }

            private static bool IsRedOrPurpleWaymark(int spoke) => spoke is 5 or 6 or 7 or 0;
        }
    }
}
