using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P2LightRampant.FruP2LightRampantState;

namespace AsuMech.Scenarios.Fru.P2LightRampant;

public sealed class FruP2LightRampantLpduAi : IScenarioAi<FruP2LightRampantState>
{
    public string Name => "EU · LPDU";
    public string Group => "EU";

    private const float S = 1f / 2.358f;
    private const float TowerOuterHalfRadius = 18.5f;
    private const float BoxedAt = 11f;
    private const float InTowersAt = 15.5f;
    private const float DegreesBetweenPuddles = 36f;
    private static readonly float[] PuddleRadii = [8f, 9f, 11f, 13f, 15f];

    private FruP2LightRampantState state = null!;
    private SimWorld world = null!;

    public void Run(FruP2LightRampantState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);
        ai.Move(3f, () => ByRole(CurvedLinesAroundTheHitbox), arrivalTime: 8.75f);
        ai.Move(9.75f, () => ByRole(role => state.BaitsHammer(role) ? PuddleSpot(role, 0) : Box(role)), arrivalTime: BoxedAt);
        ai.Move(BoxedAt + 0.2f, () => ByRole(role => state.BaitsHammer(role) ? null : OuterHalfOfTower(role)), jitter: 0f, arrivalTime: InTowersAt);
        for (var wave = 0; wave < HammerWaves - 1; wave++)
        {
            var dropped = wave + 1;
            ai.Move(HammerSnapshotAt(wave) + 0.05f, () => ByRole(role => state.BaitsHammer(role) ? PuddleSpot(role, dropped) : null), jitter: 0f,
                arrivalTime: HammerSnapshotAt(wave + 1));
        }
        ai.Move(HammerSnapshotAt(HammerWaves - 1) + 0.05f, () => ByRole(role => state.BaitsHammer(role) ? LightPartyStack(role) : null),
            arrivalTime: PowerfulLightAt);
        ai.Move(19.1f, () => ByRole(role => state.BaitsHammer(role) ? null : LightPartyStack(role)), arrivalTime: 23.3f);
        ai.Move(PowerfulLightAt + 0.05f, () => ByRole(role => OrbSafeSpot(role, first: true)), jitter: 0f, arrivalTime: 27.1f);
        ai.Move(27.2f, () => ByRole(role => OrbSafeSpot(role, first: false)), jitter: 0f, arrivalTime: 30.1f);
        ai.Move(30.15f, () => ByRole(role => Stacks(role) == 2 ? Vector3.Zero : MiddleWait(role)), arrivalTime: 33.8f);
        ai.Move(33.85f, () => ByRole(BanishSpot), arrivalTime: 37.1f);
        ai.Move(37.15f, () => ByRole(ClockSpot), arrivalTime: 45.9f);
    }

    private static float HammerSnapshotAt(int wave) => HammerAt(wave) - FruPuddles.SnapshotBeforeHit;

    private int Stacks(PartyRole role) => world.Party.Get(role)?.FindStatus(StatusId.Lightsteeped)?.Stacks ?? 0;

    private static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

    private static Vector3 Bearing(float degreesClockwiseFromNorth, float radius)
    {
        var a = degreesClockwiseFromNorth * MathF.PI / 180f;
        return new Vector3(MathF.Sin(a), 0, -MathF.Cos(a)) * radius;
    }

    private static Vector3? CurvedLinesAroundTheHitbox(PartyRole role) => role switch
    {
        PartyRole.RegenHealer => new Vector3(-6f, 0, -2.8f),
        PartyRole.ShieldHealer => new Vector3(-2.2f, 0, -5.4f),
        PartyRole.MainTank => new Vector3(2.2f, 0, -5.4f),
        PartyRole.OffTank => new Vector3(6f, 0, -2.8f),
        PartyRole.MeleeDpsB => new Vector3(6f, 0, 2.8f),
        PartyRole.MeleeDpsA => new Vector3(2.2f, 0, 5.4f),
        PartyRole.CasterDps => new Vector3(-2.2f, 0, 5.4f),
        _ => new Vector3(-6f, 0, 2.8f),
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

    private static int LeftToRightInOwnLine(PartyRole role) => role switch
    {
        PartyRole.RegenHealer or PartyRole.PhysRangedDps => 0,
        PartyRole.ShieldHealer or PartyRole.CasterDps => 1,
        PartyRole.MainTank or PartyRole.MeleeDpsA => 2,
        _ => 3,
    };

    private bool BaitsStartingNorth(PartyRole role)
    {
        var other = state.HammerBaiters.First(r => r != role);
        return role.IsDps() != other.IsDps() ? !role.IsDps() : LeftToRightInOwnLine(role) < LeftToRightInOwnLine(other);
    }

    private Vector3? PuddleSpot(PartyRole role, int dropped)
        => Bearing((BaitsStartingNorth(role) ? 0 : 180) + DegreesBetweenPuddles * dropped, PuddleRadii[dropped]);

    private bool StacksNorthNortheast(PartyRole role)
        => state.BaitsHammer(role) ? !BaitsStartingNorth(role) : state.NorthGroup(role);

    private Vector3? LightPartyStack(PartyRole role) => FromSim(43, 10.8f) * (StacksNorthNortheast(role) ? 1 : -1);

    private Vector3? OrbSafeSpot(PartyRole role, bool first)
    {
        var wideNorth = first == state.NorthOrbsFirst;
        return StacksNorthNortheast(role)
            ? FromSim(wideNorth ? 36.2f : 42, wideNorth ? 26.6f : 16.7f)
            : FromSim(wideNorth ? -42 : -36.2f, wideNorth ? -16.7f : -26.6f);
    }

    private Vector3 MiddleWait(PartyRole role) => StacksNorthNortheast(role)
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
