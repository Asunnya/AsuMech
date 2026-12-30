using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.FruCyclonicBreakDance;
using static AsuMech.Scenarios.Fru.P1Fatebreaker.FruP1FatebreakerState;
using static AsuMech.Scenarios.Fru.P1Fatebreaker.FruP1FatebreakerState.FallOfFaithRolls;
using static AsuMech.Scenarios.Fru.P1Fatebreaker.FruP1FatebreakerState.TurnOfTheHeavensRolls;

namespace AsuMech.Scenarios.Fru.P1Fatebreaker;

public sealed class FruP1FatebreakerAi : IScenarioAi<FruP1FatebreakerState>
{
    public string Name { get; }
    public string Group { get; }

    private readonly Action<UtopianSkyRolls, SimWorld> utopianSky;
    private readonly Action<TurnOfTheHeavensRolls, SimWorld, bool> turnOfTheHeavens;
    private readonly Action<FallOfFaithRolls, SimWorld> fallOfFaith;

    private FruP1FatebreakerAi(string name, string group, Action<UtopianSkyRolls, SimWorld> utopianSky,
        Action<TurnOfTheHeavensRolls, SimWorld, bool> turnOfTheHeavens, Action<FallOfFaithRolls, SimWorld> fallOfFaith)
    {
        Name = name;
        Group = group;
        this.utopianSky = utopianSky;
        this.turnOfTheHeavens = turnOfTheHeavens;
        this.fallOfFaith = fallOfFaith;
    }

    public static FruP1FatebreakerAi Na() => new("NA · LesBin", "NA",
        new UtopianSky([PartyRole.MainTank, PartyRole.OffTank]).Run,
        new TurnOfTheHeavens(TurnOfTheHeavens.SupportsNorthWithTetherSwaps, TurnOfTheHeavens.NearestAfterCyclonic).Run,
        new FallOfFaith(FallOfFaith.Layout.WestEast, FallOfFaith.FlexFillsTowersNorthToSouth).Run);

    public static FruP1FatebreakerAi EuLpdu() => new("EU · LPDU", "EU",
        new UtopianSky([PartyRole.RegenHealer, PartyRole.ShieldHealer]).Run,
        new TurnOfTheHeavens(TurnOfTheHeavens.LightPartyOneNorthWithPrioritySwap, TurnOfTheHeavens.NearestAfterCyclonic).Run,
        new FallOfFaith(FallOfFaith.Layout.NorthSouth, FallOfFaith.FlexLeavesALoneHomeTowerForTheBiggest).Run);

    public static FruP1FatebreakerAi Kr() => new("KR · 09STOP", "KR",
        new UtopianSky([PartyRole.RegenHealer, PartyRole.ShieldHealer]).Run,
        new TurnOfTheHeavens(TurnOfTheHeavens.SupportsNorthWithTheTetherNearestTheMiddleCrossing, TurnOfTheHeavens.TanksAndRanged, gathersAtTheEndsFirst: true).Run,
        new FallOfFaith(FallOfFaith.Layout.HealersOnTheEnds, FallOfFaith.FlexFillsTowersNorthToSouth).Run);

    public void Run(FruP1FatebreakerState state, SimWorld world)
    {
        if (state.UtopianSky is { } utopianSkyRolls) utopianSky(utopianSkyRolls, world);
        if (state.TurnOfTheHeavens is { } turnOfTheHeavensRolls) turnOfTheHeavens(turnOfTheHeavensRolls, world, state.Plays(P1Practice.UtopianSky));
        if (state.FallOfFaith is { } fallOfFaithRolls) fallOfFaith(fallOfFaithRolls, world);
        if (state.Plays(P1Practice.UtopianSky)) world.Events.Add(FirstPowderMarkHits + 0.7f, () => ProvokeOffTheVuln(world, PartyRole.OffTank));
        if (state.Plays(P1Practice.FallOfFaith)) world.Events.Add(SecondPowderMarkHits + 0.7f, () => ProvokeOffTheVuln(world, PartyRole.MainTank));
    }

    private static void ProvokeOffTheVuln(SimWorld world, PartyRole provoker)
    {
        if (world.Party.Get(provoker) is not { } tank || !tank.IsAlive() || !world.Party.IsBotDriven(tank)) return;
        world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.Fatebreaker)?.Provoke(tank);
    }

    private static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;

    private static bool InLightPartyOne(PartyRole role) => ((int)role & 1) == 0;

    internal sealed class UtopianSky(PartyRole[] spreadsCloseOnTheSafeLine)
    {
        private static readonly float[] CheckDegrees = [0f, 41f, 270f, 180f, 225f, 135f, 315f, 90f];
        private static readonly float[] CheckRadius = [18.5f, 17.3f, 17f, 17f, 17f, 17f, 17f, 17f];
        private const float LineEndRadius = 19f;
        private const float CloseLineEndRadius = 13f;
        private const float StackLineEndRadius = 14f;
        private const float FlankDegrees = 17f;
        private const float StepInRadius = 6f;

        private UtopianSkyRolls state = null!;

        public void Run(UtopianSkyRolls stateParam, SimWorld world)
        {
            state = stateParam;
            var ai = new AiManager(world);
            Dance(ai, CyclonicBaitAt, state.CyclonicFire);
            ai.Move(26.94f, () => ByRole(CheckImage), arrivalTime: 32.94f);
            ai.Move(37.15f, () => ByRole(role => SeesRaisedBlade(role) ? StepIn(role) : null));
            ai.Move(37.95f, () => ByRole(role => FacesRaisedBlade(role) ? StepIn(role) : null));
            ai.Move(39.74f, () => ByRole(SafeLineEnd), arrivalTime: 44.24f);
        }

        private static Vector3 CheckImage(PartyRole role) => Point(CheckDegrees[(int)role], CheckRadius[(int)role]);

        private static Vector3 StepIn(PartyRole role) => Point(CheckDegrees[(int)role], StepInRadius);

        private static int CheckedOctant(PartyRole role) => (int)MathF.Round(CheckDegrees[(int)role] / 45f) % 8;

        private bool SeesRaisedBlade(PartyRole role) => state.ActiveImages.Contains(CheckedOctant(role));

        private bool FacesRaisedBlade(PartyRole role) => state.ActiveImages.Contains((CheckedOctant(role) + 4) % 8);

        private float LightPartyOneEndDegrees => state.SafeAxis switch
        {
            0 => 0f,
            1 => 225f,
            2 => 270f,
            _ => 315f,
        };

        private Vector3 SafeLineEnd(PartyRole role)
        {
            var end = LightPartyOneEndDegrees + (InLightPartyOne(role) ? 0f : 180f);
            if (state.UtopianFire) return Point(end, StackLineEndRadius);
            if (spreadsCloseOnTheSafeLine.Contains(role)) return Point(end, CloseLineEndRadius);
            return role switch
            {
                PartyRole.MainTank or PartyRole.OffTank or PartyRole.RegenHealer or PartyRole.ShieldHealer => Point(end, LineEndRadius),
                PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => Point(end + FlankDegrees, LineEndRadius),
                _ => Point(end - FlankDegrees, LineEndRadius),
            };
        }
    }

    internal sealed class TurnOfTheHeavens(Func<PartyRole, IReadOnlyList<PartyRole>, bool> stacksNorth, PartyRole[] northOfTheFirstStrike, bool gathersAtTheEndsFirst = false)
    {
        public static readonly PartyRole[] NearestAfterCyclonic =
            [PartyRole.MainTank, PartyRole.CasterDps, PartyRole.RegenHealer, PartyRole.PhysRangedDps];
        public static readonly PartyRole[] TanksAndRanged =
            [PartyRole.MainTank, PartyRole.OffTank, PartyRole.PhysRangedDps, PartyRole.CasterDps];
        private static readonly PartyRole[] NorthToSouth =
        [
            PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
            PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
        ];

        private TurnOfTheHeavensRolls state = null!;

        public void Run(TurnOfTheHeavensRolls stateParam, SimWorld world, bool afterUtopianSky)
        {
            state = stateParam;
            var ai = new AiManager(world);
            DanceLeavingTheSafeLineAt(ai, afterUtopianSky ? SinboundAt + 0.06f : ImageCyclonicBaitAt - 10f);
            ai.Move(58.31f, () => ByRole(role => gathersAtTheEndsFirst ? AtTheEnd(northOfTheFirstStrike.Contains(role)) : OutsideBothStrikes(northOfTheFirstStrike.Contains(role))), sprint: true);
            if (gathersAtTheEndsFirst) ai.Move(60.9f, () => ByRole(role => OutsideBothStrikes(northOfTheFirstStrike.Contains(role))));
            ai.Move(62.36f, () => ByRole(role => OutsideBothStrikes(StacksNorth(role))), arrivalTime: 66.36f);
            ai.Move(66.31f, () => ByRole(role => IntoTheNorthStrike(StacksNorth(role))), arrivalTime: 67.96f);
            ai.Move(70.71f, () => ByRole(role => SinsmokeStack(StacksNorth(role))), arrivalTime: 74.16f);
        }

        private void DanceLeavingTheSafeLineAt(AiManager ai, float leaveAt)
        {
            const float bait = ImageCyclonicBaitAt;
            ai.Move(leaveAt, () => ByRole(Spoke), jitter: 0f, arrivalTime: bait - 0.5f);
            ai.Move(bait + 0.05f, () => ByRole(role => state.CyclonicFire ? PairUp(role) : Spread(role)), jitter: 0f, arrivalTime: bait + 1.85f);
            ai.Move(bait + FruCyclonicBreak.ElementAfterBait + 0.05f, () => ByRole(Spoke), jitter: 0f, arrivalTime: bait + 3.9f);
            ai.Move(bait + FruCyclonicBreak.FirstTurnAfterBait + 0.05f, () => ByRole(Clockwise), jitter: 0f, arrivalTime: bait + 6f);
        }

        private float SafeSide => state.SmallHalosWest ? -1f : 1f;

        private static Vector3 AtTheEnd(bool north) => new(0, 0, north ? -11f : 11f);

        private Vector3 OutsideBothStrikes(bool north) => new(SafeSide * 7f, 0, north ? -13f : 13f);

        private Vector3 IntoTheNorthStrike(bool north) => new(SafeSide * 1.5f, 0, north ? -7f : 7f);

        private Vector3 SinsmokeStack(bool north) => new(SafeSide * 5.5f, 0, north ? -4.5f : 4.5f);

        private bool StacksNorth(PartyRole role) => stacksNorth(role, state.Tethered);

        public static bool SupportsNorthWithTetherSwaps(PartyRole role, IReadOnlyList<PartyRole> tethered)
        {
            var tetheredSupports = tethered.Where(IsSupport).ToList();
            if (tetheredSupports.Count == 2)
            {
                if (role == tetheredSupports.Max()) return false;
                if (role == PartyRole.MeleeDpsA) return true;
            }
            if (tetheredSupports.Count == 0)
            {
                if (role == tethered.Max()) return true;
                if (role == PartyRole.MainTank) return false;
            }
            return IsSupport(role);
        }

        public static bool SupportsNorthWithTheTetherNearestTheMiddleCrossing(PartyRole role, IReadOnlyList<PartyRole> tethered)
        {
            if (IsSupport(tethered[0]) != IsSupport(tethered[1])) return IsSupport(role);
            var bothNorth = IsSupport(tethered[0]);
            var tetheredNorthToSouth = tethered.OrderBy(r => Array.IndexOf(NorthToSouth, r));
            var crossing = bothNorth ? tetheredNorthToSouth.Last() : tetheredNorthToSouth.First();
            var tradingWith = bothNorth ? PartyRole.MeleeDpsA : PartyRole.MainTank;
            return IsSupport(role) != (role == crossing || role == tradingWith);
        }

        public static bool LightPartyOneNorthWithPrioritySwap(PartyRole role, IReadOnlyList<PartyRole> tethered)
        {
            var groupOne = InLightPartyOne(role);
            if (InLightPartyOne(tethered[0]) != InLightPartyOne(tethered[1])) return groupOne;
            var crowdedGroupOne = InLightPartyOne(tethered[0]);
            var swapper = tethered.OrderBy(SwapPriority).First();
            if (role == swapper) return !groupOne;
            if (IsTank(role) && groupOne != crowdedGroupOne) return !groupOne;
            return groupOne;
        }

        private static int SwapPriority(PartyRole role) => role switch
        {
            PartyRole.MainTank or PartyRole.OffTank => 0,
            PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 1,
            PartyRole.PhysRangedDps or PartyRole.CasterDps => 2,
            _ => 3,
        };
    }

    internal sealed class FallOfFaith(FallOfFaith.Layout layout, Func<PartyRole, IReadOnlyList<int>, int?> flexSoakerTower)
    {
        private static readonly PartyRole[] FlexFillOrder = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps];
        private static readonly PartyRole[] FlexHomeTowers = [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.MeleeDpsB];
        private static readonly float[] TowerZ = [-9.18f, 0f, 9.18f];
        private const float HolderDistance = 5.5f;
        private const float ReactToTether = 0.6f;

        private FallOfFaithRolls state = null!;

        public void Run(FallOfFaithRolls stateParam, SimWorld world)
        {
            state = stateParam;
            var ai = new AiManager(world);
            ai.Move(86.14f, () => ByRole(InTheConga), jitter: 0f, arrivalTime: 88.14f);
            for (var faith = 0; faith < 4; faith++)
            {
                var holder = state.Tethered[faith];
                var spot = faith % 2;
                ai.Move(FaithCastAt[faith] + ReactToTether, () => ByRole(role => role == holder ? FaithSpot(role, spot) : null), jitter: 0f);
            }
            ai.Move(FaithCastAt[^1] + ReactToTether, () => ByRole(role => state.FaithIndex(role) < 0 ? FaithSpot(role, InTheFirstGroup(role) ? 0 : 1) : null), jitter: 0f);
            ai.Move(102.14f, () => ByRole(role => InTheFirstGroup(role) ? FaithSpot(role, 2) : null), jitter: 0f, arrivalTime: 106.18f);
            ai.Move(105.23f, () => ByRole(role => InTheFirstGroup(role) ? null : FaithSpot(role, 3)), jitter: 0f, arrivalTime: 108.76f);
            ai.Move(110.26f, () => ByRole(UnderFatebreaker), arrivalTime: 115.64f);
            ai.Move(131.17f, () => ByRole(OutsideTheCentreLine), arrivalTime: 137.07f);
            if (state.TowersFire) ai.Move(137.37f, () => ByRole(IntoTheCentreLine), jitter: 0.2f, arrivalTime: 138.97f);
            ai.Move(142.99f, () => ByRole(UnderFatebreaker), arrivalTime: 146.7f);
        }

        private IReadOnlyList<PartyRole> Untethered => layout.CongaOrder.Where(r => state.FaithIndex(r) < 0).ToList();

        private bool InTheFirstGroup(PartyRole role)
        {
            var faith = state.FaithIndex(role);
            return faith >= 0 ? faith % 2 == 0 : Untethered.Take(2).Contains(role);
        }

        private Vector3 FaithSpot(PartyRole role, int faith)
        {
            var group = faith % 2;
            var side = group == 0 ? -1f : 1f;
            if (state.Tethered[faith] == role) return layout.Spot(side * HolderDistance, 0);
            var place = Untethered.Skip(group * 2).Take(2).ToList().IndexOf(role);
            var otherTether = place < 0;
            if (state.FaithFire[faith])
                return otherTether ? layout.Spot(side * 7f, 0) : layout.Spot(side * 7.6f, layout.FireSpread[group][place]);
            return otherTether ? layout.Spot(side * 7.5f, 0) : layout.Spot(side * HolderDistance, layout.LightningSpread[group][place]);
        }

        private Vector3 InTheConga(PartyRole role)
            => layout.Spot((Array.IndexOf(layout.CongaOrder, role) - (layout.CongaOrder.Length - 1) / 2f) * layout.CongaSpacing, layout.CongaAcross);

        private static Vector3 UnderFatebreaker(PartyRole role) => Spoke(role) * (4f / Spoke(role).Length());

        private int? TowerOf(PartyRole role)
        {
            var anchored = Array.IndexOf(layout.TowerAnchors, role);
            if (anchored >= 0) return anchored;
            return IsTank(role) ? null : flexSoakerTower(role, state.TowerSoakers);
        }

        public static int? FlexFillsTowersNorthToSouth(PartyRole role, IReadOnlyList<int> towerSoakers)
        {
            var need = towerSoakers.Select(n => n - 1).ToArray();
            foreach (var flex in FlexFillOrder)
            {
                var tower = Array.FindIndex(need, n => n > 0);
                need[tower]--;
                if (flex == role) return tower;
            }
            return null;
        }

        public static int? FlexLeavesALoneHomeTowerForTheBiggest(PartyRole role, IReadOnlyList<int> towerSoakers)
        {
            var home = Array.IndexOf(FlexHomeTowers, role);
            if (home < 0) return null;
            if (towerSoakers[home] > 1) return home;
            return towerSoakers.ToList().FindIndex(n => n >= 3);
        }

        private Vector3 OutsideTheCentreLine(PartyRole role)
        {
            var side = state.TowerSide;
            if (IsTank(role))
                return new(-side * (state.TowersFire ? 7f : 13f), 0, role == PartyRole.MainTank ? -5.5f : 5.5f);
            var tower = TowerOf(role)!.Value;
            if (state.TowersFire) return new(side * 7f, 0, TowerZ[tower]);
            return tower == 1 ? new(side * 15.5f, 0, 0) : new(side * 14f, 0, TowerZ[tower]);
        }

        private Vector3 IntoTheCentreLine(PartyRole role)
        {
            var side = IsTank(role) ? -state.TowerSide : state.TowerSide;
            return new(side * 0.5f, 0, IsTank(role) ? (role == PartyRole.MainTank ? -5.5f : 5.5f) : TowerZ[TowerOf(role)!.Value]);
        }

        public sealed record Layout(
            PartyRole[] CongaOrder,
            PartyRole[] TowerAnchors,
            float CongaSpacing,
            float CongaAcross,
            Func<float, float, Vector3> Spot,
            float[][] FireSpread,
            float[][] LightningSpread)
        {
            public static readonly Layout WestEast = new(
                CongaOrder:
                [
                    PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.MainTank,
                    PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.ShieldHealer, PartyRole.CasterDps,
                ],
                TowerAnchors: [PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.ShieldHealer],
                CongaSpacing: 1.5f,
                CongaAcross: 1.5f,
                Spot: (along, across) => new(along, 0, across),
                FireSpread: [[-0.8f, 0.8f], [0.8f, -0.8f]],
                LightningSpread: [[-2.5f, 2f], [2f, -2.5f]]);

            public static readonly Layout HealersOnTheEnds = WestEast with
            {
                CongaOrder =
                [
                    PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
                    PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
                ],
                TowerAnchors = [PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.CasterDps],
            };

            public static readonly Layout NorthSouth = new(
                CongaOrder:
                [
                    PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
                    PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
                ],
                TowerAnchors: [PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.ShieldHealer],
                CongaSpacing: 2f,
                CongaAcross: -5f,
                Spot: (along, across) => new(across, 0, along),
                FireSpread: [[0.8f, -0.8f], [-0.8f, 0.8f]],
                LightningSpread: [[2.5f, -2f], [-2.5f, 2f]]);
        }
    }
}
