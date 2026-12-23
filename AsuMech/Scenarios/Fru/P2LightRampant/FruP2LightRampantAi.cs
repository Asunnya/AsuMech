using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P2LightRampant.FruP2LightRampantState;

namespace AsuMech.Scenarios.Fru.P2LightRampant;

public sealed class FruP2LightRampantAi(FruP2LightRampantAi.Layout layout) : IScenarioAi<FruP2LightRampantState>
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
        ai.Move(3f, () => ByRole(role => state.PreFormation ? layout.EarlyFormation(role) : layout.Preposition(role)), arrivalTime: state.PreFormation ? null : 8.75f);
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

    public sealed record Layout(
        string Name,
        string Group,
        Func<PartyRole, Vector3> Preposition,
        Func<PartyRole, Vector3> EarlyFormation,
        bool BoxesUpBeforeTowers,
        Func<FruP2LightRampantState, PartyRole, int, Vector3> HammerSpot,
        Func<FruP2LightRampantState, PartyRole, bool> HammerBaiterJoinsTheNorthParty)
    {
        private const float S = 1f / 2.358f;
        private const float CongaRadius = 8f;
        private const float DegreesBetweenPuddles = 36f;
        private static readonly float[] PuddleRadii = [8f, 9f, 11f, 13f, 15f];

        public static Layout Conga { get; } = new("NA · Conga", "NA",
            CongaRing,
            CongaRing,
            BoxesUpBeforeTowers: false,
            WestThenNorthMirroredForTheSecondBaiter,
            (state, role) => state.NorthGroup(role));

        public static Layout Lpdu { get; } = new("EU · LPDU", "EU",
            role => role switch
            {
                PartyRole.RegenHealer => new Vector3(-6f, 0, -2.8f),
                PartyRole.ShieldHealer => new Vector3(-2.2f, 0, -5.4f),
                PartyRole.MainTank => new Vector3(2.2f, 0, -5.4f),
                PartyRole.OffTank => new Vector3(6f, 0, -2.8f),
                PartyRole.MeleeDpsB => new Vector3(6f, 0, 2.8f),
                PartyRole.MeleeDpsA => new Vector3(2.2f, 0, 5.4f),
                PartyRole.CasterDps => new Vector3(-2.2f, 0, 5.4f),
                _ => new Vector3(-6f, 0, 2.8f),
            },
            SupportsNorthAndDpsSouthOnAWideArc,
            BoxesUpBeforeTowers: true,
            (state, role, dropped) => Bearing((LpduBaitsStartingNorth(state, role) ? 0 : 180) + DegreesBetweenPuddles * dropped, PuddleRadii[dropped]),
            (state, role) => !LpduBaitsStartingNorth(state, role));

        public static bool LpduBaitsStartingNorth(FruP2LightRampantState state, PartyRole role)
        {
            var other = state.HammerBaiters.First(r => r != role);
            return role.IsDps() != other.IsDps() ? !role.IsDps() : LeftToRightInOwnLine(role) < LeftToRightInOwnLine(other);
        }

        private static int LeftToRightInOwnLine(PartyRole role) => role switch
        {
            PartyRole.RegenHealer or PartyRole.PhysRangedDps => 0,
            PartyRole.ShieldHealer or PartyRole.CasterDps => 1,
            PartyRole.MainTank or PartyRole.MeleeDpsA => 2,
            _ => 3,
        };

        private static Vector3 Bearing(float degreesClockwiseFromNorth, float radius)
        {
            var a = degreesClockwiseFromNorth * MathF.PI / 180f;
            return new Vector3(MathF.Sin(a), 0, -MathF.Cos(a)) * radius;
        }

        private static Vector3 SupportsNorthAndDpsSouthOnAWideArc(PartyRole role) => role switch
        {
            PartyRole.RegenHealer => new Vector3(-6.4f, 0, -6.4f),
            PartyRole.ShieldHealer => new Vector3(-2.5f, 0, -8.6f),
            PartyRole.MainTank => new Vector3(2.5f, 0, -8.6f),
            PartyRole.OffTank => new Vector3(6.4f, 0, -6.4f),
            PartyRole.MeleeDpsB => new Vector3(6.4f, 0, 6.4f),
            PartyRole.MeleeDpsA => new Vector3(2.5f, 0, 8.6f),
            PartyRole.CasterDps => new Vector3(-2.5f, 0, 8.6f),
            _ => new Vector3(-6.4f, 0, 6.4f),
        };

        private static Vector3 CongaRing(PartyRole role) => OnTheCongaRing(role switch
        {
            PartyRole.RegenHealer => 0,
            PartyRole.ShieldHealer => 1,
            PartyRole.MainTank => 2,
            PartyRole.OffTank => 3,
            PartyRole.MeleeDpsB => 4,
            PartyRole.MeleeDpsA => 5,
            PartyRole.CasterDps => 6,
            _ => 7,
        });

        private static Vector3 OnTheCongaRing(int clockwiseFromWestNorthwest)
        {
            var bearing = (-67.5f + 45f * clockwiseFromWestNorthwest) * MathF.PI / 180f;
            return new Vector3(MathF.Sin(bearing), 0, -MathF.Cos(bearing)) * CongaRadius;
        }

        private static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

        private static Vector3 WestThenNorthMirroredForTheSecondBaiter(FruP2LightRampantState state, PartyRole role, int dropped)
        {
            var spot = dropped switch
            {
                0 => FromSim(0, -45),
                1 => FromSim(0, -30),
                2 => FromSim(0, -15),
                3 => FromSim(15, -15),
                _ => FromSim(30, -15),
            };
            return state.Index(role) == 6 ? spot : -spot;
        }
    }
}
