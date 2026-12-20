using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.P2MirrorMirror.FruP2MirrorMirrorState;

namespace AsuMech.Scenarios.Fru.P2MirrorMirror;

public sealed class FruP2MirrorMirrorAi(FruP2MirrorMirrorLayout layout) : IScenarioAi<FruP2MirrorMirrorState>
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
        => world.Party.Get(state.RayTarget) is { } target && ReferenceEquals(target, world.Party.Player) ? target.Position : RayStackSpot;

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
}
