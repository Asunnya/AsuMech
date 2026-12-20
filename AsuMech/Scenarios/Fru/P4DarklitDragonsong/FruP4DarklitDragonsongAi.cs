using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P4DarklitDragonsong.FruP4DarklitDragonsongLayout;
using static AsuMech.Scenarios.Fru.P4DarklitDragonsong.FruP4DarklitDragonsongState;

namespace AsuMech.Scenarios.Fru.P4DarklitDragonsong;

public sealed class FruP4DarklitDragonsongAi(FruP4DarklitDragonsongLayout layout, bool playerBaitsSomberDance) : IScenarioAi<FruP4DarklitDragonsongState>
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
        ai.Move(2f, () => ByRole(Middle), arrivalTime: 6.6f);
        ai.Move(6.65f, () => ByRole(OpeningSpread), arrivalTime: 8.8f);
        ai.Move(14.5f, () => ByRole(role => layout.Lineup(role)), arrivalTime: 24.2f);
        ai.Move(24.2f, () => ByRole(role => Formation(role, seats)), arrivalTime: 28.2f);
        ai.Move(28.2f, () => ByRole(role => Formation(role, afterWaterFlex)), arrivalTime: TowersAt);
        ai.Move(33.1f, () => ByRole(SpiritTakerSpread), arrivalTime: 35.6f);
        ai.Move(35.65f, () => ByRole(WaterStack), arrivalTime: 40f);
        world.Events.Add(40.5f, BaitSomberDanceAwayFromOracle);
        ai.Move(40.6f, () => ByRole(role => role == somberTank ? FromSim(0, baitEast ? 43 : -43) : null), arrivalTime: 43.8f);
        ai.Move(42.4f, () => ByRole(role => role == somberTank ? null : DanceParty(role)), arrivalTime: 43.8f);
        ai.Move(45f, () => ByRole(role => role == somberTank ? JustPastOracleFromCenter() : null), jitter: 0f, arrivalTime: 47f);
        ai.Move(50.15f, () => ByRole(AkhMorn), arrivalTime: 57.7f);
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

    private static Vector3? AkhMorn(PartyRole role) => role == PartyRole.MainTank ? new Vector3(-9.3f, 0, 0) : Vector3.Zero;

    private static Vector3? MornAfahStack(PartyRole role) => FromSim(0, 0) + Middle(role)!.Value * 0.3f;

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
