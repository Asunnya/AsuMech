using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.M12s.Replication2.M12sReplication2Scenario;

namespace AsuMech.Scenarios.M12s.Replication2;

public sealed class M12sReplication2BananaCodexAi : IScenarioAi<M12sReplication2State>, IM12sWaymarkStrat
{
    public string Name => "Banana Codex";

    public IReadOnlyList<Waymark> Waymarks => M12sConstants.BananaWaymarks;

    public enum Job { ConeClockwise, DefamationClockwise, Nothing, DefamationCounterClockwise, ConeCounterClockwise, StackCounterClockwise, Boss, StackClockwise }

    private static readonly int[] ClockwiseFromD = [5, 0, 1, 2, 3, 4];
    private static readonly int[] CounterClockwiseFromD = [4, 3, 2, 1, 0, 5];
    private const float PickupRadius = 8.5f;

    private static readonly Vector2 WaitSouthOfTheBoss = new(0f, 4f);
    private static readonly Vector2 BossTetherWestOfTheBoss = new(-1.5f, 0f);
    public static readonly Vector2 BossLandsOnD = new(-10f, 0f);
    private static readonly Vector2 NothingOnTheEastWall = new(16.9f, 0f);
    private static readonly Vector2 DefamationOutPastANorth = new(0f, -18.8f);
    private static readonly Vector2 InnerStackOnTheWestWallNorth = new(-16.6f, -1.9f);
    private static readonly Vector2 OuterConeOnTheWestWallNorth = new(-16.2f, -5.8f);
    private static readonly Vector2 InnerProteanClearOfTheWestCloneNorth = new(-19.3f, -2.5f);
    private static readonly Vector2 OuterProteanClearOfTheWestCloneNorth = new(-17.5f, -6f);
    public static readonly Vector2 StackBetweenFourAndTheBossNorth = new(-4.9f, -4.3f);
    private static readonly Vector2 ConeInsideTheBossRingNorth = new(-6.2f, -3.7f);
    private static readonly Vector2 BehindTheKickNorth = new(-9.5f, -5f);
    private static readonly Vector2 StackOnTheInnerRingNorth = new(-8.6f, -3.2f);
    private static readonly Vector2 ConeAtMaxMeleeNorth = new(-9.8f, -6.8f);
    private static readonly Vector2 OnTheBossRingWest = new(-15f, 0f);
    private static readonly Vector2 SouthwestCloneStack = new(-9f, 9f);
    private static readonly Vector2 NorthwestCloneStack = new(-9f, -9f);

    private M12sReplication2State state = null!;
    private SimWorld world = null!;

    public void Run(M12sReplication2State stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(role => WaitSouthOfTheBoss + Spread(role, 1.5f)));
        ai.Move(BossClonesShowAt + 0.1f, () => ByRole(TakeYourTether), jitter: 0f, sprint: true);
        ai.Move(TethersLockAt + 0.2f, () => ByRole(LineUpForFirefall), arrivalTime: JumpAt - 0.4f);
        ai.Move(ManaBurstAt + 0.2f, () => ByRole(StackBetweenThreeOrFourAndTheBoss));
        world.Events.Add(ProjectionAt - 0.5f, LookAtTheBoss);
        ai.Move(ProjectionAt + 0.15f, () => ByRole(role => BehindTheKick() + Spread(role, 1f)), sprint: true);
        ai.Move(SnakingKickCastAt + SnakingKickResolves + 0.3f, () => ByRole(BaitNetherwrath), jitter: 0f);
        ai.Move(TimelessSpiteAt + 0.4f, () => ByRole(ProteansOrFirstCloneStack));
        ai.Move(ReplayAt[1] + ReplayStackAfter + 0.4f, () => ByRole(role => TakesTheProteans(role) ? null : NorthwestCloneStack + Spread(role, 1f)));
        ai.Move(ReplayAt[3] + ReplayConeAfter + 0.5f, () => ByRole(role => WaitSouthOfTheBoss + Spread(role, 1.5f)));
    }

    public static Job JobOf(int spot) => (Job)spot;

    private Job JobOf(PartyRole role) => JobOf(state.CloneSpot[role]);

    public static bool InTheEastStack(Job job) => job is Job.ConeClockwise or Job.DefamationClockwise or Job.Boss or Job.StackClockwise;

    private static bool TakesTheProteans(Job job) => job is Job.ConeClockwise or Job.ConeCounterClockwise or Job.StackClockwise or Job.StackCounterClockwise;

    private bool TakesTheProteans(PartyRole role) => TakesTheProteans(JobOf(role));

    private static CloneMechanic? MechanicOf(Job job) => job switch
    {
        Job.ConeClockwise or Job.ConeCounterClockwise => CloneMechanic.Cone,
        Job.StackClockwise or Job.StackCounterClockwise => CloneMechanic.Stack,
        Job.DefamationClockwise or Job.DefamationCounterClockwise => CloneMechanic.Defamation,
        _ => null,
    };

    private static bool GrabsClockwise(Job job) => job is Job.ConeClockwise or Job.DefamationClockwise or Job.StackClockwise;

    private static Vector2 OnYourStack(Vector2 north, Job job) => InTheEastStack(job) ? north : new Vector2(north.X, -north.Y);

    private Vector2? TakeYourTether(PartyRole role)
    {
        var job = JobOf(role);
        if (job == Job.Boss) return BossTetherWestOfTheBoss;
        if (job == Job.Nothing) return NothingOnTheEastWall;
        var mechanic = MechanicOf(job)!.Value;
        var search = GrabsClockwise(job) ? ClockwiseFromD : CounterClockwiseFromD;
        var clone = search.First(i => state.CloneMechanics[i] == mechanic);
        var at = M12sReplication2State.BossClonePosition(clone) * (PickupRadius / M12sReplication2State.BossCloneRadius);
        return new Vector2(at.X, at.Z);
    }

    private Vector2? LineUpForFirefall(PartyRole role)
    {
        var job = JobOf(role);
        return job switch
        {
            Job.Boss => BossLandsOnD,
            Job.Nothing => NothingOnTheEastWall,
            Job.ConeClockwise or Job.ConeCounterClockwise => OnYourStack(OuterConeOnTheWestWallNorth, job),
            Job.StackClockwise or Job.StackCounterClockwise => OnYourStack(InnerStackOnTheWestWallNorth, job),
            _ => OnYourStack(DefamationOutPastANorth, job),
        };
    }

    private Vector2? StackBetweenThreeOrFourAndTheBoss(PartyRole role)
    {
        var job = JobOf(role);
        return job switch
        {
            Job.StackClockwise or Job.StackCounterClockwise => OnYourStack(StackBetweenFourAndTheBossNorth, job),
            Job.ConeClockwise or Job.ConeCounterClockwise => OnYourStack(ConeInsideTheBossRingNorth, job),
            _ => OnYourStack(StackBetweenFourAndTheBossNorth, job) + Spread(role, 1f),
        };
    }

    private void LookAtTheBoss()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (MechanicOf(JobOf(role)) != CloneMechanic.Cone || world.Party.Get(role) is not { } member || !world.Party.IsBotDriven(member)) continue;
            member.Face(new Vector3(BossLandsOnD.X, 0f, BossLandsOnD.Y));
        }
    }

    private Vector2 BehindTheKick()
    {
        var target = state.KickOrder.FirstOrDefault(r => world.Party.Get(r) is { } m && m.IsAlive());
        return InTheEastStack(JobOf(target)) ? new Vector2(BehindTheKickNorth.X, -BehindTheKickNorth.Y) : BehindTheKickNorth;
    }

    private Vector2? BaitNetherwrath(PartyRole role)
    {
        var job = JobOf(role);
        return job switch
        {
            Job.StackClockwise or Job.StackCounterClockwise => OnYourStack(StackOnTheInnerRingNorth, job),
            Job.ConeClockwise or Job.ConeCounterClockwise => OnYourStack(ConeAtMaxMeleeNorth, job),
            _ => OnTheBossRingWest + Spread(role, 0.6f),
        };
    }

    private Vector2? ProteansOrFirstCloneStack(PartyRole role)
    {
        var job = JobOf(role);
        return job switch
        {
            Job.ConeClockwise or Job.ConeCounterClockwise => OnYourStack(OuterProteanClearOfTheWestCloneNorth, job),
            Job.StackClockwise or Job.StackCounterClockwise => OnYourStack(InnerProteanClearOfTheWestCloneNorth, job),
            _ => SouthwestCloneStack + Spread(role, 1f),
        };
    }

    private static Vector2 Spread(PartyRole role, float radius)
    {
        var angle = (int)role * MathF.PI / 4f;
        return new Vector2(radius * MathF.Sin(angle), -radius * MathF.Cos(angle));
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
