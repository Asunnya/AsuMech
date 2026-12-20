using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P2LightRampant.FruP2LightRampantState;

namespace AsuMech.Scenarios.Fru.P2LightRampant;

public sealed class FruP2LightRampantAi(FruP2LightRampantLayout layout) : IScenarioAi<FruP2LightRampantState>
{
    public string Name => layout.Name;
    public string Group => layout.Group;

    private const float S = 1f / 2.358f;
    private const float TowerOuterHalfRadius = 18.5f;
    private const float BoxedAt = 11f;
    private const float InTowersAt = 15.5f;

    private FruP2LightRampantState state = null!;
    private SimWorld world = null!;

    public void Run(FruP2LightRampantState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);
        ai.Move(3f, () => ByRole(role => layout.Preposition(role)), arrivalTime: 8.75f);
        if (layout.BoxesUpBeforeTowers) BoxUpThenStandInTheOuterHalfOfTowers(ai);
        else LineUpThenTakeTowers(ai);
        for (var wave = 0; wave < HammerWaves - 1; wave++)
        {
            var dropped = wave + 1;
            ai.Move(HammerSnapshotAt(wave) + 0.05f, () => ByRole(role => state.BaitsHammer(role) ? HammerSpot(role, dropped) : null), jitter: 0f,
                arrivalTime: HammerSnapshotAt(wave + 1));
        }
        ai.Move(HammerSnapshotAt(HammerWaves - 1) + 0.05f, () => ByRole(role => state.BaitsHammer(role) ? LightPartyStack(role) : null),
            arrivalTime: PowerfulLightAt);
        if (layout.BoxesUpBeforeTowers) ai.Move(19.1f, () => ByRole(role => state.BaitsHammer(role) ? null : LightPartyStack(role)), arrivalTime: 23.3f);
        else GatherNorthAndSouthThenStack(ai);
        ai.Move(PowerfulLightAt + 0.05f, () => ByRole(role => OrbSafeSpot(role, first: true)), jitter: 0f, arrivalTime: 27.1f);
        ai.Move(27.2f, () => ByRole(role => OrbSafeSpot(role, first: false)), jitter: 0f, arrivalTime: 30.1f);
        ai.Move(30.15f, () => ByRole(role => Stacks(role) == 2 ? Vector3.Zero : MiddleWait(role)), arrivalTime: 33.8f);
        ai.Move(33.85f, () => ByRole(BanishSpot), arrivalTime: 37.1f);
        ai.Move(37.15f, () => ByRole(ClockSpot), arrivalTime: 45.9f);
    }

    private void LineUpThenTakeTowers(AiManager ai)
    {
        ai.Move(9.75f, () => ByRole(role => state.BaitsHammer(role) ? HammerSpot(role, 0) : null), arrivalTime: HammerSnapshotAt(0));
        ai.Move(10.75f, () => ByRole(role => state.BaitsHammer(role) ? null : Lineup(role)), arrivalTime: 12.3f);
        ai.Move(12.3f, () => ByRole(role => state.BaitsHammer(role) ? null : Tower(state.Index(role))), jitter: 0f, arrivalTime: CursesAt);
    }

    private void BoxUpThenStandInTheOuterHalfOfTowers(AiManager ai)
    {
        ai.Move(9.75f, () => ByRole(role => state.BaitsHammer(role) ? HammerSpot(role, 0) : Box(role)), arrivalTime: BoxedAt);
        ai.Move(BoxedAt + 0.2f, () => ByRole(role => state.BaitsHammer(role) ? null : OuterHalfOfTower(role)), jitter: 0f, arrivalTime: InTowersAt);
    }

    private void GatherNorthAndSouthThenStack(AiManager ai)
    {
        ai.Move(19.1f, () => ByRole(role => state.BaitsHammer(role) ? null : GroupSpot(role)), arrivalTime: 23.3f);
        ai.Move(23.3f, () => ByRole(role => state.BaitsHammer(role) ? null : LightPartyStack(role)), arrivalTime: PowerfulLightAt);
    }

    private static float HammerSnapshotAt(int wave) => HammerAt(wave) - FruPuddles.SnapshotBeforeHit;

    private int Stacks(PartyRole role) => world.Party.Get(role)?.FindStatus(StatusId.Lightsteeped)?.Stacks ?? 0;

    private static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

    private Vector3? Lineup(PartyRole role) => state.Index(role) switch
    {
        0 => FromSim(7, 13.7f),
        1 => FromSim(16.1f, 0),
        2 => FromSim(7, -13.7f),
        3 => FromSim(-7, -13.7f),
        4 => FromSim(-16.1f, 0),
        _ => FromSim(-7, 13.7f),
    };

    private Vector3? Box(PartyRole role) => state.Index(role) switch
    {
        0 => new Vector3(4.4f, 0, -4.4f),
        1 => new Vector3(0, 0, -4.4f),
        2 => new Vector3(-4.4f, 0, -4.4f),
        3 => new Vector3(-4.4f, 0, 4.4f),
        4 => new Vector3(0, 0, 4.4f),
        _ => new Vector3(4.4f, 0, 4.4f),
    };

    private Vector3? OuterHalfOfTower(PartyRole role) => Vector3.Normalize(Tower(state.Index(role))) * TowerOuterHalfRadius;

    private Vector3? HammerSpot(PartyRole role, int dropped) => layout.HammerSpot(state, role, dropped);

    private Vector3? GroupSpot(PartyRole role) => FromSim(state.NorthGroup(role) ? 45 : -45, 0);

    private bool InTheNorthParty(PartyRole role)
        => state.BaitsHammer(role) ? layout.HammerBaiterJoinsTheNorthParty(state, role) : state.NorthGroup(role);

    private Vector3? LightPartyStack(PartyRole role) => FromSim(43, 10.8f) * (InTheNorthParty(role) ? 1 : -1);

    private Vector3? OrbSafeSpot(PartyRole role, bool first)
    {
        var wideNorth = first == state.NorthOrbsFirst;
        return InTheNorthParty(role)
            ? FromSim(wideNorth ? 36.2f : 42, wideNorth ? 26.6f : 16.7f)
            : FromSim(wideNorth ? -42 : -36.2f, wideNorth ? -16.7f : -26.6f);
    }

    private Vector3 MiddleWait(PartyRole role) => InTheNorthParty(role)
        ? state.NorthOrbsFirst ? FromSim(16.1f, 0) : FromSim(7, 12)
        : state.NorthOrbsFirst ? FromSim(-7, -12) : FromSim(-16.1f, 0);

    private Vector3? BanishSpot(PartyRole role) => state.Pairs && (int)role < 4
        ? ClockSpot(role switch
        {
            PartyRole.MainTank => PartyRole.PhysRangedDps,
            PartyRole.OffTank => PartyRole.CasterDps,
            PartyRole.RegenHealer => PartyRole.MeleeDpsA,
            _ => PartyRole.MeleeDpsB,
        })
        : ClockSpot(role);

    private static Vector3? ClockSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => FromSim(18, 0),
        PartyRole.OffTank => FromSim(0, 18),
        PartyRole.RegenHealer => FromSim(0, -18),
        PartyRole.ShieldHealer => FromSim(-18, 0),
        PartyRole.MeleeDpsA => FromSim(-12, -12),
        PartyRole.MeleeDpsB => FromSim(-12, 12),
        PartyRole.PhysRangedDps => FromSim(12, -12),
        _ => FromSim(12, 12),
    };

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
