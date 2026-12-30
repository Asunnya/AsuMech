using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P4UsurperAndOracle.FruP4CrystallizeTimeRoutes;
using static AsuMech.Scenarios.Fru.P4UsurperAndOracle.FruP4UsurperAndOracleAi.DarklitDragonsong.Layout;
using static AsuMech.Scenarios.Fru.P4UsurperAndOracle.FruP4UsurperAndOracleState;
using static AsuMech.Scenarios.Fru.P4UsurperAndOracle.FruP4UsurperAndOracleState.CrystallizeTimeRolls;
using static AsuMech.Scenarios.Fru.P4UsurperAndOracle.FruP4UsurperAndOracleState.DarklitDragonsongRolls;

namespace AsuMech.Scenarios.Fru.P4UsurperAndOracle;

internal enum CrystallizeTimeAssignment { AeroWest, IceWest, Eruption, Ice, Darkness, Water, AeroEast, IceEast }

public sealed class FruP4UsurperAndOracleAi : IScenarioAi<FruP4UsurperAndOracleState>
{
    public string Name { get; }
    public string Group { get; }

    private readonly IScenarioAi<FruP4UsurperAndOracleState> materialization;
    private readonly IScenarioAi<DarklitDragonsongRolls> darklitDragonsong;
    private readonly IScenarioAi<CrystallizeTimeRolls> crystallizeTime;

    private FruP4UsurperAndOracleAi(string name, string group, IScenarioAi<DarklitDragonsongRolls> darklitDragonsong, IScenarioAi<CrystallizeTimeRolls> crystallizeTime,
        IScenarioAi<FruP4UsurperAndOracleState>? materialization = null)
    {
        Name = name;
        Group = group;
        this.darklitDragonsong = darklitDragonsong;
        this.crystallizeTime = crystallizeTime;
        this.materialization = materialization ?? new Materialization();
    }

    public static FruP4UsurperAndOracleAi Na(bool playerBaitsSomberDance) => new(playerBaitsSomberDance ? "NA · you take Somber Dance" : "NA", "NA",
        new DarklitDragonsong(DarklitDragonsong.Layout.Na, playerBaitsSomberDance), new CrystallizeTime());

    public static FruP4UsurperAndOracleAi Jp() => new("JP · Mana", "JP", new DarklitDragonsongJp(DarklitDragonsongJp.Layout.Mana), new CrystallizeTimeJp(CrystallizeTimeJp.Layout.Mana));

    public static FruP4UsurperAndOracleAi EuLpdu(bool playerBaitsSomberDance) => new(playerBaitsSomberDance ? "EU · LPDU · you take Somber Dance" : "EU · LPDU", "EU",
        new DarklitDragonsong(DarklitDragonsong.Layout.Lpdu, playerBaitsSomberDance), CrystallizeTime.Lpdu);

    public static FruP4UsurperAndOracleAi Kr() => new("KR · 09STOP", "KR",
        new DarklitDragonsongJp(DarklitDragonsongJp.Layout.SupportsWest), new CrystallizeTimeJp(CrystallizeTimeJp.Layout.PuddlesByMark), new MaterializationOnTheMarks());

    public void Run(FruP4UsurperAndOracleState state, SimWorld world)
    {
        if (state.Plays(FruP4Practice.Materialization)) materialization.Run(state, world);
        if (state.DarklitDragonsong is { } darklitDragonsongRolls) darklitDragonsong.Run(darklitDragonsongRolls, world);
        if (state.CrystallizeTime is { } crystallizeTimeRolls) crystallizeTime.Run(crystallizeTimeRolls, world);
    }

    public void Tick(FruP4UsurperAndOracleState state, SimWorld world, float delta)
    {
        if (state.CrystallizeTime is { } crystallizeTimeRolls && world.Events.Elapsed >= CrystallizeTimeStartsAt)
            crystallizeTime.Tick(crystallizeTimeRolls, world, delta);
    }

    private static Vector3 AkhMornSpot(PartyRole role, bool lightParties, PartyRole soloTank = PartyRole.MainTank)
        => lightParties ? LightPartiesWestAndEast(role) : OneTankAloneAndThePartyInTheMiddle(role, soloTank);

    private static Vector3 LightPartiesWestAndEast(PartyRole role)
        => new(role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps ? -5f : 5f, 0, 2.6f);

    private static Vector3 OneTankAloneAndThePartyInTheMiddle(PartyRole role, PartyRole soloTank)
        => role == soloTank ? new Vector3(soloTank == PartyRole.MainTank ? -9.3f : 9.3f, 0, 0) : Vector3.Zero;

    private static Vector3 MainTankSouthOrLightParties(PartyRole role, bool lightParties)
        => lightParties ? LightPartiesWestAndEast(role) : role == PartyRole.MainTank ? new Vector3(0, 0, 6.5f) : Vector3.Zero;

    public sealed class MaterializationOnTheMarks : IScenarioAi<FruP4UsurperAndOracleState>
    {
        private const float MarkOffset = 7.07f;

        public string Name => "KR · 09STOP";
        public string Group => "KR";

        public void Run(FruP4UsurperAndOracleState state, SimWorld world)
        {
            var ai = new AiManager(world);
            ai.Move(0.5f, () => ByRole(role => MainTankAloneAndTheRestAcross(role, state.UsurperNorth)), arrivalTime: TargetableAt);
        }

        public static Vector3 MainTankAloneAndTheRestAcross(PartyRole role, bool usurperNorth)
            => (role == PartyRole.MainTank) == usurperNorth ? OnMark(-1, usurperNorth) : OnMark(1, usurperNorth);

        private static Vector3 OnMark(int east, bool north) => new(east * MarkOffset, 0, north ? -MarkOffset : MarkOffset);

        private static IAiMove ByRole(Func<PartyRole, Vector3> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => (Vector2?)new Vector2(at(role).X, at(role).Z)).ToArray()).NaturalOrder();
    }

    public sealed class Materialization(string name = "NA", string group = "NA") : IScenarioAi<FruP4UsurperAndOracleState>
    {
        public string Name => name;
        public string Group => group;

        public void Run(FruP4UsurperAndOracleState state, SimWorld world)
        {
            var ai = new AiManager(world);
            ai.Move(0.5f, () => ByRole(role => AroundTheUsurper(role, state.UsurperNorth)), arrivalTime: TargetableAt);
        }

        private static Vector3? AroundTheUsurper(PartyRole role, bool north)
            => AroundTheUsurperSouth(role) * (north ? new Vector3(1, 1, -1) : Vector3.One);

        private static Vector3 AroundTheUsurperSouth(PartyRole role) => role switch
        {
            PartyRole.MainTank => new Vector3(0, 0, 6),
            PartyRole.OffTank => new Vector3(2.5f, 0, 6.5f),
            PartyRole.MeleeDpsA => new Vector3(-3.5f, 0, 10),
            PartyRole.MeleeDpsB => new Vector3(3.5f, 0, 10),
            PartyRole.RegenHealer => new Vector3(-3, 0, 3),
            PartyRole.ShieldHealer => new Vector3(3, 0, 3),
            PartyRole.PhysRangedDps => new Vector3(-5.5f, 0, 4.5f),
            _ => new Vector3(5.5f, 0, 4.5f),
        };

        private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
    }

    public sealed class DarklitDragonsong(DarklitDragonsong.Layout layout, bool playerBaitsSomberDance) : IScenarioAi<DarklitDragonsongRolls>
    {
        public string Name => playerBaitsSomberDance ? $"{layout.Name} · you take Somber Dance" : layout.Name;
        public string Group => layout.Group;

        private DarklitDragonsongRolls state = null!;
        private SimWorld world = null!;
        private PartyRole[] seats = [];
        private PartyRole[] afterWaterFlex = [];
        private PartyRole somberTank;
        private bool baitEast;

        public void Run(DarklitDragonsongRolls stateParam, SimWorld worldParam)
        {
            state = stateParam;
            world = worldParam;
            seats = layout.Seats(state.LineupOrder);
            afterWaterFlex = FlexFreeWaterOppositeTheTowerWater();
            somberTank = state.SomberTank ??= ChooseSomberTank();
            var ai = new AiManager(world);
            ai.Move(19.46f, () => ByRole(StackForAkhRhai), arrivalTime: 24.06f);
            ai.Move(24.11f, () => ByRole(DodgeAkhRhai), arrivalTime: 26.26f);
            ai.Move(31.96f, () => ByRole(role => layout.Lineup(role)), arrivalTime: 41.66f);
            ai.Move(41.66f, () => ByRole(role => Formation(role, seats)), arrivalTime: 45.66f);
            ai.Move(45.66f, () => ByRole(role => Formation(role, afterWaterFlex)), arrivalTime: TowersAt);
            ai.Move(50.56f, () => ByRole(SpiritTakerSpread), arrivalTime: 53.06f);
            ai.Move(53.11f, () => ByRole(WaterStack), arrivalTime: 57.46f);
            world.Events.Add(57.96f, BaitSomberDanceAwayFromOracle);
            ai.Move(58.06f, () => ByRole(role => role == somberTank ? FromSim(0, baitEast ? 43 : -43) : null), arrivalTime: 61.26f);
            ai.Move(59.86f, () => ByRole(role => role == somberTank ? null : DanceParty(role)), arrivalTime: 61.26f);
            ai.Move(62.46f, () => ByRole(role => role == somberTank ? JustPastOracleFromCenter() : null), jitter: 0f, arrivalTime: 64.46f);
            ai.Move(67.61f, () => ByRole(role => AkhMornSpot(role, state.LightPartyAkhMorn)), arrivalTime: 75.16f);
            ai.Move(78.56f, () => ByRole(MornAfahStack), arrivalTime: 83.46f);
        }

        private PartyRole[] FlexFreeWaterOppositeTheTowerWater()
        {
            var after = seats.ToArray();
            var free = Array.IndexOf(after, state.FreeWater);
            var towerWaterNorth = Array.IndexOf(after, state.TetherWater) < 2;
            var freeWaterNorth = free < 6;
            if (towerWaterNorth == freeWaterNorth)
            {
                var sidePartner = 11 - free;
                (after[free], after[sidePartner]) = (after[sidePartner], after[free]);
            }
            return after;
        }

        private PartyRole ChooseSomberTank()
        {
            var player = world.Party.PlayerRole;
            if (playerBaitsSomberDance && player.IsTank()) return player;
            return world.Party.Get(PartyRole.MainTank) is { } mainTank && world.Party.IsBotDriven(mainTank) ? PartyRole.MainTank : PartyRole.OffTank;
        }

        private Vector3 OraclePosition()
            => world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.OracleP4)?.Position ?? Vector3.Zero;

        private Vector3 JustPastOracleFromCenter()
        {
            var oracle = OraclePosition();
            return oracle.LengthSquared() > 0.01f ? oracle + Vector3.Normalize(oracle) * 2f : oracle;
        }

        private void BaitSomberDanceAwayFromOracle()
        {
            var x = OraclePosition().X;
            baitEast = x < -4f * S || MathF.Abs(x) < 4f * S && state.EastWing;
        }

        private static Vector3 Quadrant(int seat, float north, float east)
            => FromSim(seat % 4 < 2 ? north : -north, seat % 4 is 1 or 2 ? east : -east);

        private int Seat(PartyRole role) => Array.IndexOf(afterWaterFlex, role);
        private bool North(PartyRole role) => Seat(role) % 4 < 2;

        private static Vector3? Middle(PartyRole role) => FromSim((int)role % 2 * 0.3f, (int)role * 0.08f);

        private Vector3? StackForAkhRhai(PartyRole role)
            => layout.StacksBesideTheUsurper ? SouthEastOrNorthWestOnHerSide() + Middle(role)!.Value : Middle(role);

        private Vector3 SouthEastOrNorthWestOnHerSide() => state.UsurperNorth ? new(-6.9f, 0, -6.9f) : new(6.9f, 0, 6.9f);

        private Vector3? DodgeAkhRhai(PartyRole role) => layout.StacksBesideTheUsurper ? Middle(role) : OpeningSpread(role);

        private static Vector3? OpeningSpread(PartyRole role) => role switch
        {
            PartyRole.MainTank => FromSim(16.4f, 10.1f),
            PartyRole.OffTank => FromSim(10.1f, 16.4f),
            PartyRole.RegenHealer => FromSim(10.1f, -16.4f),
            PartyRole.ShieldHealer => FromSim(16.4f, -10.1f),
            PartyRole.MeleeDpsA => FromSim(-16.4f, 10.1f),
            PartyRole.MeleeDpsB => FromSim(-10.1f, 16.4f),
            PartyRole.PhysRangedDps => FromSim(-10.1f, -16.4f),
            _ => FromSim(-16.4f, -10.1f),
        };

        private static Vector3? Formation(PartyRole role, PartyRole[] order)
        {
            var seat = Array.IndexOf(order, role);
            return seat < 4 ? Quadrant(seat, 19, 5.2f) : Quadrant(seat, 6.7f, 14.6f);
        }

        private Vector3? SpiritTakerSpread(PartyRole role)
        {
            var seat = Seat(role);
            return seat < 4 ? Quadrant(seat, 19, 17.2f) : FromSim(0, layout.FreeSpiritTakerEast(role, afterWaterFlex));
        }

        private Vector3? WaterStack(PartyRole role)
        {
            var stack = North(role) ? layout.NorthWaterStack : layout.SouthWaterStack;
            return new Vector3(state.EastWing ? -stack.X : stack.X, 0, stack.Z) + Middle(role)!.Value * 0.3f;
        }

        private Vector3? DanceParty(PartyRole role) => FromSim(North(role) ? 15 : -15, 0) + Middle(role)!.Value * 0.3f;

        private static Vector3? MornAfahStack(PartyRole role) => FromSim(0, 0) + Middle(role)!.Value * 0.3f;

        private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

        public sealed record Layout(
            string Name,
            string Group,
            Func<PartyRole, Vector3> Lineup,
            Func<IReadOnlyList<PartyRole>, PartyRole[]> Seats,
            Func<PartyRole, PartyRole[], float> FreeSpiritTakerEast,
            Vector3 NorthWaterStack,
            Vector3 SouthWaterStack,
            bool StacksBesideTheUsurper)
        {
            internal const float S = 1f / 2.358f;

            private static readonly PartyRole[] WestToEast =
                [PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

            public static readonly Layout Na = new(
                "NA", "NA",
                SupportsNorthDpsSouthLineup,
                lineupOrder => lineupOrder.ToArray(),
                FreeSupportsOutsideOnTheirOwnSide,
                FromSim(17.3f, 15.5f),
                FromSim(-17.3f, 15.5f),
                StacksBesideTheUsurper: false);

            public static readonly Layout Lpdu = new(
                "EU · LPDU", "EU",
                HealersNorthTanksWestDpsSouthEastLineup,
                SeatHealerTetheredSouthAndFreeSupportsWestDpsEast,
                FreeSupportsWestDpsEast,
                new Vector3(7f, 0, -6f),
                new Vector3(3f, 0, 10.5f),
                StacksBesideTheUsurper: true);

            internal static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

            private static Vector3 SupportsNorthDpsSouthLineup(PartyRole role) => role switch
            {
                PartyRole.MainTank => FromSim(4.5f, 5),
                PartyRole.OffTank => FromSim(0.2f, 11.3f),
                PartyRole.RegenHealer => FromSim(0.2f, -11.3f),
                PartyRole.ShieldHealer => FromSim(4.5f, -5),
                PartyRole.MeleeDpsA => FromSim(-25.5f, 5),
                PartyRole.MeleeDpsB => FromSim(-21.2f, 11.3f),
                PartyRole.PhysRangedDps => FromSim(-21.2f, -11.3f),
                _ => FromSim(-25.5f, -5),
            };

            private static Vector3 HealersNorthTanksWestDpsSouthEastLineup(PartyRole role) => role switch
            {
                PartyRole.RegenHealer => new(-2f, 0, -3f),
                PartyRole.ShieldHealer => new(2f, 0, -3f),
                PartyRole.MainTank => new(-9f, 0, 2f),
                PartyRole.OffTank => new(-9f, 0, 5f),
                PartyRole.MeleeDpsA => new(-2.5f, 0, 14f),
                PartyRole.MeleeDpsB => new(5f, 0, 13f),
                PartyRole.PhysRangedDps => new(9f, 0, 9.5f),
                _ => new(10.5f, 0, 4f),
            };

            private static PartyRole[] SeatHealerTetheredSouthAndFreeSupportsWestDpsEast(IReadOnlyList<PartyRole> lineupOrder)
            {
                var healer = lineupOrder[0];
                var notTetheredToHealer = lineupOrder[1];
                var tetheredToHealer = WestToEast.Where(r => r == lineupOrder[2] || r == lineupOrder[3]).ToArray();
                var free = lineupOrder.Skip(4).ToArray();
                var freeHealer = free.First(r => r is PartyRole.RegenHealer or PartyRole.ShieldHealer);
                var freeTank = free.First(r => r.IsTank());
                var freeDps = WestToEast.Where(r => free.Contains(r) && !r.IsTank()).ToArray();
                return
                [
                    healer, notTetheredToHealer, tetheredToHealer[1], tetheredToHealer[0],
                    freeHealer, freeDps[1], freeDps[0], freeTank,
                ];
            }

            private static float FreeSupportsOutsideOnTheirOwnSide(PartyRole role, PartyRole[] seats)
            {
                var west = Array.IndexOf(seats, role) is 4 or 7;
                return west ? ((int)role < 4 ? -38 : -19) : ((int)role < 4 ? 19 : 0);
            }

            private static float FreeSupportsWestDpsEast(PartyRole role, PartyRole[] seats)
            {
                if (role is PartyRole.RegenHealer or PartyRole.ShieldHealer) return -38;
                if (role.IsTank()) return -19;
                return role == WestToEast.First(r => !r.IsTank() && Array.IndexOf(seats, r) >= 4) ? 0 : 19;
            }
        }
    }

    public sealed class DarklitDragonsongJp(DarklitDragonsongJp.Layout layout) : IScenarioAi<DarklitDragonsongRolls>
    {
        public string Name => layout.Name;
        public string Group => layout.Group;

        private const float S = 1f / 2.358f;
        private const float IntercardMarkerRadius = 10f;

        private DarklitDragonsongRolls state = null!;
        private SimWorld world = null!;
        private PartyRole[] seats = [];
        private PartyRole[] afterWaterSwap = [];
        private bool baitEast;

        public void Run(DarklitDragonsongRolls stateParam, SimWorld worldParam)
        {
            state = stateParam;
            world = worldParam;
            state.SomberTank ??= layout.SomberTank;
            seats = layout.Seats(state.LineupOrder);
            afterWaterSwap = SwapFreeWaterWithItsPartnerWhenWatersShareASide();
            var ai = new AiManager(world);
            ai.Move(19.46f, () => ByRole(StackBesideTheUsurper), arrivalTime: 24.06f);
            ai.Move(24.11f, () => ByRole(Middle), arrivalTime: 26.26f);
            ai.Move(31.96f, () => ByRole(role => layout.Lineup(role)), arrivalTime: 41.66f);
            ai.Move(41.66f, () => ByRole(role => Formation(role, seats)), arrivalTime: 45.66f);
            ai.Move(45.66f, () => ByRole(role => Formation(role, afterWaterSwap)), arrivalTime: TowersAt);
            ai.Move(50.56f, () => ByRole(SpiritTakerSpread), arrivalTime: 53.06f);
            ai.Move(53.11f, () => ByRole(IntercardMarkerOnTheSafeHalf), arrivalTime: 57.46f);
            world.Events.Add(57.96f, BaitSomberDanceAwayFromOracle);
            ai.Move(58.06f, () => ByRole(role => role == layout.SomberTank ? FromSim(0, baitEast ? 43 : -43) : null), arrivalTime: 61.26f);
            ai.Move(59.86f, () => ByRole(role => role == layout.SomberTank ? null : AwayFromTheSecondHit(role)), arrivalTime: 61.26f);
            ai.Move(62.46f, () => ByRole(role => role == layout.SomberTank ? JustPastOracleFromCenter() : null), jitter: 0f, arrivalTime: 64.46f);
            ai.Move(67.61f, () => ByRole(role => layout.AkhMorn(role, state.LightPartyAkhMorn)), arrivalTime: 75.16f);
            ai.Move(78.56f, () => ByRole(MornAfahStack), arrivalTime: 83.46f);
        }

        private PartyRole[] SwapFreeWaterWithItsPartnerWhenWatersShareASide()
        {
            var after = seats.ToArray();
            var free = Array.IndexOf(after, state.FreeWater);
            var tetherNorth = Array.IndexOf(after, state.TetherWater) < 2;
            var freeNorth = free < 6;
            if (tetherNorth == freeNorth)
            {
                var partner = 4 + 3 - (free - 4);
                (after[free], after[partner]) = (after[partner], after[free]);
            }
            return after;
        }

        private Vector3 OraclePosition()
            => world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.OracleP4)?.Position ?? Vector3.Zero;

        private Vector3 JustPastOracleFromCenter()
        {
            var oracle = OraclePosition();
            return oracle.LengthSquared() > 0.01f ? oracle + Vector3.Normalize(oracle) * 2f : oracle;
        }

        private void BaitSomberDanceAwayFromOracle()
        {
            var x = OraclePosition().X;
            baitEast = x < -4f * S || MathF.Abs(x) < 4f * S && state.EastWing;
        }

        private static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

        private int Seat(PartyRole role) => Array.IndexOf(afterWaterSwap, role);
        private bool North(PartyRole role) => Seat(role) % 4 < 2;

        private static Vector3? Middle(PartyRole role) => FromSim((int)role % 2 * 0.3f, (int)role * 0.08f);

        private Vector3? StackBesideTheUsurper(PartyRole role) => layout.AkhRhaiStack(role, state.UsurperNorth) + Middle(role)!.Value;

        private static Vector3 Quadrant(int seat, float north, float east)
            => FromSim(seat % 4 < 2 ? north : -north, seat % 4 is 1 or 2 ? east : -east);

        private static Vector3? Formation(PartyRole role, PartyRole[] order)
        {
            var seat = Array.IndexOf(order, role);
            return seat < 4 ? Quadrant(seat, 19, 5.2f) : Quadrant(seat, 5.9f, 8.2f);
        }

        private Vector3? SpiritTakerSpread(PartyRole role) => layout.SpiritTaker(role, Seat(role));

        private Vector3? IntercardMarkerOnTheSafeHalf(PartyRole role)
        {
            var east = !state.EastWing;
            var octant = North(role) ? (east ? 1 : 7) : (east ? 3 : 5);
            var angle = octant * MathF.PI / 4;
            return new Vector3(MathF.Sin(angle), 0, -MathF.Cos(angle)) * IntercardMarkerRadius + Middle(role)!.Value * 0.3f;
        }

        private Vector3? AwayFromTheSecondHit(PartyRole role) => FromSim(North(role) ? 15 : -15, 0) + Middle(role)!.Value * 0.3f;

        private static Vector3? MornAfahStack(PartyRole role) => FromSim(0, 0) + Middle(role)!.Value * 0.3f;

        private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

        public sealed record Layout(
            string Name,
            string Group,
            PartyRole SomberTank,
            Func<PartyRole, bool, Vector3> AkhRhaiStack,
            Func<PartyRole, Vector3> Lineup,
            Func<IReadOnlyList<PartyRole>, PartyRole[]> Seats,
            Func<PartyRole, int, Vector3> SpiritTaker,
            Func<PartyRole, bool, Vector3> AkhMorn)
        {
            private static readonly PartyRole[] DpsInOrder = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

            public static readonly Layout Mana = new("JP · Mana", "JP", PartyRole.MainTank,
                SouthWestOrNorthEastOnHerSide,
                TankHealerNorthDpsSouthLineup,
                FreeSupportsNorthOfFreeDps,
                TowersWideAndTheFreeAcrossTheMiddle,
                (role, lightParties) => AkhMornSpot(role, lightParties));

            public static readonly Layout SupportsWest = new("KR · 09STOP", "KR", PartyRole.OffTank,
                MaterializationOnTheMarks.MainTankAloneAndTheRestAcross,
                SupportsWestAndDpsEastSouthToNorth,
                FreeSupportsWestOfFreeDps,
                (_, seat) => StepOutOfTheTowerOrTheMiddle(seat),
                MainTankSouthOrLightParties);

            private static Vector3 SouthWestOrNorthEastOnHerSide(PartyRole role, bool usurperNorth) => usurperNorth ? new(6.9f, 0, -6.9f) : new(-6.9f, 0, 6.9f);

            private static Vector3 TankHealerNorthDpsSouthLineup(PartyRole role) => role switch
            {
                PartyRole.RegenHealer => new(-7.4f, 0, 0.6f),
                PartyRole.ShieldHealer => new(-2.2f, 0, -1.4f),
                PartyRole.MainTank => new(2.4f, 0, -1.4f),
                PartyRole.OffTank => new(7f, 0, 0.6f),
                PartyRole.MeleeDpsA => new(-7.4f, 0, 8.9f),
                PartyRole.MeleeDpsB => new(-2.2f, 0, 12.2f),
                PartyRole.PhysRangedDps => new(2.4f, 0, 12.2f),
                _ => new(7f, 0, 8.9f),
            };

            private static Vector3 SupportsWestAndDpsEastSouthToNorth(PartyRole role) => role switch
            {
                PartyRole.MainTank => new(-7f, 0, 5f),
                PartyRole.OffTank => new(-7f, 0, 2f),
                PartyRole.RegenHealer => new(-7f, 0, -1f),
                PartyRole.ShieldHealer => new(-7f, 0, -4f),
                PartyRole.MeleeDpsA => new(7f, 0, 5f),
                PartyRole.MeleeDpsB => new(7f, 0, 2f),
                PartyRole.PhysRangedDps => new(7f, 0, -1f),
                _ => new(7f, 0, -4f),
            };

            private static PartyRole[] FreeSupportsNorthOfFreeDps(IReadOnlyList<PartyRole> lineup)
            {
                var (healer, tank, dps) = Free(lineup);
                return [.. lineup.Take(4), healer, tank, dps[1], dps[0]];
            }

            private static PartyRole[] FreeSupportsWestOfFreeDps(IReadOnlyList<PartyRole> lineup)
            {
                var southWest = lineup.Skip(2).Take(2).OrderByDescending(r => r.IsTank()).ThenByDescending(r => Array.IndexOf(DpsInOrder, r)).First();
                var southEast = lineup.Skip(2).Take(2).Single(r => r != southWest);
                var (healer, tank, dps) = Free(lineup);
                return [lineup[0], lineup[1], southEast, southWest, healer, dps[1], dps[0], tank];
            }

            private static (PartyRole Healer, PartyRole Tank, PartyRole[] Dps) Free(IReadOnlyList<PartyRole> lineup)
            {
                var free = lineup.Skip(4).ToArray();
                return (free.First(r => r is PartyRole.RegenHealer or PartyRole.ShieldHealer), free.First(r => r.IsTank()), DpsInOrder.Where(free.Contains).ToArray());
            }

            private static Vector3 TowersWideAndTheFreeAcrossTheMiddle(PartyRole role, int seat)
            {
                if (seat < 4) return Quadrant(seat, 19, 17.2f);
                var west = seat is 4 or 7;
                return FromSim(0, west ? ((int)role < 4 ? -38 : -19) : ((int)role < 4 ? 19 : 0));
            }

            private static Vector3 StepOutOfTheTowerOrTheMiddle(int seat)
            {
                var (x, z) = seat switch
                {
                    0 or 1 => (4f, -6.9f),
                    2 or 3 => (4f, 9.5f),
                    4 or 5 => (7.8f, -2.7f),
                    _ => (7.8f, 3.7f),
                };
                return new Vector3(seat % 4 is 1 or 2 ? x : -x, 0, z);
            }
        }
    }

    public sealed class CrystallizeTime(string name = "NA priority / 7-1 Akh Morn (MT solo)", string group = "NA", bool lpdu = false) : IScenarioAi<CrystallizeTimeRolls>
    {
        public static CrystallizeTime Lpdu => new("EU · LPDU", "EU", lpdu: true);

        public string Name => name;
        public string Group => group;

        private const float RunSpeed = 6f;
        private const float ReferenceScale = 10f / 23.74f;
        private const float SpreadClearance = 6f;
        private const float FragmentClearance = 9f;
        private const float AeroKnockbackEndsAt = 116.52f;
        private const float StopCleansingAt = 130.17f;
        private const float ArrivalMargin = 0.25f;

        private static readonly PartyRole[] Priority =
            [PartyRole.ShieldHealer, PartyRole.RegenHealer, PartyRole.OffTank, PartyRole.MainTank,
             PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

        private static readonly Vector3[] SpreadCandidates = CreateSpreadCandidates();

        private CrystallizeTimeRolls state = null!;
        private SimWorld world = null!;
        private AiManager ai = null!;
        private readonly Dictionary<PartyRole, CrystallizeTimeAssignment> assignments = new();
        private readonly Dictionary<PartyRole, CrystallizeTimeAssignment> puddleTargets = new();
        private readonly Dictionary<PartyRole, Vector3> spreadSpots = new();
        private readonly HashSet<PartyRole> knockedByAero = [];
        private readonly HashSet<PartyRole> holdingClaw = [];
        private readonly HashSet<PartyRole> holdingFang = [];
        private readonly Dictionary<PartyRole, int> moveOrders = new();

        public void Run(CrystallizeTimeRolls stateParam, SimWorld worldParam)
        {
            state = stateParam;
            world = worldParam;
            ai = new AiManager(world);
            puddleTargets.Clear();
            spreadSpots.Clear();
            knockedByAero.Clear();
            holdingClaw.Clear();
            holdingFang.Clear();
            moveOrders.Clear();
            AssignSidesByPriority();

            world.Events.Add(104.57f, () => FollowRoute(state.SlowNorthwest ? PRE_HG_1_NW : PRE_HG_1_NE, at: 104.57f, arriveBy: 111.77f));
            world.Events.Add(112.37f, () => FollowRoute(state.SlowNorthwest ? POST_HG_1_NW : POST_HG_1_NE, at: 112.37f, arriveBy: 114.97f));
            world.Events.Add(114.97f, RememberWhoAeroKnocksBack);
            world.Events.Add(115.07f, () => FollowRoute(PUDDLE_DODGE, at: 115.07f));
            world.Events.Add(115.77f, () => FollowRoute(state.SlowNorthwest ? POST_KB_NW : POST_KB_NE, at: 115.77f, arriveBy: 117.27f));
            world.Events.Add(117.57f, () => FollowRoute(state.SlowNorthwest ? POST_HG_2_NW : POST_HG_2_NE, at: 117.57f, arriveBy: 117.87f));
            world.Events.Add(118.87f, () => FollowRoute(state.East ? POST_UD_E : POST_UD_W, at: 118.87f, arriveBy: 120.57f));
            world.Events.Add(120.57f, () => FollowRoute(state.East ? POST_EARLY_SOAK_E : POST_EARLY_SOAK_W, at: 120.57f, arriveBy: 121.07f));
            world.Events.Add(122.67f, () => FollowRoute(state.East ? POST_HG_3_E : POST_HG_3_W, at: 122.67f, arriveBy: 123.17f));
            world.Events.Add(123.67f, () => FollowRoute(state.East ? POST_EXA_2_E : POST_EXA_2_W, at: 123.67f, arriveBy: 125.17f));
            world.Events.Add(125.57f, () => FollowRoute(state.Corner switch
            {
                CrystallizeCorner.NW => POST_EXA_3_NW,
                CrystallizeCorner.NE => POST_EXA_3_NE,
                CrystallizeCorner.SE => POST_EXA_3_SE,
                _ => POST_EXA_3_SW,
            }, at: 125.57f, arriveBy: 127.17f));
            world.Events.Add(127.97f, () => FollowRoute(state.Corner switch
            {
                CrystallizeCorner.NW => POST_EXA_4_NW,
                CrystallizeCorner.NE => POST_EXA_4_NE,
                CrystallizeCorner.SE => POST_EXA_4_SE,
                _ => POST_EXA_4_SW,
            }, at: 127.97f, arriveBy: 129.57f));
            world.Events.Add(130.17f, () => MoveEveryBot(RewindSpot, at: 130.17f, arriveBy: 131.57f));
            world.Events.Add(134.97f, spreadSpots.Clear);
            world.Events.Add(150.77f, () => MoveEveryBot(role => AkhMornSpot(role, state.LightPartyAkhMorn), at: 150.77f, arriveBy: 157.97f));
            world.Events.Add(161.47f, () => MoveEveryBot(MornAfahSpot, at: 161.47f, arriveBy: 167.57f));
        }

        public void Tick(CrystallizeTimeRolls stateParam, SimWorld worldParam, float delta)
        {
            foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
            {
                var role = ((ISimPartyMember)member).Role;
                ReactToClawCaught(member, role);
                ReactToFangCleansed(member, role);
            }
            ChasePuddles();
            if (Elapsed is >= 134.97f and < 137.57f) SpreadAwayFromPlayersForSpiritTaker();
        }

        private void AssignSidesByPriority()
        {
            assignments.Clear();
            foreach (var role in Enum.GetValues<PartyRole>())
                assignments[role] = state.Debuff(role) switch
                {
                    CrystallizeDebuff.RedAero => IsWestOfPair(role) ? CrystallizeTimeAssignment.AeroWest : CrystallizeTimeAssignment.AeroEast,
                    CrystallizeDebuff.RedIce => IsWestOfPair(role) ? CrystallizeTimeAssignment.IceWest : CrystallizeTimeAssignment.IceEast,
                    CrystallizeDebuff.BlueEruption => CrystallizeTimeAssignment.Eruption,
                    CrystallizeDebuff.BlueIce => CrystallizeTimeAssignment.Ice,
                    CrystallizeDebuff.BlueDarkness => CrystallizeTimeAssignment.Darkness,
                    _ => CrystallizeTimeAssignment.Water,
                };
        }

        private bool IsWestOfPair(PartyRole role) => Priority.First(r => state.Debuff(r) == state.Debuff(role)) == role;

        private PartyRole RoleOf(CrystallizeTimeAssignment assignment) => assignments.First(a => a.Value == assignment).Key;

        private float Elapsed => world.Events.Elapsed;

        private IEnumerable<SimCharacter> Bots() => world.Party.ActiveMembers().Where(world.Party.IsBotDriven).ToList();

        private void FollowRoute(IReadOnlyDictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination> route, float at, float? arriveBy = null, [CallerLineNumber] int line = 0)
        {
            foreach (var (assignment, destination) in route)
            {
                var role = RoleOf(assignment);
                puddleTargets.Remove(role);
                if (world.Party.Get(role) is not { } bot || !bot.IsAlive()) continue;
                var target = destination.Puddle is { } puddleOf && state.DragonPuddles.TryGetValue(RoleOf(puddleOf), out var puddle) ? puddle : destination.Position;
                ai.Order(bot, target, at, arriveBy, line: line);
                if (!world.Party.IsBotDriven(bot)) continue;
                if (destination.Puddle is { } source)
                {
                    CancelPendingMove(role);
                    puddleTargets[role] = source;
                }
                else
                {
                    var leaveNoSoonerThan = knockedByAero.Contains(role) ? AeroKnockbackEndsAt : 0f;
                    MoveLeavingAsLateAsPossible(bot, role, destination.Position, arriveBy, leaveNoSoonerThan);
                }
            }
        }

        private void MoveEveryBot(Func<PartyRole, Vector3> spot, float at, float arriveBy, [CallerLineNumber] int line = 0)
        {
            puddleTargets.Clear();
            foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
            {
                var role = ((ISimPartyMember)member).Role;
                ai.Order(member, spot(role), at, arriveBy, line: line);
                if (world.Party.IsBotDriven(member)) MoveLeavingAsLateAsPossible(member, role, spot(role), arriveBy);
            }
        }

        private void MoveLeavingAsLateAsPossible(SimCharacter bot, PartyRole role, Vector3 destination, float? arriveBy, float leaveNoSoonerThan = 0f)
        {
            var walk = Vector2.Distance(new Vector2(bot.Position.X, bot.Position.Z), new Vector2(destination.X, destination.Z)) / RunSpeed;
            var leaveAt = MathF.Max(leaveNoSoonerThan, arriveBy is { } deadline ? deadline - ArrivalMargin - walk : 0f);
            var order = CancelPendingMove(role);
            if (leaveAt <= Elapsed)
            {
                bot.MoveTo(destination, RunSpeed);
                return;
            }
            world.Events.Add(leaveAt - Elapsed, () =>
            {
                if (moveOrders[role] == order && bot.IsAlive()) bot.MoveTo(destination, RunSpeed);
            });
        }

        private void MoveNow(SimCharacter member, PartyRole role, Vector3 destination, [CallerLineNumber] int line = 0)
        {
            CancelPendingMove(role);
            ai.MoveNow(member, destination, RunSpeed, line: line);
        }

        private int CancelPendingMove(PartyRole role) => moveOrders[role] = moveOrders.GetValueOrDefault(role) + 1;

        private void RememberWhoAeroKnocksBack()
        {
            var aeros = state.Holders(CrystallizeDebuff.RedAero).Select(world.Party.Get).OfType<SimCharacter>().ToList();
            foreach (var member in world.Party.ActiveMembers())
                if (member is ISimPartyMember slot && aeros.Any(a => a != member && Vector3.Distance(a.Position, member.Position) <= 15f))
                    knockedByAero.Add(slot.Role);
        }

        private void ReactToClawCaught(SimCharacter bot, PartyRole role)
        {
            var holds = bot.HasStatus(StatusId.Wyrmclaw);
            if (holds) { holdingClaw.Add(role); return; }
            if (!holdingClaw.Remove(role) || state.Debuff(role) != CrystallizeDebuff.RedAero) return;
            var escape = state.East ? POST_EARLY_SOAK_E : POST_EARLY_SOAK_W;
            MoveNow(bot, role, escape[assignments[role]].Position);
        }

        private void ReactToFangCleansed(SimCharacter bot, PartyRole role)
        {
            var holds = bot.HasStatus(StatusId.Wyrmfang);
            if (holds) { holdingFang.Add(role); return; }
            if (!holdingFang.Remove(role) || Elapsed >= StopCleansingAt) return;
            puddleTargets.Remove(role);
            if (AfterCleanse.TryGetValue(assignments[role], out var next)) MoveNow(bot, role, next.Position);
        }

        private IReadOnlyDictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination> AfterCleanse => state.Corner switch
        {
            CrystallizeCorner.NW => POST_SOAK_TARGET_NW,
            CrystallizeCorner.NE => POST_SOAK_TARGET_NE,
            CrystallizeCorner.SE => POST_SOAK_TARGET_SE,
            _ => POST_SOAK_TARGET_SW,
        };

        private void ChasePuddles()
        {
            foreach (var (role, source) in puddleTargets)
                if (world.Party.Get(role) is { } bot && bot.IsAlive()
                    && state.DragonPuddles.TryGetValue(RoleOf(source), out var puddle))
                    bot.MoveTo(puddle, RunSpeed);
        }

        private Vector3 RewindSpot(PartyRole role)
        {
            var groupOne = InGroupOne(role);
            var tank = role.IsTank();
            var leadEast = state.Corner is CrystallizeCorner.NW or CrystallizeCorner.SE ? groupOne : !groupOne;
            var front = tank ? 22.7f : 20.5f;
            var back = tank ? 18.2f : 15.4f;
            var north = (state.North ? 1 : -1) * (leadEast ? back : front);
            var east = (state.East ? 1 : -1) * (leadEast ? front : back);
            return new Vector3(east * ReferenceScale, 0, -north * ReferenceScale);
        }

        private static bool InGroupOne(PartyRole role)
            => role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

        private Vector3 TanksToTheWallHealersStayDpsInward(PartyRole role)
        {
            var crystalBesideGroupOne = state.Corner == CrystallizeCorner.NE;
            var southwest = role switch
            {
                PartyRole.MainTank => new Vector3(-9.8f, 0, 16.2f),
                PartyRole.OffTank => new Vector3(-16.2f, 0, 9.7f),
                PartyRole.RegenHealer => crystalBesideGroupOne ? new Vector3(-7f, 0, 9.9f) : new Vector3(-5f, 0, 11.5f),
                PartyRole.ShieldHealer => crystalBesideGroupOne ? new Vector3(-11.5f, 0, 5f) : new Vector3(-9.9f, 0, 7f),
                PartyRole.MeleeDpsA => new Vector3(3.5f, 0, 2.2f),
                PartyRole.PhysRangedDps => new Vector3(-1.6f, 0, 5.4f),
                PartyRole.MeleeDpsB => new Vector3(-6.9f, 0, -0.5f),
                _ => new Vector3(-1.2f, 0, -3.5f),
            };
            return state.Corner switch
            {
                CrystallizeCorner.SW => southwest,
                CrystallizeCorner.NW => new Vector3(-southwest.Z, 0, southwest.X),
                CrystallizeCorner.NE => -southwest,
                _ => new Vector3(southwest.Z, 0, -southwest.X),
            };
        }

        private static Vector3 MornAfahSpot(PartyRole role) => Vector3.Zero;

        private static Vector3[] CreateSpreadCandidates()
        {
            var spots = new List<Vector3>();
            for (var x = -18; x <= 18; x += 6)
                for (var z = -18; z <= 18; z += 6)
                {
                    var spot = new Vector3(x, 0, z);
                    if (spot.Length() <= 18.5f && Vector3.Distance(spot, FragmentPosition) >= FragmentClearance) spots.Add(spot);
                }
            return spots.ToArray();
        }

        private void SpreadAwayFromPlayersForSpiritTaker()
        {
            var players = world.Party.ActiveMembers().Where(m => !world.Party.IsBotDriven(m)).ToList();
            foreach (var bot in Bots().OrderBy(b => ((ISimPartyMember)b).Role))
            {
                var role = ((ISimPartyMember)bot).Role;
                bool Clear(Vector3 spot) =>
                    players.All(p => Vector3.Distance(spot, p.Position) >= SpreadClearance)
                    && spreadSpots.All(s => s.Key == role || Vector3.Distance(spot, s.Value) >= SpreadClearance);
                if (spreadSpots.TryGetValue(role, out var current) && Clear(current)) continue;
                if (lpdu && TanksToTheWallHealersStayDpsInward(role) is var own && Clear(own) && Vector3.Distance(own, FragmentPosition) >= FragmentClearance)
                {
                    spreadSpots[role] = own;
                    bot.MoveTo(own, RunSpeed);
                    continue;
                }
                var spot = SpreadCandidates.Where(Clear).OrderBy(c => Vector3.DistanceSquared(bot.Position, c)).Cast<Vector3?>().FirstOrDefault();
                if (spot is not { } chosen) continue;
                spreadSpots[role] = chosen;
                bot.MoveTo(chosen, RunSpeed);
            }
        }
    }

    public sealed class CrystallizeTimeJp(CrystallizeTimeJp.Layout layout) : IScenarioAi<CrystallizeTimeRolls>
    {
        public string Name => layout.Name;
        public string Group => layout.Group;

        private const float RunSpeed = 6f;
        private const float ReferenceScale = 10f / 23.74f;
        private const float AeroKnockbackEndsAt = 116.52f;
        private const float StopCleansingAt = 130.17f;
        private const float ArrivalMargin = 0.25f;
        private const float SpiritTakerSpreadAt = 133.97f;
        private const float SpiritTakerLandsAt = 137.37f;
        private const float AllHourglassDebuffsGone = 118.6f;
        private const float OneSecondLeftOnReturn = StunAt - 1f;
        private const float FirstPressEarliest = 1f;
        private const float FirstPressLatest = 2f;
        private const float GapBetweenPressesShortest = 0.3f;
        private const float GapBetweenPressesLongest = 1f;

        private static readonly PartyRole[] WestToEast =
            [PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
             PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer];

        private static readonly (Sign Sign, CrystallizeTimeAssignment Path)[] PuddlesClockwiseFromEast =
        [
            (Sign.Attack1, CrystallizeTimeAssignment.Darkness), (Sign.Attack2, CrystallizeTimeAssignment.Water),
            (Sign.Attack3, CrystallizeTimeAssignment.Ice), (Sign.Attack4, CrystallizeTimeAssignment.Eruption),
        ];

        private CrystallizeTimeRolls state = null!;
        private SimWorld world = null!;
        private AiManager ai = null!;
        private readonly Dictionary<PartyRole, CrystallizeTimeAssignment> assignments = new();
        private readonly Dictionary<PartyRole, CrystallizeTimeAssignment> puddleTargets = new();
        private readonly HashSet<PartyRole> knockedByAero = [];
        private readonly HashSet<PartyRole> holdingClaw = [];
        private readonly HashSet<PartyRole> holdingFang = [];
        private readonly Dictionary<PartyRole, int> moveOrders = new();
        private float elapsed;

        public void Run(CrystallizeTimeRolls stateParam, SimWorld worldParam)
        {
            state = stateParam;
            world = worldParam;
            ai = new AiManager(world);
            elapsed = 0f;
            puddleTargets.Clear();
            knockedByAero.Clear();
            holdingClaw.Clear();
            holdingFang.Clear();
            moveOrders.Clear();
            AssignSidesByPriority();
            if (layout.BluesTakePuddlesByMark) BluesMarkThemselvesForAPuddle();
            if (layout.ResistsTheFirstWing) EveryoneResistsTheFirstWing();

            world.Events.Add(104.57f, () => FollowRoute(state.SlowNorthwest ? PRE_HG_1_NW : PRE_HG_1_NE, at: 104.57f, arriveBy: 111.77f));
            world.Events.Add(112.37f, () => FollowRoute(state.SlowNorthwest ? POST_HG_1_NW : POST_HG_1_NE, at: 112.37f, arriveBy: 114.97f));
            world.Events.Add(114.97f, RememberWhoAeroKnocksBack);
            world.Events.Add(115.07f, () => FollowRoute(PUDDLE_DODGE, at: 115.07f));
            world.Events.Add(115.77f, () => FollowRoute(state.SlowNorthwest ? POST_KB_NW : POST_KB_NE, at: 115.77f, arriveBy: 117.27f));
            world.Events.Add(117.57f, () => FollowRoute(state.SlowNorthwest ? POST_HG_2_NW : POST_HG_2_NE, at: 117.57f, arriveBy: 117.87f));
            world.Events.Add(118.87f, () => FollowRoute(state.East ? POST_UD_E : POST_UD_W, at: 118.87f, arriveBy: 120.57f));
            world.Events.Add(120.57f, () => FollowRoute(state.East ? POST_EARLY_SOAK_E : POST_EARLY_SOAK_W, at: 120.57f, arriveBy: 121.07f));
            world.Events.Add(122.67f, () => FollowRoute(state.East ? POST_HG_3_E : POST_HG_3_W, at: 122.67f, arriveBy: 123.17f));
            world.Events.Add(123.67f, () => FollowRoute(state.East ? POST_EXA_2_E : POST_EXA_2_W, at: 123.67f, arriveBy: 125.17f));
            world.Events.Add(125.57f, () => FollowRoute(state.Corner switch
            {
                CrystallizeCorner.NW => POST_EXA_3_NW,
                CrystallizeCorner.NE => POST_EXA_3_NE,
                CrystallizeCorner.SE => POST_EXA_3_SE,
                _ => POST_EXA_3_SW,
            }, at: 125.57f, arriveBy: 127.17f));
            world.Events.Add(127.97f, () => FollowRoute(state.Corner switch
            {
                CrystallizeCorner.NW => POST_EXA_4_NW,
                CrystallizeCorner.NE => POST_EXA_4_NE,
                CrystallizeCorner.SE => POST_EXA_4_SE,
                _ => POST_EXA_4_SW,
            }, at: 127.97f, arriveBy: 129.57f));
            world.Events.Add(StopCleansingAt, () => SendEveryone(role => layout.Rewind(state, role), at: StopCleansingAt, arriveBy: 131.57f));
            world.Events.Add(SpiritTakerSpreadAt, () => SendEveryone(role => layout.SpiritTaker(state, role), at: SpiritTakerSpreadAt, arriveBy: SpiritTakerLandsAt));
            world.Events.Add(150.77f, () => SendEveryone(role => layout.AkhMorn(role, state.LightPartyAkhMorn), at: 150.77f, arriveBy: 157.97f));
            world.Events.Add(161.47f, () => SendEveryone(MornAfahStack, at: 161.47f, arriveBy: 167.57f));
        }

        public void Tick(CrystallizeTimeRolls stateParam, SimWorld worldParam, float delta)
        {
            elapsed = world.Events.Elapsed;
            foreach (var bot in world.Party.ActiveMembers().ToList())
            {
                var role = ((ISimPartyMember)bot).Role;
                ReactToClawCaught(bot, role);
                ReactToFangCleansed(bot, role);
            }
            ChasePuddles();
        }

        private void AssignSidesByPriority()
        {
            assignments.Clear();
            foreach (var role in Enum.GetValues<PartyRole>())
                assignments[role] = state.Debuff(role) switch
                {
                    CrystallizeDebuff.RedAero => IsWestOfPair(role) ? CrystallizeTimeAssignment.AeroWest : CrystallizeTimeAssignment.AeroEast,
                    CrystallizeDebuff.RedIce => IsWestOfPair(role) ? CrystallizeTimeAssignment.IceWest : CrystallizeTimeAssignment.IceEast,
                    CrystallizeDebuff.BlueEruption => CrystallizeTimeAssignment.Eruption,
                    CrystallizeDebuff.BlueIce => CrystallizeTimeAssignment.Ice,
                    CrystallizeDebuff.BlueDarkness => CrystallizeTimeAssignment.Darkness,
                    _ => CrystallizeTimeAssignment.Water,
                };
        }

        private void BluesMarkThemselvesForAPuddle()
        {
            var reactions = new Rng(PressOrderSeed());
            var pressedAfter = Between(reactions, FirstPressEarliest, FirstPressLatest);
            var blues = reactions.Shuffle(Enum.GetValues<PartyRole>().Where(r => !IsRed(state.Debuff(r))).ToArray());
            foreach (var (role, (sign, path)) in blues.Zip(PuddlesClockwiseFromEast))
            {
                world.Events.Add(DebuffsAt + pressedAfter, () =>
                {
                    if (world.Party.Get(role) is { } member && member.IsAlive() && world.Party.IsBotDriven(member))
                        world.Party.Mark(sign, member);
                });
                world.Events.Add(AllHourglassDebuffsGone, () => assignments[role] = path);
                pressedAfter += Between(reactions, GapBetweenPressesShortest, GapBetweenPressesLongest);
            }
            world.Events.Add(StopCleansingAt, world.Party.ClearMarks);
        }

        private int PressOrderSeed() => Enum.GetValues<PartyRole>().Aggregate((int)state.Corner * 2 + (state.SlowNorthwest ? 1 : 0), (seed, role) => seed * 7 + (int)state.Debuff(role));

        private static float Between(Rng rng, float shortest, float longest) => shortest + rng.NextSingle() * (longest - shortest);

        private void EveryoneResistsTheFirstWing()
        {
            foreach (var role in Enum.GetValues<PartyRole>()) ai.UseAction(OneSecondLeftOnReturn, role, KnockbackImmunity.ActionId);
        }

        private bool IsWestOfPair(PartyRole role) => WestToEast.First(r => state.Debuff(r) == state.Debuff(role)) == role;

        private PartyRole RoleOf(CrystallizeTimeAssignment assignment) => assignments.First(a => a.Value == assignment).Key;

        private void FollowRoute(IReadOnlyDictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination> route, float at, float? arriveBy = null, [CallerLineNumber] int line = 0)
        {
            foreach (var (assignment, destination) in route)
            {
                var role = RoleOf(assignment);
                puddleTargets.Remove(role);
                if (world.Party.Get(role) is not { } bot || !bot.IsAlive()) continue;
                var target = destination.Puddle is { } puddleOf && state.DragonPuddles.TryGetValue(RoleOf(puddleOf), out var puddle) ? puddle : destination.Position;
                ai.Order(bot, target, at, arriveBy, line: line);
                if (!world.Party.IsBotDriven(bot)) continue;
                if (destination.Puddle is { } source)
                {
                    CancelPendingMove(role);
                    puddleTargets[role] = source;
                }
                else
                {
                    var leaveNoSoonerThan = knockedByAero.Contains(role) ? AeroKnockbackEndsAt : 0f;
                    MoveLeavingAsLateAsPossible(bot, role, destination.Position, arriveBy, leaveNoSoonerThan);
                }
            }
        }

        private static Vector3 MornAfahStack(PartyRole role) => Vector3.Zero;

        private void SendEveryone(Func<PartyRole, Vector3> spot, float at, float arriveBy, [CallerLineNumber] int line = 0)
        {
            puddleTargets.Clear();
            foreach (var member in world.Party.ActiveMembers().ToList())
            {
                var role = ((ISimPartyMember)member).Role;
                ai.Order(member, spot(role), at, arriveBy, line: line);
                if (world.Party.IsBotDriven(member)) MoveLeavingAsLateAsPossible(member, role, spot(role), arriveBy);
            }
        }

        private void MoveLeavingAsLateAsPossible(SimCharacter bot, PartyRole role, Vector3 destination, float? arriveBy, float leaveNoSoonerThan = 0f)
        {
            var walk = Vector2.Distance(new Vector2(bot.Position.X, bot.Position.Z), new Vector2(destination.X, destination.Z)) / RunSpeed;
            var leaveAt = MathF.Max(leaveNoSoonerThan, arriveBy is { } deadline ? deadline - ArrivalMargin - walk : 0f);
            var order = CancelPendingMove(role);
            if (leaveAt <= elapsed)
            {
                bot.MoveTo(destination, RunSpeed);
                return;
            }
            world.Events.Add(leaveAt - elapsed, () =>
            {
                if (moveOrders[role] == order && bot.IsAlive()) bot.MoveTo(destination, RunSpeed);
            });
        }

        private void MoveNow(SimCharacter member, PartyRole role, Vector3 destination, [CallerLineNumber] int line = 0)
        {
            CancelPendingMove(role);
            ai.MoveNow(member, destination, RunSpeed, line: line);
        }

        private int CancelPendingMove(PartyRole role) => moveOrders[role] = moveOrders.GetValueOrDefault(role) + 1;

        private void RememberWhoAeroKnocksBack()
        {
            var aeros = state.Holders(CrystallizeDebuff.RedAero).Select(world.Party.Get).OfType<SimCharacter>().ToList();
            foreach (var member in world.Party.ActiveMembers())
                if (member is ISimPartyMember slot && aeros.Any(a => a != member && Vector3.Distance(a.Position, member.Position) <= 15f))
                    knockedByAero.Add(slot.Role);
        }

        private void ReactToClawCaught(SimCharacter bot, PartyRole role)
        {
            var holds = bot.HasStatus(StatusId.Wyrmclaw);
            if (holds) { holdingClaw.Add(role); return; }
            if (!holdingClaw.Remove(role) || state.Debuff(role) != CrystallizeDebuff.RedAero) return;
            var escape = state.East ? POST_EARLY_SOAK_E : POST_EARLY_SOAK_W;
            MoveNow(bot, role, escape[assignments[role]].Position);
        }

        private void ReactToFangCleansed(SimCharacter bot, PartyRole role)
        {
            var holds = bot.HasStatus(StatusId.Wyrmfang);
            if (holds) { holdingFang.Add(role); return; }
            if (!holdingFang.Remove(role) || elapsed >= StopCleansingAt) return;
            puddleTargets.Remove(role);
            if (AfterCleanse.TryGetValue(assignments[role], out var next)) MoveNow(bot, role, next.Position);
        }

        private IReadOnlyDictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination> AfterCleanse => state.Corner switch
        {
            CrystallizeCorner.NW => POST_SOAK_TARGET_NW,
            CrystallizeCorner.NE => POST_SOAK_TARGET_NE,
            CrystallizeCorner.SE => POST_SOAK_TARGET_SE,
            _ => POST_SOAK_TARGET_SW,
        };

        private void ChasePuddles()
        {
            foreach (var (role, source) in puddleTargets)
                if (world.Party.Get(role) is { } bot && bot.IsAlive()
                    && state.DragonPuddles.TryGetValue(RoleOf(source), out var puddle))
                    bot.MoveTo(puddle, RunSpeed);
        }

        public sealed record Layout(
            string Name,
            string Group,
            Func<CrystallizeTimeRolls, PartyRole, Vector3> Rewind,
            Func<CrystallizeTimeRolls, PartyRole, Vector3> SpiritTaker,
            Func<PartyRole, bool, Vector3> AkhMorn)
        {
            private const float MarkerRadius = 10f;

            public bool BluesTakePuddlesByMark { get; init; }
            public bool ResistsTheFirstWing { get; init; }

            public static readonly Layout Mana = new("JP · Mana", "JP",
                StackInTheSafeCorner,
                MarkersTurnedToTheCorner,
                (role, lightParties) => AkhMornSpot(role, lightParties, soloTank: PartyRole.OffTank));

            public static readonly Layout PuddlesByMark = new("KR · 09STOP", "KR",
                TanksLeadTheSecondWing,
                MarkersWithTheTanksStayingPut,
                MainTankSouthOrLightParties) { BluesTakePuddlesByMark = true, ResistsTheFirstWing = true };

            private static Vector3 StackInTheSafeCorner(CrystallizeTimeRolls state, PartyRole role)
            {
                var groupOne = role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;
                var tank = role.IsTank();
                var leadEast = state.Corner is CrystallizeCorner.NW or CrystallizeCorner.SE ? groupOne : !groupOne;
                var front = tank ? 22.7f : 20.5f;
                var back = tank ? 18.2f : 15.4f;
                var north = (state.North ? 1 : -1) * (leadEast ? back : front);
                var east = (state.East ? 1 : -1) * (leadEast ? front : back);
                return new Vector3(east * ReferenceScale, 0, -north * ReferenceScale);
            }

            private static Vector3 MarkersTurnedToTheCorner(CrystallizeTimeRolls state, PartyRole role)
            {
                var relativeNorthOctant = role switch
                {
                    PartyRole.MainTank => -0.7f,
                    PartyRole.OffTank => 0.7f,
                    PartyRole.PhysRangedDps => -1f,
                    PartyRole.CasterDps => 1f,
                    PartyRole.RegenHealer => -2f,
                    PartyRole.ShieldHealer => 2f,
                    PartyRole.MeleeDpsA => -3f,
                    _ => 3f,
                };
                var radius = role.IsTank() ? 17.6f : MarkerRadius;
                var octant = relativeNorthOctant + (state.North ? 0 : 4);
                var angle = octant * MathF.PI / 4;
                return new Vector3(MathF.Sin(angle), 0, -MathF.Cos(angle)) * radius;
            }

            private static Vector3 TanksLeadTheSecondWing(CrystallizeTimeRolls state, PartyRole role)
            {
                var secondWingEdge = state.North ? -1 : 1;
                var leftFacingTheEdge = role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;
                var east = leftFacingTheEdge ? secondWingEdge : -secondWingEdge;
                var hitByTheFirstWing = east > 0 == state.East;
                return role.IsTank()
                    ? new Vector3(east * 12.5f, 0, secondWingEdge * (hitByTheFirstWing ? 13.8f : 13f))
                    : new Vector3(east * 1.5f, 0, secondWingEdge * (hitByTheFirstWing ? 3f : 5f));
            }

            private static Vector3 MarkersWithTheTanksStayingPut(CrystallizeTimeRolls state, PartyRole role) => role switch
            {
                PartyRole.MainTank or PartyRole.OffTank => TanksLeadTheSecondWing(state, role),
                PartyRole.ShieldHealer => Vector3.Zero,
                PartyRole.CasterDps => AtOctant(1),
                PartyRole.MeleeDpsB => AtOctant(3),
                PartyRole.MeleeDpsA => AtOctant(5),
                PartyRole.RegenHealer => AtOctant(6),
                _ => AtOctant(7),
            };

            private static Vector3 AtOctant(int octant)
                => new Vector3(MathF.Sin(octant * MathF.PI / 4), 0, -MathF.Cos(octant * MathF.PI / 4)) * MarkerRadius;
        }
    }
}
