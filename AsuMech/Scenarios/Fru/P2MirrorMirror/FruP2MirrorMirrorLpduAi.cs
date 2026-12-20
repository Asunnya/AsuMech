using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.P2MirrorMirror.FruP2MirrorMirrorState;

namespace AsuMech.Scenarios.Fru.P2MirrorMirror;

public sealed class FruP2MirrorMirrorLpduAi : IScenarioAi<FruP2MirrorMirrorState>
{
    public string Name => "EU · LPDU";
    public string Group => "EU";

    private const float BaitDistance = 2.2f;
    private static readonly Vector3 RayStackSpot = new(0, 0, -4);

    private FruP2MirrorMirrorState state = null!;
    private SimWorld world = null!;

    public void Run(FruP2MirrorMirrorState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);
        ai.Move(3f, () => ByRole(_ => RayStack()), arrivalTime: 6f);
        ai.Move(5.6f, () => ByRole(_ => RayStack()), arrivalTime: 6.9f);
        ai.Move(19f, () => ByRole(KickBait), jitter: 0f, arrivalTime: 24.5f);
        ai.Move(32.3f, () => ByRole(RedMirrorBait), jitter: 0f, arrivalTime: 38f);
        ai.Move(42.3f, () => ByRole(BanishSpot), arrivalTime: 46.2f);
    }

    private static bool FollowsTheBoss(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    private Vector3 RayStack()
        => world.Party.Get(state.RayTarget) is { } target && ReferenceEquals(target, world.Party.Player) ? target.Position : RayStackSpot;

    private Vector3? KickBait(PartyRole role) => FollowsTheBoss(role)
        ? Around(state.BossSpot, Vector3.Normalize(state.BossSpot), role switch
        {
            PartyRole.MainTank => -35,
            PartyRole.OffTank => 35,
            PartyRole.MeleeDpsA => -100,
            _ => 100,
        })
        : Around(state.Blue, -Vector3.Normalize(state.Blue), role switch
        {
            PartyRole.PhysRangedDps => -78,
            PartyRole.RegenHealer => -45,
            PartyRole.ShieldHealer => 45,
            _ => 78,
        });

    private int MeleeRed()
    {
        var boss = (state.BlueOctant + 4) % 8;
        return state.RedOctants.OrderBy(r => OctantGap(r, boss)).ThenBy(r => (r - boss + 8) % 8).First();
    }

    private int RangedRed() => state.RedOctants.First(r => r != MeleeRed());

    private static int OctantGap(int a, int b) => Math.Min((a - b + 8) % 8, (b - a + 8) % 8);

    private Vector3? RedMirrorBait(PartyRole role)
    {
        var mine = FollowsTheBoss(role) ? MeleeRed() : RangedRed();
        var other = FollowsTheBoss(role) ? RangedRed() : MeleeRed();
        var red = Point(mine, MirrorRadius);
        var inward = -Vector3.Normalize(red);
        var towardsTheOtherRed = Vector3.Dot(Point(other, MirrorRadius) - red, Right(inward)) > 0 ? 1 : -1;
        return Around(red, inward, FollowsTheBoss(role)
            ? MeleeDegreesFromInward(role, towardsTheOtherRed)
            : RangedDegreesFromInward(role, meleeOnGroupTwoSide: towardsTheOtherRed > 0));
    }

    private static float MeleeDegreesFromInward(PartyRole role, int towardsRanged) => role switch
    {
        PartyRole.MainTank => towardsRanged * 80,
        PartyRole.MeleeDpsA => 0,
        PartyRole.MeleeDpsB => -towardsRanged * 45,
        _ => -towardsRanged * 85,
    };

    private static float RangedDegreesFromInward(PartyRole role, bool meleeOnGroupTwoSide) => role switch
    {
        PartyRole.PhysRangedDps => -85,
        PartyRole.CasterDps => 85,
        PartyRole.RegenHealer => meleeOnGroupTwoSide ? -50 : 0,
        _ => meleeOnGroupTwoSide ? 0 : 50,
    };

    private static Vector3 Right(Vector3 facing) => new(-facing.Z, 0, facing.X);

    private static Vector3 Around(Vector3 source, Vector3 facing, float degrees)
    {
        var a = degrees * MathF.PI / 180f;
        return source + BaitDistance * (MathF.Cos(a) * facing + MathF.Sin(a) * Right(facing));
    }

    private Vector3 BetweenTheReds(float outward, float towardsMelee)
    {
        var melee = Point(MeleeRed(), 1);
        var ranged = Point(RangedRed(), 1);
        return outward * Vector3.Normalize(melee + ranged) + towardsMelee * Vector3.Normalize(melee - ranged);
    }

    private Vector3? BanishSpot(PartyRole role) => state.Pairs ? PairSpot(role) : SpreadSpot(role);

    private Vector3 SpreadSpot(PartyRole role) => role switch
    {
        PartyRole.OffTank => BetweenTheReds(7.7f, 15.8f),
        PartyRole.MainTank => BetweenTheReds(12.7f, 9.1f),
        PartyRole.MeleeDpsB => BetweenTheReds(2f, 11.6f),
        PartyRole.MeleeDpsA => BetweenTheReds(6.3f, 5.1f),
        PartyRole.ShieldHealer => BetweenTheReds(4f, -2.7f),
        PartyRole.CasterDps => BetweenTheReds(16.1f, -4.6f),
        PartyRole.RegenHealer => BetweenTheReds(0.8f, -11f),
        _ => BetweenTheReds(7.2f, -17.8f),
    };

    private Vector3 PairSpot(PartyRole role) => role switch
    {
        PartyRole.OffTank or PartyRole.MeleeDpsA => BetweenTheReds(4.8f, 13.7f),
        PartyRole.MainTank or PartyRole.MeleeDpsB => BetweenTheReds(9.1f, 6.3f),
        PartyRole.ShieldHealer or PartyRole.CasterDps => BetweenTheReds(14.8f, -2.8f),
        _ => BetweenTheReds(1.9f, -6.6f),
    };

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
