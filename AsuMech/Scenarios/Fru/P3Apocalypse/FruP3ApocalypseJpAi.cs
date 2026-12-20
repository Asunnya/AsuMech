using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P3Apocalypse.FruP3ApocalypseState;

namespace AsuMech.Scenarios.Fru.P3Apocalypse;

public sealed class FruP3ApocalypseJpAi(FruP3ApocalypseJpAi.Layout layout) : IScenarioAi<FruP3ApocalypseState>
{
    public string Name => layout.Name;
    public string Group => layout.Group;

    public FruP3ApocalypseJpAi() : this(Layout.Mana) { }
    public static FruP3ApocalypseJpAi Lpdu => new(Layout.Lpdu);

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
        SwapHigherPriorityDuplicates();
        var ai = new AiManager(world);
        if (world.Continued) ai.Move(0f, () => ByRole(BlackHaloSpot), arrivalTime: 5f);
        world.Events.FromRunStart(() => { FollowApocalypse(ai); return ai; });
    }

    private void FollowApocalypse(AiManager ai)
    {
        ai.Move(2.2f, () => ByRole(role => BoxSpot(role, afterSwaps: false)), arrivalTime: 12.3f);
        ai.Move(16.9f, () => ByRole(role => BoxSpot(role, afterSwaps: true)), arrivalTime: 20.2f);
        ai.Move(20.2f, () => ByRole(FirstWaterStack), arrivalTime: WaterAt(1));
        ai.Move(22.85f, () => ByRole(SpiritTakerSpread), arrivalTime: 24.8f);
        ai.Move(28f, () => ByRole(ApocalypseSpread), arrivalTime: WaveAt(0));
        ai.Move(36.05f, () => ByRole(role => IsOnTheEdge(role) ? OntoTheSafeSpoke(role) : CenterStack(role)));
        ai.Move(36.85f, () => ByRole(role => IsOnTheEdge(role) ? CenterStack(role) : null));
        if (layout.BaitsDarkestDanceAcrossTheCenter)
            ai.Move(41.7f, () => ByRole(role => role == layout.DarkestDanceTank ? Vector3.Zero : null), jitter: 0f);
        else
            ai.Move(41.7f, () => ByRole(role => role == layout.DarkestDanceTank ? DarkestDanceBait() : null));
        ai.Move(42f, () => ByRole(role => role == layout.DarkestDanceTank ? null : Vector3.Zero), arrivalTime: 44f);
        if (layout.BaitsDarkestDanceAcrossTheCenter)
            ai.Move(42.5f, () => ByRole(role => role == layout.DarkestDanceTank ? DarkestDanceBait() : null), jitter: 0f);
        ai.Move(45.15f, () => ByRole(KnockbackStack), jitter: 0f);
        ai.Move(48.4f, () => ByRole(ReturnStack), jitter: 0f);
    }

    private void SwapHigherPriorityDuplicates()
    {
        for (var i = 0; i < slots.Length; i++) slots[i] = i;
        var supports = HigherPriorityDuplicates(0);
        var dps = HigherPriorityDuplicates(4);
        for (var i = 0; i < supports.Length; i++)
            (slots[supports[i]], slots[dps[i]]) = (slots[dps[i]], slots[supports[i]]);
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

    private static Vector3? BlackHaloSpot(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.OffTank ? new Vector3(0, 0, -4) : new Vector3(0, 0, 5);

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

    private Vector3 OraclePosition()
        => world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.OracleP3)?.Position ?? Vector3.Zero;

    private Vector3? KnockbackStack(PartyRole role)
    {
        var boss = OraclePosition();
        var inward = boss.LengthSquared() > 0.01f ? Vector3.Normalize(-boss) : Vector3.UnitZ;
        var angle = (InTankHealerGroup(role) ? 30 : -30) * MathF.PI / 180;
        var direction = new Vector3(inward.X * MathF.Cos(angle) - inward.Z * MathF.Sin(angle), 0,
            inward.X * MathF.Sin(angle) + inward.Z * MathF.Cos(angle));
        return boss + direction * 2;
    }

    private Vector3? ReturnStack(PartyRole role)
    {
        var boss = OraclePosition();
        var inward = boss.LengthSquared() > 0.01f ? Vector3.Normalize(-boss) : Vector3.UnitZ;
        var right = new Vector3(inward.Z, 0, -inward.X);
        return boss + inward * 2 + right * (InTankHealerGroup(role) ? -4 : 4);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

    public sealed record Layout(
        string Name,
        string Group,
        float SupportBoxOctant,
        float BoxCenterRadius,
        float BoxHalfSize,
        PartyRole[]? ZOrder,
        Func<FruP3ApocalypseState, bool, int> SafeSpoke,
        PartyRole DarkestDanceTank,
        bool BaitsDarkestDanceAcrossTheCenter)
    {
        public static readonly Layout Mana = new("JP · Mana", "JP",
            SupportBoxOctant: 7.5f, BoxCenterRadius: 11f, BoxHalfSize: 2.25f,
            ZOrder:
            [
                PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.MainTank, PartyRole.OffTank,
                PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.ShieldHealer,
            ],
            SafeSpoke: OneSpokeAgainstTheFirstLights,
            DarkestDanceTank: PartyRole.OffTank, BaitsDarkestDanceAcrossTheCenter: false);

        public static readonly Layout Lpdu = new("EU · LPDU", "EU",
            SupportBoxOctant: 7f, BoxCenterRadius: 10f, BoxHalfSize: 2.5f,
            ZOrder: null,
            SafeSpoke: LastToExplodeOnTheGroupsWaymarkColors,
            DarkestDanceTank: PartyRole.MainTank, BaitsDarkestDanceAcrossTheCenter: true);

        public static int AgainstTheLights(FruP3ApocalypseState state) => state.Clockwise ? -1 : 1;

        public static int OneSpokeAgainstTheFirstLights(FruP3ApocalypseState state, bool supports)
        {
            var supportLight = state.Rotation <= 1 ? state.Rotation : state.Rotation + 4;
            return supportLight + AgainstTheLights(state) + (supports ? 0 : 4);
        }

        public static int LastToExplodeOnTheGroupsWaymarkColors(FruP3ApocalypseState state, bool supports)
        {
            var lastToExplode = state.Spoke(3);
            return IsRedOrPurpleWaymark(lastToExplode) == supports ? lastToExplode : (lastToExplode + 4) % 8;
        }

        private static bool IsRedOrPurpleWaymark(int spoke) => spoke is 5 or 6 or 7 or 0;
    }
}
