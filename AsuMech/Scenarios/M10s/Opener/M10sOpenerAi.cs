using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.M10s.Opener.M10sOpenerScenario;

namespace AsuMech.Scenarios.M10s.Opener;

public sealed class M10sOpenerAi(bool kr = false) : IScenarioAi<M10sOpenerState>
{
    public string Name => kr ? "KR · 09STOP" : "Hector (Toxic)";
    public string Group => kr ? "KR" : "NA";

    private static readonly Vector2[] FloaterSpots = [new(-18.8f, 18.8f), new(2f, 19f), new(-14.1f, 13.4f), new(-18.6f, -4.9f)];
    private static readonly Vector2 WaitForCharges = new(-7f, -2f);
    private static readonly Vector2 ThirdLeavesTheCorner = new(-9f, 8.5f);
    private static readonly Vector2 CutbackBait = new(-4.8f, 4.6f);
    private static readonly float[] PyrotationDepths = [4.4f, 9f, 13.8f, 18.6f];
    private const float ArenaInner = 18f;

    private static readonly PartyRole[] AlongTheFire =
    [
        PartyRole.ShieldHealer, PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.MeleeDpsA,
        PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.PhysRangedDps,
    ];

    private static readonly Vector2[] InfernoSpots =
    [
        new(-12.5f, -7f), new(-12f, -1.2f), new(-11f, 4.5f), new(-8f, 9.3f),
        new(-2.5f, 11.5f), new(3f, 13.2f), new(8.8f, 13.2f), new(14.6f, 13.2f),
    ];

    private static readonly Vector2[] KrFloaterSpots = [FromNorthFrame(-19.2f, -19.4f), FromNorthFrame(1.3f, -19.4f), FromNorthFrame(-19.4f, -14.7f), FromNorthFrame(1.5f, -14.8f)];
    private static readonly Vector2 KrSecondWaitsOffTheFirstCharge = FromNorthFrame(4f, -14f);
    private static readonly Vector2 KrInfernoBossSpot = FromNorthFrame(5f, -0.7f);
    private static readonly Vector2 KrCutbackBossSpot = FromNorthFrame(0.3f, 1.2f);
    private static readonly Vector2 KrCutbackBait = FromNorthFrame(3.4f, -1.2f);

    private static Vector2 FromNorthFrame(float x, float z) => new(z, -x);

    private static Vector2 KrInfernoSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => FromNorthFrame(5f, 7.2f),
        PartyRole.OffTank => FromNorthFrame(4.4f, -8f),
        PartyRole.RegenHealer => FromNorthFrame(-3.5f, -9.8f),
        PartyRole.ShieldHealer => FromNorthFrame(-10.3f, -9.8f),
        PartyRole.MeleeDpsA => FromNorthFrame(11f, 2.2f),
        PartyRole.MeleeDpsB => FromNorthFrame(10.7f, -6f),
        PartyRole.PhysRangedDps => FromNorthFrame(-18f, -9.6f),
        _ => FromNorthFrame(-18.6f, -2.4f),
    };

    private const float FollowStep = 0.3f;
    private const float PuddleRadius = M10sOpenerScenario.PuddleRadius;
    private const float PuddleMargin = 0.5f;

    private M10sOpenerState state = null!;
    private SimWorld world = null!;

    public void Run(M10sOpenerState stateParam, SimWorld world)
    {
        state = stateParam;
        this.world = world;
        if (kr)
        {
            state.InfernoBossSpot = KrInfernoBossSpot;
            state.CutbackBossSpot = KrCutbackBossSpot;
        }
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(TanksShareTheBusterPartyBehind));
        ai.Move(LandAt + 0.1f, () => ByRole(role => Spot(WaitForCharges)));
        for (var i = 0; i < M10sOpenerState.Floaters; i++)
        {
            var n = i;
            ai.Move(FloaterStatusAt[n] + 0.3f, () => ByRole(role => FloaterTakesTheirSpot(role, n)), jitter: 0f);
            ai.Move(FloaterHitAt[n] + 0.1f, () => ByRole(role => ChargedFloaterLeaves(role, n)), jitter: 0f, sprint: true);
        }
        if (kr) ai.Move(FloaterHitAt[0] + 0.3f, () => ByRole(role => state.FloaterNumber(role) == 2 ? Spot(KrFloaterSpots[1]) : null), jitter: 0f, sprint: true);
        ai.Move(FloaterHitAt[2] + 1.1f, () => ByRole(role => state.FloaterNumber(role) == 3 ? Spot(WaitForCharges) : null), jitter: 0f, sprint: true);
        ai.Move(FloaterHitAt[3] + 1.5f, () => ByRole(SpreadAlongTheFire), jitter: 0f);
        ai.Move(InfernoHitAt + 0.12f, () => ByRole(role => Spot(Bait + StackOffset(role))), jitter: 0f, sprint: true);
        ai.Move(CutbackHitAt + 0.7f, () => ByRole(role => WalkOutTheClearSlice(role, 0)), jitter: 0f, sprint: true);
        for (var hit = 1; hit <= PyrotationHitAt.Length; hit++)
        {
            var h = hit;
            ai.Move(PyrotationHitAt[h - 1] + 0.1f, () => ByRole(role => WalkOutTheClearSlice(role, h)), jitter: 0f, sprint: true);
        }
        for (var t = CutbackHitAt + 1.2f; t < PyrotationHitAt[^1] + 2f; t += FollowStep)
            ai.Move(t, () => ByRole(FollowAPlayerStackTarget), jitter: 0f, sprint: true);
        ai.Move(FireFadesAt + 0.5f, () => ByRole(role => new Vector2(0f, 0f) + StackOffset(role)));
    }

    private static Vector2? TanksShareTheBusterPartyBehind(PartyRole role) =>
        role.IsTank() ? new Vector2(0f, 2.5f) + StackOffset(role) : new Vector2(0f, -9f) + StackOffset(role);

    private Vector2? FloaterTakesTheirSpot(PartyRole role, int n) =>
        state.FloaterNumber(role) == n + 1 ? Spot(!kr ? FloaterSpots[n] : n == 1 ? KrSecondWaitsOffTheFirstCharge : KrFloaterSpots[n]) : null;

    private Vector2? ChargedFloaterLeaves(PartyRole role, int n)
    {
        if (state.FloaterNumber(role) != n + 1) return null;
        return n == 2 && !kr ? Spot(ThirdLeavesTheCorner) : Spot(WaitForCharges);
    }

    private Vector2? SpreadAlongTheFire(PartyRole role) => Spot(kr ? KrInfernoSpot(role) : InfernoSpots[Array.IndexOf(AlongTheFire, role)]);

    private Vector2? WalkOutTheClearSlice(PartyRole role, int hit)
    {
        if (hit > 0 && world.Party.Get(state.PyrotationTarget) is { } target && !world.Party.IsBotDriven(target)) return null;
        return state.CutbackBearing is null ? Spot(Bait + StackOffset(role)) : ClearSliceSpot(hit) + StackOffset(role) * 0.5f;
    }

    private Vector2 ClearSliceSpot(int hit)
    {
        var bearing = state.CutbackBearing ?? 0f;
        var origin = Flat(state.CutbackOrigin);
        var away = -new Vector2(MathF.Sin(bearing), MathF.Cos(bearing));
        for (var depth = PyrotationDepths[hit]; Inside(origin + away * depth); depth += 1f)
            if (IsClear(origin + away * depth)) return origin + away * depth;
        return origin + away * PyrotationDepths[hit];
    }

    private Vector2 Bait => kr ? KrCutbackBait : CutbackBait;

    private bool IsClear(Vector2 spot) =>
        state.PyrotationSpots.Concat(state.InfernoPuddles).All(p => Vector2.Distance(Flat(p), spot) >= PuddleRadius + PuddleMargin);

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);

    private Vector2? FollowAPlayerStackTarget(PartyRole role)
    {
        if (world.Party.Get(state.PyrotationTarget) is not { } target || !target.IsAlive() || world.Party.IsBotDriven(target)) return null;
        var at = new Vector2(target.Position.X, target.Position.Z);
        if (state.PyrotationSpots.Count == PyrotationHitAt.Length && Vector2.Distance(at, Flat(state.PyrotationSpots[^1])) < PuddleRadius + PuddleMargin)
            at = ClearSliceSpot(PyrotationHitAt.Length);
        return at + StackOffset(role) * 0.5f;
    }

    private static bool Inside(Vector2 p) => MathF.Abs(p.X) <= ArenaInner && MathF.Abs(p.Y) <= ArenaInner;

    private static Vector2 StackOffset(PartyRole role) => new(0.3f * ((int)role % 3 - 1), 0.3f * ((int)role / 3 - 1));

    private Vector2 Spot(Vector2 westFrame)
    {
        var p = state.FromWestFrame(westFrame);
        return new Vector2(p.X, p.Z);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
