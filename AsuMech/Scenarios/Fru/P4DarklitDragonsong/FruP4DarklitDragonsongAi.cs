using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P4DarklitDragonsong.FruP4DarklitDragonsongAi.Layout;
using static AsuMech.Scenarios.Fru.P4DarklitDragonsong.FruP4DarklitDragonsongState;

namespace AsuMech.Scenarios.Fru.P4DarklitDragonsong;

public sealed class FruP4DarklitDragonsongAi(FruP4DarklitDragonsongAi.Layout layout, bool playerBaitsSomberDance) : IScenarioAi<FruP4DarklitDragonsongState>
{
    public string Name => playerBaitsSomberDance ? $"{layout.Name} · you take Somber Dance" : layout.Name;
    public string Group => layout.Group;

    private FruP4DarklitDragonsongState state = null!;
    private SimWorld world = null!;
    private PartyRole[] seats = [];
    private PartyRole[] afterWaterFlex = [];
    private PartyRole somberTank;
    private bool baitEast;

    public void Run(FruP4DarklitDragonsongState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        seats = layout.Seats(state.LineupOrder);
        afterWaterFlex = FlexFreeWaterOppositeTheTowerWater();
        somberTank = state.SomberTank ??= ChooseSomberTank();
        var ai = new AiManager(world);
        ai.Move(2f, () => ByRole(StackForAkhRhai), arrivalTime: 6.6f);
        ai.Move(6.65f, () => ByRole(DodgeAkhRhai), arrivalTime: 8.8f);
        ai.Move(14.5f, () => ByRole(role => layout.Lineup(role)), arrivalTime: 24.2f);
        ai.Move(24.2f, () => ByRole(role => Formation(role, seats)), arrivalTime: 28.2f);
        ai.Move(28.2f, () => ByRole(role => Formation(role, afterWaterFlex)), arrivalTime: TowersAt);
        ai.Move(33.1f, () => ByRole(SpiritTakerSpread), arrivalTime: 35.6f);
        ai.Move(35.65f, () => ByRole(WaterStack), arrivalTime: 40f);
        world.Events.Add(40.5f, BaitSomberDanceAwayFromOracle);
        ai.Move(40.6f, () => ByRole(role => role == somberTank ? FromSim(0, baitEast ? 43 : -43) : null), arrivalTime: 43.8f);
        ai.Move(42.4f, () => ByRole(role => role == somberTank ? null : DanceParty(role)), arrivalTime: 43.8f);
        ai.Move(45f, () => ByRole(role => role == somberTank ? JustPastOracleFromCenter() : null), jitter: 0f, arrivalTime: 47f);
        ai.Move(50.15f, () => ByRole(role => FruP4AkhMornAi.Spot(role, state.LightPartyAkhMorn)), arrivalTime: 57.7f);
        ai.Move(61.1f, () => ByRole(MornAfahStack), arrivalTime: 66f);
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
