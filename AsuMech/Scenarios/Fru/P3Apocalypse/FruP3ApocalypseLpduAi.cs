using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P3Apocalypse.FruP3ApocalypseState;

namespace AsuMech.Scenarios.Fru.P3Apocalypse;

public sealed class FruP3ApocalypseLpduAi : IScenarioAi<FruP3ApocalypseState>
{
    public string Name => "EU · LPDU";
    public string Group => "EU";

    private const int Northwest = 7;
    private const float BoxCenterRadius = 10f;
    private const float BoxHalfSize = 2.5f;
    private const float SpiritTakerFront = 6f;
    private const float SpiritTakerBack = 15.5f;
    private const float SpiritTakerHalfWidth = 4.75f;
    private const float NearSpreadRadius = 10f;
    private const float EdgeSpreadRadius = 19f;
    private const float EdgeSpreadOctants = 12.5f / 45f;
    private const float SafePathRadius = 16f;
    private const float CenterStackRadius = 4.5f;
    private const float DanceBaitRadius = 18f;

    private FruP3ApocalypseState state = null!;
    private SimWorld world = null!;
    private readonly int[] slots = new int[8];

    public void Run(FruP3ApocalypseState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        AdjustWaterGroups();
        var ai = new AiManager(world);
        if (world.Continued) ai.Move(0f, () => ByRole(BlackHaloSpot), arrivalTime: 5f);
        world.Events.FromRunStart(() => { FollowApocalypse(ai); return ai; });
    }

    private void FollowApocalypse(AiManager ai)
    {
        ai.Move(2.2f, () => ByRole(role => BoxSpot(role, adjusted: false)), arrivalTime: 12.3f);
        ai.Move(16.9f, () => ByRole(role => BoxSpot(role)), arrivalTime: 20.2f);
        ai.Move(20.2f, () => ByRole(FirstStack), arrivalTime: WaterAt(1));
        ai.Move(22.85f, () => ByRole(SpiritTakerSpread), arrivalTime: 24.8f);
        ai.Move(28f, () => ByRole(Spread), arrivalTime: WaveAt(0));
        ai.Move(36.05f, () => ByRole(role => IsOnTheEdge(role) ? OntoTheSafeSpoke(role) : SecondStack(role)));
        ai.Move(36.85f, () => ByRole(role => IsOnTheEdge(role) ? SecondStack(role) : null));
        ai.Move(41.7f, () => ByRole(role => role == PartyRole.MainTank ? Vector3.Zero : null), jitter: 0f);
        ai.Move(42f, () => ByRole(role => role == PartyRole.MainTank ? null : Vector3.Zero), arrivalTime: 44f);
        ai.Move(42.5f, () => ByRole(role => role == PartyRole.MainTank ? TankBait() : null), jitter: 0f);
        ai.Move(45.15f, () => ByRole(KnockbackStack), jitter: 0f);
        ai.Move(48.4f, () => ByRole(ReturnStack), jitter: 0f);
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
    private bool SupportGroup(PartyRole role, bool adjusted = true) => Slot(role, adjusted) < 4;
    private int SpotInGroup(PartyRole role, bool adjusted = true) => Slot(role, adjusted) % 4;
    private bool IsOnTheEdge(PartyRole role) => SpotInGroup(role) >= 2;
    private bool StandsLeftFacingTheBoss(PartyRole role, bool adjusted = true) => SpotInGroup(role, adjusted) % 2 == 0;

    private static Vector3 AtOctant(float octant, float radius)
        => new(MathF.Sin(octant * MathF.PI / 4) * radius, 0, -MathF.Cos(octant * MathF.PI / 4) * radius);

    private static Vector3 FacingTheCenter(float octant, float outward, float leftSide)
    {
        var angle = octant * MathF.PI / 4;
        var radial = new Vector3(MathF.Sin(angle), 0, -MathF.Cos(angle));
        var left = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
        return radial * outward + left * leftSide;
    }

    private static int GroupOctant(bool supports) => supports ? Northwest : Northwest - 4;

    private Vector3? BoxSpot(PartyRole role, bool adjusted = true)
        => FacingTheCenter(GroupOctant(SupportGroup(role, adjusted)),
            BoxCenterRadius + (SpotInGroup(role, adjusted) < 2 ? -BoxHalfSize : BoxHalfSize),
            StandsLeftFacingTheBoss(role, adjusted) ? BoxHalfSize : -BoxHalfSize);

    private static Vector3? BlackHaloSpot(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.OffTank ? new Vector3(0, 0, -4) : new Vector3(0, 0, 5);

    private Vector3? FirstStack(PartyRole role) => AtOctant(GroupOctant(SupportGroup(role)), BoxCenterRadius);

    private Vector3? SpiritTakerSpread(PartyRole role)
        => FacingTheCenter(GroupOctant(SupportGroup(role)),
            IsOnTheEdge(role) ? SpiritTakerBack : SpiritTakerFront,
            StandsLeftFacingTheBoss(role) ? SpiritTakerHalfWidth : -SpiritTakerHalfWidth);

    private int AgainstTheLights => state.Clockwise ? -1 : 1;

    private static bool IsRedOrPurpleWaymark(int spoke) => spoke is 5 or 6 or 7 or 0;

    private int SafeSpoke(PartyRole role)
    {
        var lastToExplode = state.Spoke(3);
        return IsRedOrPurpleWaymark(lastToExplode) == SupportGroup(role) ? lastToExplode : (lastToExplode + 4) % 8;
    }

    private Vector3? Spread(PartyRole role)
    {
        var safe = SafeSpoke(role);
        var besideSafe = safe + AgainstTheLights;
        var besideIsLeft = AgainstTheLights > 0;
        return SpotInGroup(role) switch
        {
            0 => AtOctant(besideIsLeft ? besideSafe : safe, NearSpreadRadius),
            1 => AtOctant(besideIsLeft ? safe : besideSafe, NearSpreadRadius),
            2 => AtOctant(safe + EdgeSpreadOctants, EdgeSpreadRadius),
            _ => AtOctant(safe - EdgeSpreadOctants, EdgeSpreadRadius),
        };
    }

    private Vector3? OntoTheSafeSpoke(PartyRole role) => AtOctant(SafeSpoke(role), SafePathRadius);

    private Vector3? SecondStack(PartyRole role) => AtOctant(SafeSpoke(role), CenterStackRadius);

    private Vector3 TankBait() => AtOctant(SafeSpoke(PartyRole.MainTank) + AgainstTheLights + 4, DanceBaitRadius);

    private Vector3 OraclePosition()
        => world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.OracleP3)?.Position ?? Vector3.Zero;

    private Vector3? KnockbackStack(PartyRole role)
    {
        var boss = OraclePosition();
        var inward = boss.LengthSquared() > 0.01f ? Vector3.Normalize(-boss) : Vector3.UnitZ;
        var angle = (SupportGroup(role) ? 30 : -30) * MathF.PI / 180;
        var direction = new Vector3(inward.X * MathF.Cos(angle) - inward.Z * MathF.Sin(angle), 0,
            inward.X * MathF.Sin(angle) + inward.Z * MathF.Cos(angle));
        return boss + direction * 2;
    }

    private Vector3? ReturnStack(PartyRole role)
    {
        var boss = OraclePosition();
        var inward = boss.LengthSquared() > 0.01f ? Vector3.Normalize(-boss) : Vector3.UnitZ;
        var right = new Vector3(inward.Z, 0, -inward.X);
        return boss + inward * 2 + right * (SupportGroup(role) ? -4 : 4);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
