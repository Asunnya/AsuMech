using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.P2MirrorMirror.FruP2MirrorMirrorState;

namespace AsuMech.Scenarios.Fru.P2MirrorMirror;

public sealed class FruP2MirrorMirrorAi(FruP2MirrorMirrorAi.Layout layout) : IScenarioAi<FruP2MirrorMirrorState>
{
    public string Name => layout.Name;
    public string Group => layout.Group;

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

    private static bool BaitsWithBoss(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    private Vector3 RayStack()
        => world.Party.Get(state.RayTarget) is { } target && !world.Party.IsBotDriven(target) ? target.Position : RayStackSpot;

    private Vector3? KickBait(PartyRole role) => BaitsWithBoss(role)
        ? Around(state.BossSpot, Vector3.Normalize(state.BossSpot), role switch
        {
            PartyRole.MainTank => -35,
            PartyRole.OffTank => 35,
            PartyRole.MeleeDpsA => -100,
            _ => 100,
        })
        : Around(state.Blue, -Vector3.Normalize(state.Blue), layout.BlueMirrorKickBaitDegrees(role));

    private int RangedRed()
    {
        var reds = state.RedOctants;
        return reds.OrderBy(r => OctantGap(r, state.BlueOctant)).ThenBy(r => (r - state.BlueOctant + 8) % 8).First();
    }

    private int MeleeRed() => state.RedOctants.First(r => r != RangedRed());

    private static int OctantGap(int a, int b) => Math.Min((a - b + 8) % 8, (b - a + 8) % 8);

    private Vector3? RedMirrorBait(PartyRole role)
    {
        var mine = BaitsWithBoss(role) ? MeleeRed() : RangedRed();
        var other = BaitsWithBoss(role) ? RangedRed() : MeleeRed();
        var red = Point(mine, MirrorRadius);
        var inward = -Vector3.Normalize(red);
        var towardsTheOtherRed = Vector3.Dot(Point(other, MirrorRadius) - red, Right(inward)) > 0 ? 1 : -1;
        return Around(red, inward, layout.RedMirrorBaitDegrees(role, towardsTheOtherRed));
    }

    private static Vector3 Right(Vector3 facing) => new(-facing.Z, 0, facing.X);

    private static Vector3 Around(Vector3 source, Vector3 facing, float degrees)
    {
        var a = degrees * MathF.PI / 180f;
        return source + BaitDistance * (MathF.Cos(a) * facing + MathF.Sin(a) * Right(facing));
    }

    private Vector3? BanishSpot(PartyRole role)
        => layout.BanishSpot(role, state.Pairs, Point(MeleeRed(), 1), Point(RangedRed(), 1));

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

    public delegate Vector3 FruP2MirrorMirrorBanishSpot(PartyRole role, bool pairs, Vector3 meleeRed, Vector3 rangedRed);

    public sealed record Layout(
        string Name,
        string Group,
        Func<PartyRole, float> BlueMirrorKickBaitDegrees,
        Func<PartyRole, int, float> RedMirrorBaitDegrees,
        FruP2MirrorMirrorBanishSpot BanishSpot)
    {
        public static Layout LesBin { get; } = new("NA · LesBin", "NA",
            role => role switch
            {
                PartyRole.RegenHealer => 78,
                PartyRole.ShieldHealer => -78,
                PartyRole.PhysRangedDps => 45,
                _ => -45,
            },
            MiddlePairShiftedAwayFromTheOtherRed,
            GroupsKeepTheirSideBetweenTheReds);

        public static Layout Lpdu { get; } = new("EU · LPDU", "EU",
            role => role switch
            {
                PartyRole.PhysRangedDps => -78,
                PartyRole.RegenHealer => -45,
                PartyRole.ShieldHealer => 45,
                _ => 78,
            },
            (role, towardsTheOtherRed) => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB
                ? MeleeFanTowardsTheRanged(role, towardsTheOtherRed)
                : RangedFanAwayFromTheMelee(role, meleeOnGroupTwoSide: towardsTheOtherRed > 0),
            (role, pairs, meleeRed, rangedRed) => pairs ? PairBetweenTheReds(role, meleeRed, rangedRed) : SpreadBetweenTheReds(role, meleeRed, rangedRed));

        private static float MiddlePairShiftedAwayFromTheOtherRed(PartyRole role, int towardsTheOtherRed)
        {
            var leftToRightFacingOut = role switch
            {
                PartyRole.MainTank or PartyRole.RegenHealer => 0,
                PartyRole.MeleeDpsA or PartyRole.PhysRangedDps => 1,
                PartyRole.MeleeDpsB or PartyRole.CasterDps => 2,
                _ => 3,
            };
            float[] degrees = towardsTheOtherRed > 0 ? [75, 0, -40, -75] : [75, 40, 0, -75];
            return degrees[leftToRightFacingOut];
        }

        private static Vector3 GroupsKeepTheirSideBetweenTheReds(PartyRole role, bool pairs, Vector3 meleeRed, Vector3 rangedRed)
        {
            var nextToTheOtherGroup = SeatNextToTheOtherGroup(role, meleeRed, rangedRed);
            var (outward, towardsOwnRed) = (pairs, nextToTheOtherGroup, TakesTheOuterSpread(role)) switch
            {
                (true, true, _) => (13f, 5.5f),
                (true, false, _) => (6.5f, 12f),
                (false, true, true) => (15.5f, 9.4f),
                (false, true, false) => (9f, 3.9f),
                (false, false, true) => (9.5f, 15.7f),
                (false, false, false) => (3f, 9.8f),
            };
            var towardsMelee = BaitsWithBoss(role) ? towardsOwnRed : -towardsOwnRed;
            return outward * Vector3.Normalize(meleeRed + rangedRed) + towardsMelee * Vector3.Normalize(meleeRed - rangedRed);
        }

        private static bool TakesTheOuterSpread(PartyRole role)
            => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.PhysRangedDps or PartyRole.CasterDps;

        private static bool SeatNextToTheOtherGroup(PartyRole role, Vector3 meleeRed, Vector3 rangedRed)
        {
            var groupOne = role is PartyRole.MainTank or PartyRole.MeleeDpsA or PartyRole.RegenHealer or PartyRole.PhysRangedDps;
            var (own, other) = BaitsWithBoss(role) ? (meleeRed, rangedRed) : (rangedRed, meleeRed);
            var otherIsOnTheLeftFacingOut = Vector3.Dot(other, Right(own)) < 0;
            return groupOne == otherIsOnTheLeftFacingOut;
        }

        private static float MeleeFanTowardsTheRanged(PartyRole role, int towardsRanged) => role switch
        {
            PartyRole.MainTank => towardsRanged * 80,
            PartyRole.MeleeDpsA => 0,
            PartyRole.MeleeDpsB => -towardsRanged * 45,
            _ => -towardsRanged * 85,
        };

        private static float RangedFanAwayFromTheMelee(PartyRole role, bool meleeOnGroupTwoSide) => role switch
        {
            PartyRole.PhysRangedDps => -85,
            PartyRole.CasterDps => 85,
            PartyRole.RegenHealer => meleeOnGroupTwoSide ? -50 : 0,
            _ => meleeOnGroupTwoSide ? 0 : 50,
        };

        private static Vector3 SpreadBetweenTheReds(PartyRole role, Vector3 meleeRed, Vector3 rangedRed)
        {
            var (outward, towardsMelee) = role switch
            {
                PartyRole.OffTank => (7.7f, 15.8f),
                PartyRole.MainTank => (12.7f, 9.1f),
                PartyRole.MeleeDpsB => (2f, 11.6f),
                PartyRole.MeleeDpsA => (6.3f, 5.1f),
                PartyRole.ShieldHealer => (4f, -2.7f),
                PartyRole.CasterDps => (16.1f, -4.6f),
                PartyRole.RegenHealer => (0.8f, -11f),
                _ => (7.2f, -17.8f),
            };
            return outward * Vector3.Normalize(meleeRed + rangedRed) + towardsMelee * Vector3.Normalize(meleeRed - rangedRed);
        }

        private static Vector3 PairBetweenTheReds(PartyRole role, Vector3 meleeRed, Vector3 rangedRed)
        {
            var (outward, towardsMelee) = role switch
            {
                PartyRole.OffTank or PartyRole.MeleeDpsA => (4.8f, 13.7f),
                PartyRole.MainTank or PartyRole.MeleeDpsB => (9.1f, 6.3f),
                PartyRole.ShieldHealer or PartyRole.CasterDps => (14.8f, -2.8f),
                _ => (1.9f, -6.6f),
            };
            return outward * Vector3.Normalize(meleeRed + rangedRed) + towardsMelee * Vector3.Normalize(meleeRed - rangedRed);
        }
    }
}
