using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.M10s.DeepVarial.M10sDeepVarialScenario;

namespace AsuMech.Scenarios.M10s.DeepVarial;

public sealed class M10sDeepVarialAi(bool kr = false) : IScenarioAi<M10sDeepVarialState>
{
    public string Name => kr ? "KR · 09STOP" : "Hector (Toxic)";
    public string Group => kr ? "KR" : "NA";

    private static readonly Vector2[] FireSpreadByTheWall = [new(6.5f, 17.5f), new(18.5f, 18.5f), new(12.5f, 18.5f), new(18.5f, 13f)];
    private static readonly Vector2 WaterStackByTheWall = new(-7f, 18f);
    private static readonly Vector2[] WaterSpreadByTheWall = [new(-6f, 18f), new(-12f, 18f), new(-18f, 18f), new(-18f, 12f)];
    private static readonly Vector2 WaterWaits = new(-10f, 0f);
    private static readonly Vector2 PuddleCorner = new(18f, 18f);
    private static readonly Vector2 EmptyCorner = new(18f, -18f);
    private static readonly Vector2 PuddleSideWait = new(18f, 9f);
    private static readonly Vector2 EmptySideWait = new(18f, -9f);
    private static readonly Vector2 AfterTheBait = new(-4f, 0f);
    private static readonly Vector2[] KrFireSpreadByTheWall = [new(-4.3f, 19.2f), new(-18.8f, 19f), new(-10.4f, 19.2f), new(-18.7f, 12.4f)];
    private static readonly Vector2 KrWaterStackByTheWall = new(8.7f, 18.7f);
    private static readonly Vector2[] KrWaterSpreadByTheWall = [new(4.3f, 18.7f), new(11.8f, 18.7f), new(19f, 18.7f), new(19f, 13.2f)];
    private static readonly Vector2 KrWaterWaits = new(2.5f, 8.5f);
    private static readonly Vector2[] KrAerialBaits = [new(-12.4f, 13.3f), new(13.3f, -10.3f), new(-6.5f, 13f), new(11.5f, -17f)];
    private static readonly Vector2[] KrAerialWaits = [new(-12.4f, 13.3f), new(9f, -7f), new(-4f, 5f), new(4f, -6f)];
    private static readonly Vector2 KrWaterStackAfterTheWave = new(-16.5f, 1f);
    private static readonly Vector2[] KrWaterSpreadAfterTheWave = [new(-9.7f, -16.4f), new(-18f, 0.4f), new(-9.6f, -8f), new(-18f, -13.3f)];
    private const float KrFireAfterTheWave = 2.5f;
    private const float KrNearEdge = -19f;
    private const float KrPushedByDeepImpact = 6f;
    private const float KrInsideTheWalls = 18.8f;
    private const float StackBeforeTheWave = -12f;
    private const float WaterSpreadAcross = 3f;
    private static readonly float[] WaterSpreadRows = [-5f, 1f];
    private const float WaterStackBeforeTheWave = -3f;
    private const float AcrossDepth = 3.5f;
    private const float DeepImpactCorner = 14f;
    private const float SteamResolves = FirstSteamAt + 3.3f;

    private M10sDeepVarialState state = null!;

    public void Run(M10sDeepVarialState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        if (kr)
        {
            FireOnTheClearSide(ai);
            return;
        }
        ai.Move(0.3f, () => ByRole(role => state.IsFire(role) ? Mirror(FireSpreadByTheWall[Kind(role)]) : Mirror(WaterStackByTheWall) + StackOffset(role)), jitter: 0f, sprint: true);
        ai.Move(DeepVarialAt + 0.2f, () => ByRole(role => !state.IsFire(role) && state.VarialSpread ? Mirror(WaterSpreadByTheWall[Kind(role)]) : null), jitter: 0f, sprint: true);
        ai.Move(InfernoHitAt + 0.3f, () => ByRole(role => state.IsFire(role) ? (Kind(role) == 0 ? Mirror(PuddleCorner) : null) : WaterWaits + StackOffset(role)), jitter: 0f, sprint: true);
        ai.Move(SteamResolves, () => ByRole(FireWaitsForItsJump), jitter: 0f, sprint: true);
        ai.Move(JumpAt[0] + 0.1f, () => ByRole(role => state.IsFire(role) && Kind(role) == 1 ? Mirror(EmptyCorner) : null), jitter: 0f, sprint: true);
        ai.Move(JumpAt[0] + JumpToLanding + 0.3f, () => ByRole(role => !state.IsFire(role) ? null : Kind(role) switch
        {
            0 => AfterTheBait + StackOffset(role),
            2 => Mirror(PuddleCorner),
            _ => null,
        }), jitter: 0f, sprint: true);
        ai.Move(JumpAt[1] + JumpToLanding + 0.3f, () => ByRole(role => !state.IsFire(role) ? null : Kind(role) switch
        {
            1 => AfterTheBait + StackOffset(role),
            3 => Mirror(EmptyCorner),
            _ => null,
        }), jitter: 0f, sprint: true);
        ai.Move(TakeoffAt + 0.2f, () => ByRole(role => state.IsFire(role) && Kind(role) == 3 ? null : BeforeTheWave(role)), jitter: 0f, sprint: true);
        ai.Move(JumpAt[3] + JumpToLanding + 0.3f, () => ByRole(role => state.IsFire(role) && Kind(role) == 3 ? BeforeTheWave(role) : null), jitter: 0f, sprint: true);
        ai.Move(WaveHitsAt + 0.9f, () => ByRole(role => BeforeTheWave(role) + Pushed), jitter: 0f);
        ai.Move(TakeoffOrbsAt + 0.3f, () => ByRole(role => FireStack + Pushed + StackOffset(role)), jitter: 0f, sprint: true);
        ai.Move(CutbackHitAt + 0.7f, () => ByRole(AfterTheCutback), jitter: 0f, sprint: true);
        ai.Move(DeepImpactHitAt + 0.8f, () => ByRole(role => Vector2.Zero + StackOffset(role)));
    }

    private void FireOnTheClearSide(AiManager ai)
    {
        ai.Move(0.3f, () => ByRole(role => state.IsFire(role) ? Mirror(KrFireSpreadByTheWall[Kind(role)]) : Mirror(KrWaterStackByTheWall) + StackOffset(role)), jitter: 0f, sprint: true);
        ai.Move(DeepVarialAt + 0.2f, () => ByRole(role => !state.IsFire(role) && state.VarialSpread ? Mirror(KrWaterSpreadByTheWall[Kind(role)]) : null), jitter: 0f, sprint: true);
        ai.Move(SteamResolves, () => ByRole(role => state.IsFire(role) ? Mirror(KrAerialWaits[Kind(role)]) : Mirror(KrWaterWaits) + StackOffset(role)), jitter: 0f, sprint: true);
        ai.Move(JumpAt[0] + 0.1f, () => ByRole(role => IsFireOf(role, 1) ? Mirror(KrAerialBaits[1]) : null), jitter: 0f, sprint: true);
        ai.Move(JumpAt[0] + JumpToLanding + 0.3f, () => ByRole(role => IsFireOf(role, 0) ? AfterTheBait + StackOffset(role) : IsFireOf(role, 2) ? Mirror(KrAerialBaits[2]) : null), jitter: 0f, sprint: true);
        ai.Move(JumpAt[1] + JumpToLanding + 0.3f, () => ByRole(role => IsFireOf(role, 1) ? AfterTheBait + StackOffset(role) : IsFireOf(role, 3) ? Mirror(KrAerialBaits[3]) : null), jitter: 0f, sprint: true);
        ai.Move(TakeoffAt + 0.2f, () => ByRole(role => IsFireOf(role, 3) ? null : KrBeforeTheWave(role)), jitter: 0f, sprint: true);
        ai.Move(JumpAt[3] + JumpToLanding + 0.3f, () => ByRole(role => IsFireOf(role, 3) ? KrBeforeTheWave(role) : null), jitter: 0f, sprint: true);
        ai.Move(WaveHitsAt + 0.9f, () => ByRole(role => KrAfterTheWave(role)), jitter: 0f, sprint: true);
        ai.Move(TakeoffOrbsAt + 0.5f, () => ByRole(role => KrFireGathers + StackOffset(role)), jitter: 0f, sprint: true);
        ai.Move(CutbackHitAt + 0.7f, () => ByRole(IntoTheClearSlice), jitter: 0f, sprint: true);
        ai.Move(DeepImpactHitAt + 0.8f, () => ByRole(role => AcrossRedHot(AcrossDepth) + StackOffset(role) * 0.5f), jitter: 0f);
    }

    private bool IsFireOf(PartyRole role, int kind) => state.IsFire(role) && Kind(role) == kind;

    private Vector2 KrFireGathers => Mirror(new Vector2(state.Lane == 0 ? -9f : 2f, KrFireAfterTheWave));

    private Vector2 KrAfterTheWave(PartyRole role) =>
        state.IsFire(role) ? KrFireGathers + StackOffset(role)
        : state.TakeoffSpread ? Mirror(KrWaterSpreadAfterTheWave[Kind(role)])
        : Mirror(KrWaterStackAfterTheWave) + StackOffset(role);

    private Vector2 KrBeforeTheWave(PartyRole role)
    {
        var after = KrAfterTheWave(role);
        var x = state.Lane == -1 && !state.IsFire(role) ? MathF.Max(after.X, -6.2f) : after.X;
        return new Vector2(x, state.Side * MathF.Max(KrNearEdge, after.Y * state.Side - M10sDeepVarialScenario.WaveCarries));
    }

    private Vector2 AwayFromTheBait => -new Vector2(MathF.Sin(state.CutbackBearing ?? 0f), MathF.Cos(state.CutbackBearing ?? 0f));

    private Vector2 AcrossRedHot(float depth) => new Vector2(state.CutbackOrigin.X, state.CutbackOrigin.Z) + AwayFromTheBait * depth;

    private Vector2? IntoTheClearSlice(PartyRole role) =>
        Kind(role) == 0 && !state.IsFire(role) ? DeepestInTheClearSlice() : AcrossRedHot(AcrossDepth) + StackOffset(role) * 0.5f;

    private Vector2 DeepestInTheClearSlice()
    {
        var deepBlue = new Vector2(DeepBlueLands.X, DeepBlueLands.Z);
        var depth = AcrossDepth;
        while (StaysInsideWhenPushed(AcrossRedHot(depth + 0.25f), deepBlue)) depth += 0.25f;
        return AcrossRedHot(depth);
    }

    private static bool StaysInsideWhenPushed(Vector2 spot, Vector2 from)
    {
        var landing = spot + Vector2.Normalize(spot - from) * KrPushedByDeepImpact;
        return MathF.Abs(landing.X) <= KrInsideTheWalls && MathF.Abs(landing.Y) <= KrInsideTheWalls;
    }

    private static int Kind(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => 0,
        PartyRole.RegenHealer or PartyRole.ShieldHealer => 1,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 2,
        _ => 3,
    };

    private Vector2 Mirror(Vector2 p) => new(p.X, p.Y * state.Side);

    private Vector2? FireWaitsForItsJump(PartyRole role)
    {
        if (!state.IsFire(role)) return null;
        return Kind(role) switch
        {
            0 => Mirror(PuddleCorner),
            2 => Mirror(PuddleSideWait),
            _ => Mirror(EmptySideWait),
        };
    }

    private float PartyLaneX => state.Lane == -1 ? -4f : -15f;

    private Vector2 FireStack => new(PartyLaneX, StackBeforeTheWave * state.Side);

    private Vector2 Pushed => new(0f, M10sDeepVarialScenario.WaveCarries * state.Side);

    private Vector2 BeforeTheWave(PartyRole role)
    {
        if (state.IsFire(role)) return FireStack + StackOffset(role);
        if (!state.TakeoffSpread) return new Vector2(PartyLaneX, WaterStackBeforeTheWave * state.Side) + StackOffset(role);
        var kind = Kind(role);
        var across = kind % 2 == 0 ? -WaterSpreadAcross : WaterSpreadAcross;
        return new Vector2(PartyLaneX + across, WaterSpreadRows[kind / 2] * state.Side);
    }

    private Vector2? AfterTheCutback(PartyRole role)
    {
        var origin = new Vector2(state.CutbackOrigin.X, state.CutbackOrigin.Z);
        var bait = state.CutbackBearing ?? 0f;
        var across = origin - new Vector2(MathF.Sin(bait), MathF.Cos(bait)) * AcrossDepth;
        if (Kind(role) != 0 || state.IsFire(role)) return across + StackOffset(role) * 0.5f;
        var deepBlue = new Vector2(DeepBlueLands.X, DeepBlueLands.Z);
        return new[] { new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(-1f, -1f) }
            .Select(c => c * DeepImpactCorner)
            .OrderByDescending(c => MathF.Min(Vector2.Distance(c, across), Vector2.Distance(c, deepBlue)))
            .First();
    }

    private static Vector2 StackOffset(PartyRole role) => new(0.3f * ((int)role % 3 - 1), 0.3f * ((int)role / 3 - 1));

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
