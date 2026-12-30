using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Umad.P1Opening.UmadP1OpeningScenario;

namespace AsuMech.Scenarios.Umad.P1Opening;

public sealed class UmadP1OpeningAi(UmadP1OpeningAi.Layout layout = UmadP1OpeningAi.Layout.MerryGoRound) : IScenarioAi<UmadP1OpeningState>
{
    public enum Layout { MerryGoRound, Lpdu, Yan, Kr }

    public static UmadP1OpeningAi Lpdu => new(Layout.Lpdu);
    public static UmadP1OpeningAi Yan => new(Layout.Yan);
    public static UmadP1OpeningAi Kr => new(Layout.Kr);

    public string Name => layout switch { Layout.Lpdu => "EU · LPDU", Layout.Yan => "Yan", Layout.Kr => "KR · 09STOP", _ => "Merry-Go-Round" };
    public string Group => layout switch { Layout.Lpdu => "EU", Layout.Yan => "JP", Layout.Kr => "KR", _ => "NA" };

    private const float KnockbackDistance = 13f;
    private const float PreKnockbackReach = 19.5f;

    private static readonly PartyRole[] LaserLineOrder =
    [
        PartyRole.ShieldHealer, PartyRole.RegenHealer, PartyRole.OffTank, PartyRole.MainTank,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];
    private static readonly float[] LaserLineX = [-18f, -12.5f, -7.5f, -2.5f, 2.5f, 7.5f, 12.5f, 18f];
    private float LaserLineZ => layout == Layout.Kr ? 0f : 3f;

    private static readonly Vector2[] SpreadInQuadrant = [new(2f, 6f), new(8f, 6f), new(13.5f, 4f), new(6f, 0.8f)];
    private static readonly Vector2[] LpduSpreadInQuadrant = [new(1.5f, 6.5f), new(6.5f, 1.5f), new(11f, 8.5f), new(17.5f, 2f)];
    private static readonly Vector2[] YanSpreadInQuadrant = [new(1.8f, 9.8f), new(7.2f, 1.6f), new(11.2f, 10.4f), new(17.8f, 1.8f)];
    private static readonly Vector2[] KrDpsSpreadInQuadrant = [new(1.3f, 8.3f), new(9.7f, 1.3f), new(9.5f, 8.4f), new(18.6f, 1.3f)];
    private static readonly Vector2[] KrSupportSpreadInQuadrant = [new(1.3f, 8.3f), new(1.3f, 1.4f), new(10.2f, 1.3f), new(18.6f, 1.3f)];
    private static readonly Vector2 StackInQuadrant = new(5.5f, 3.5f);
    private static readonly Vector2 YanStackInQuadrant = new(4.5f, 5.5f);

    private static readonly Dictionary<PartyRole, Vector2> FirstRockSpots = new()
    {
        [PartyRole.MainTank] = new(7.5f, 3f), [PartyRole.OffTank] = new(-7.5f, 3f),
        [PartyRole.RegenHealer] = new(13.5f, -9f), [PartyRole.ShieldHealer] = new(-13.5f, -9f),
        [PartyRole.MeleeDpsA] = new(7.5f, 3f), [PartyRole.MeleeDpsB] = new(-7.5f, 3f),
        [PartyRole.PhysRangedDps] = new(13.5f, -9f), [PartyRole.CasterDps] = new(-13.5f, -9f),
    };
    private static readonly Dictionary<PartyRole, Vector2> SecondRockSpots = new()
    {
        [PartyRole.MainTank] = new(-8f, -1f), [PartyRole.OffTank] = new(8f, -1f),
        [PartyRole.RegenHealer] = new(-14.5f, 8.5f), [PartyRole.ShieldHealer] = new(14.5f, 8.5f),
        [PartyRole.MeleeDpsA] = new(-8f, -1f), [PartyRole.MeleeDpsB] = new(8f, -1f),
        [PartyRole.PhysRangedDps] = new(-14.5f, 8.5f), [PartyRole.CasterDps] = new(14.5f, 8.5f),
    };

    private static readonly Vector2[] YanRocksAroundTheSouthPuddle = [new(-9.3f, 3f), new(8.4f, 3f), new(-9.6f, 15.5f), new(9.5f, 15.3f)];
    private const float YanPuddleRadius = 9.7f;

    private static readonly Vector2 TankSpotNorth = new(0f, -5f);
    private static readonly Vector2 RuinBaitNorth = new(0f, -5.5f);
    private static readonly Vector2 PartySouth = new(0f, 5f);

    private UmadP1OpeningState state = null!;
    private SimWorld world = null!;

    public void Run(UmadP1OpeningState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(role => OpeningSpot(role, PartyRole.MainTank, PartyRole.OffTank)), jitter: 0f);
        ai.Move(10.6f, () => ByRole(role => OpeningSpot(role, PartyRole.OffTank, PartyRole.MainTank)), jitter: 0f);
        ai.Move(22.0f, () => ByRole(WaitOnOwnSideForTheTells), jitter: 0f);
        ai.Move(FirstMysteryMagicAt + 0.1f, () => ByRole(FirstSetSpotBeforeTheKnockback), jitter: 0f);
        ai.Move(PulseWaveAt + 1.3f, () => ByRole(FirstSetSpot), jitter: 0f);
        ai.Move(FireAt + 0.3f, () => ByRole(LaserLineSpot), jitter: 0f, arrivalTime: LaserAt - 0.4f);
        ai.Move(TowersAt + 0.1f, () => ByRole(TowerOrStepOutOfIt), jitter: 0f, arrivalTime: TowersAt + 2.6f);
        ai.Move(38.1f, () => ByRole(role => ConfettiAcrossTheMiddle(role, 0)), jitter: 0f, arrivalTime: FirstConfettiAt - 0.4f);
        ai.Move(43.05f, () => ByRole(NearestSpotClearOfIceAndThunder), jitter: 0f, arrivalTime: SecondMysteryResolveAt - 0.3f, live: true);
        ai.Move(SecondMysteryResolveAt + 0.4f, () => ByRole(role => OpeningSpot(role, PartyRole.OffTank, PartyRole.MainTank)), jitter: 0f);

        ai.Move(ThirdIceAt + 0.1f, () => ByRole(role => FirstGravityStackClearOfIce(role)), jitter: 0f, arrivalTime: GravitasAt[0] - 0.6f);
        ai.Move(GravitasAt[0] + 0.15f, () => ByRole(role => RocksSpreadGravityMiddle(role, 0)), jitter: 0f, arrivalTime: VitrophyreAt[0] - 0.4f);
        ai.Move(VitrophyreAt[0] + 0.2f, () => ByRole(GatherSouthOfTheRuinBait), jitter: 0f);
        ai.Move(WillWindUpAt[0] + 0.2f, () => ByRole(role => DodgeWill(role, 0, 4f)), jitter: 0f, arrivalTime: WillAt[0] - 0.4f);
        ai.Move(WillAt[0] + 0.2f, () => ByRole(SecondGravityStack), jitter: 0f, arrivalTime: GravitasAt[1] - 0.5f);
        ai.Move(GravitasAt[1] + 0.15f, () => ByRole(role => RocksSpreadGravityMiddle(role, 1)), jitter: 0f, arrivalTime: VitrophyreAt[1] - 0.4f);
        ai.Move(VitrophyreAt[1] + 0.2f, () => ByRole(role => DodgeWill(role, 1, 2f)), jitter: 0f, arrivalTime: WillAt[1] - 0.4f);
        if (layout == Layout.Yan)
        {
            ai.Move(WillAt[1] + 0.2f, () => ByRole(ConfettiFromTheSidesIntoThePuddles), jitter: 0f, arrivalTime: PuddlesArmAt - 0.3f);
            ai.Move(SecondConfettiAt + 1.5f, () => ByRole(SupportsNorthPuddleDpsSouthPuddle), jitter: 0f);
        }
        else if (layout is Layout.Lpdu or Layout.Kr)
        {
            ai.Move(WillAt[1] + 0.2f, () => ByRole(ConfettiOnTheCleaveSafeSide), jitter: 0f, arrivalTime: PuddlesArmAt - 0.3f);
            ai.Move(SecondConfettiAt + 1.5f, () => ByRole(SoakThePuddlesAcrossFromYourConfetti), jitter: 0f);
        }
        else
        {
            ai.Move(WillAt[1] + 0.2f, () => ByRole(ConfettiThroughThePuddles), jitter: 0f, arrivalTime: PuddlesArmAt - 0.3f);
            ai.Move(SecondConfettiAt + 1.5f, () => ByRole(SoakThePuddlesYouLandedOn), jitter: 0f);
        }
        ai.Move(UnpoppedPuddlesAt + 0.2f, () => ByRole(role => OpeningSpot(role, PartyRole.MainTank, PartyRole.OffTank)), jitter: 0f);
    }

    private static int Side(PartyRole role) => role.IsDps() ? 1 : -1;

    private static int SlotInGroup(PartyRole role) => (int)role % 4;

    private static Vector2 Cluster(Vector2 center, PartyRole role)
    {
        var angle = (int)role * MathF.PI / 4f;
        return center + new Vector2(MathF.Sin(angle), MathF.Cos(angle)) * 0.6f;
    }

    private static Vector2 OpeningSpot(PartyRole role, PartyRole tank, PartyRole otherTank)
    {
        if (role == tank) return TankSpotNorth;
        if (role == otherTank) return new Vector2(-4f, 1f);
        return Cluster(PartySouth, role);
    }

    private Vector2 WaitOnOwnSideForTheTells(PartyRole role)
        => new(Side(role) * 5f, state.IsTethered(role) ? -15f : 0f);

    private Vector2 FirstSetSpot(PartyRole role)
    {
        var side = Side(role);
        var north = state.FirstIce.RealNwSe ? -side : side;
        var unit = new Vector2(side, north);
        if (state.FireIsStack) return (layout == Layout.Yan ? YanStackInQuadrant : StackInQuadrant) * unit + Cluster(Vector2.Zero, role) * 0.5f;
        var spread = layout switch { Layout.Lpdu => LpduSpreadInQuadrant, Layout.Yan => YanSpreadInQuadrant,
            Layout.Kr => role.IsDps() ? KrDpsSpreadInQuadrant : KrSupportSpreadInQuadrant, _ => SpreadInQuadrant };
        return spread[SlotInGroup(role)] * unit;
    }

    private Vector2 FirstSetSpotBeforeTheKnockback(PartyRole role)
    {
        var final = FirstSetSpot(role);
        if (!state.IsTethered(role)) return final;
        var source = new Vector2(PulseWaveSource.X, PulseWaveSource.Z);
        var spot = final - Vector2.Normalize(final - source) * KnockbackDistance;
        return spot.Length() > PreKnockbackReach ? Vector2.Normalize(spot) * PreKnockbackReach : spot;
    }

    private Vector2 LaserLineSpot(PartyRole role)
        => new(LaserLineX[Array.IndexOf(LaserLineOrder, role)], LaserLineZ);

    private Vector2 TowerOrStepOutOfIt(PartyRole role)
    {
        var line = LaserLineSpot(role);
        if (state.IsLasered(role)) return line - new Vector2(0f, 6.5f);
        var towers = LaserLineOrder.Where(state.IsLasered).Select(LaserLineSpot).ToList();
        var soakers = LaserLineOrder.Where(r => !state.IsLasered(r)).ToList();
        return towers[soakers.IndexOf(role)];
    }

    private Vector2 ConfettiAcrossTheMiddle(PartyRole role, int wave)
    {
        var (support, dps) = state.Confetti[wave];
        var side = Side(role);
        if (role == support || role == dps) return new Vector2(side * 8.5f, 0f);
        return new Vector2(side * 6f, (SlotInGroup(role) - 1.5f) * 0.5f);
    }

    private Vector2 NearestSpotClearOfIceAndThunder(PartyRole role)
    {
        var from = world.Party.Get(role) is { } member ? new Vector2(member.Position.X, member.Position.Z) : Vector2.Zero;
        var best = from;
        var bestDistance = float.MaxValue;
        for (var x = -16f; x <= 16f; x += 0.5f)
            for (var z = -16f; z <= 16f; z += 0.5f)
            {
                var spot = new Vector2(x, z);
                if (spot.Length() is > 16.5f or < 3f) continue;
                if (InIce(state.SecondIce, spot, 0.2f) || InThunder(state, spot, 1.5f)) continue;
                var distance = Vector2.Distance(spot, from);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = spot;
            }
        return best;
    }

    private float NorthStackX => state.ThirdIce.RealNwSe ? 1f : -1f;

    private Vector2 QuadStackNorthClearOfIce(PartyRole role) => Cluster(new Vector2(NorthStackX, -12f), role);

    private Vector2 YanSouthPuddle => new(-NorthStackX, YanPuddleRadius);
    private static readonly Vector2 YanNorthPuddle = new(0f, -YanPuddleRadius);

    private Vector2 FirstGravityStackClearOfIce(PartyRole role)
        => layout == Layout.Yan ? Cluster(YanSouthPuddle, role) : QuadStackNorthClearOfIce(role);

    private Vector2 SecondGravityStack(PartyRole role)
        => Cluster(layout == Layout.Yan ? YanNorthPuddle : new Vector2(0f, 12f), role);

    private Vector2 RocksAroundThePuddleGravityMiddle(PartyRole role, int round)
    {
        if (state.TakesGravitas(role, round)) return Cluster(new Vector2(0f, round == 0 ? 1f : -1f), role);
        return YanRocksAroundTheSouthPuddle[SlotInGroup(role)] * new Vector2(1f, round == 0 ? 1f : -1f);
    }

    private Vector2 RocksSpreadGravityMiddle(PartyRole role, int round)
    {
        if (round == 0 && role == PartyRole.OffTank) return RuinBaitNorth;
        if (layout == Layout.Yan) return RocksAroundThePuddleGravityMiddle(role, round);
        if (!state.TakesGravitas(role, round)) return RockSpot(role, round);
        return Cluster(new Vector2(0f, round == 0 ? 3.5f : 3f), role);
    }

    private static Vector2 RockSpot(PartyRole role, int round)
        => (round == 0 ? FirstRockSpots : SecondRockSpots)[role];

    private static Vector2 GatherSouthOfTheRuinBait(PartyRole role)
        => role == PartyRole.OffTank ? RuinBaitNorth : Cluster(new Vector2(0f, 4f), role);

    private Vector2 DodgeWill(PartyRole role, int round, float z)
    {
        var away = state.WillEast[round] ? -1f : 1f;
        if (round == 0 && role == PartyRole.OffTank) return new Vector2(away * 4f, RuinBaitNorth.Y);
        return Cluster(new Vector2(away * 6f, z), role);
    }

    private Vector2 ConfettiThroughThePuddles(PartyRole role)
    {
        var (support, dps) = state.Confetti[1];
        if (role == support) return new Vector2(0f, -6f);
        if (role == dps) return new Vector2(NorthStackX, 6f);
        var inColumn = SlotInGroup(role) * 0.4f;
        return role.IsDps() ? new Vector2(NorthStackX, 2.6f + inColumn) : new Vector2(0f, -2.6f - inColumn);
    }

    private Vector2 ConfettiFromTheSidesIntoThePuddles(PartyRole role)
    {
        var (support, dps) = state.Confetti[1];
        var holder = new Vector2(Side(role) * 4.7f, 0f);
        if (role == support || role == dps) return holder;
        var towardThePuddle = Vector2.Normalize((role.IsDps() ? YanSouthPuddle : YanNorthPuddle) - holder);
        return holder + towardThePuddle * (3.3f + SlotInGroup(role) * 0.3f);
    }

    private Vector2 SupportsNorthPuddleDpsSouthPuddle(PartyRole role)
        => Cluster(role.IsDps() ? YanSouthPuddle : YanNorthPuddle, role);

    private Vector2 SoakThePuddlesYouLandedOn(PartyRole role)
        => role.IsDps() ? Cluster(new Vector2(NorthStackX, -10.5f), role) : Cluster(new Vector2(0f, 10.5f), role);

    private static readonly Vector2 SupportConfettiBesideTheBoss = new(5.4f, -6f);
    private static readonly Vector2 SupportsOnTheHitbox = new(3.5f, -3.6f);
    private static readonly Vector2 DpsConfettiBesideTheBoss = new(5.2f, 5.8f);
    private static readonly Vector2 DpsOnTheHitbox = new(3.5f, 3.3f);

    private Vector2 ConfettiOnTheCleaveSafeSide(PartyRole role)
    {
        var (support, dps) = state.Confetti[1];
        var safe = new Vector2(state.WillEast[1] ? -1f : 1f, 1f);
        if (role == support) return SupportConfettiBesideTheBoss * safe;
        if (role == dps) return DpsConfettiBesideTheBoss * safe;
        var stack = (role.IsDps() ? DpsOnTheHitbox : SupportsOnTheHitbox) * safe;
        return stack + new Vector2(0f, (SlotInGroup(role) - 1.5f) * 0.4f);
    }

    private Vector2 SoakThePuddlesAcrossFromYourConfetti(PartyRole role)
    {
        var (support, dps) = state.Confetti[1];
        var south = role == dps || (!role.IsDps() && role != support);
        return south ? Cluster(new Vector2(0f, 10.5f), role) : Cluster(new Vector2(NorthStackX, -10.5f), role);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(r => (Vector2?)at(r)).ToArray()).NaturalOrder();
}
