using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.M12s.Replication2.M12sReplication2Scenario;

namespace AsuMech.Scenarios.M12s.Replication2;

public sealed class M12sReplication2KrAi : IScenarioAi<M12sReplication2State>
{
    public string Name => M12sKr.Name;
    public string? Group => M12sKr.Group;

    public enum Job { Boss, StackRight, ConeRight, DefamationRight, Nothing, DefamationLeft, ConeLeft, StackLeft }

    private const int SpotOnB = 2;
    private static readonly int[] ClockwiseFromB = [2, 3, 4, 5, 0, 1];
    private static readonly int[] CounterClockwiseFromB = [1, 0, 5, 4, 3, 2];

    private static readonly Vector2 WaitWestOfTheBoss = new(-4f, 0f);
    public static readonly Vector2 BossLandsBeforeB = new(12.6f, 0f);
    private static readonly Vector2 NothingOnD = new(-13.7f, 0f);
    private static readonly Vector2 DefamationOutSouth = new(0f, 18.7f);
    private static readonly Vector2 InnerConeOnTheEastWallSouth = new(19f, 2.6f);
    private static readonly Vector2 OuterStackOnTheEastWallSouth = new(18.5f, 5.8f);
    public static readonly Vector2 StackAtTheBossesFiveOClock = new(7.8f, 6.3f);
    private static readonly Vector2 ConeBetweenTheStackAndTheBoss = new(8.7f, 5.1f);
    private static readonly Vector2 BehindTheBoss = new(16.8f, 0f);
    private static readonly Vector2 ConeInsideTheHitboxSouth = new(14.5f, 3.6f);
    private static readonly Vector2 StackOutsideTheHitboxSouth = new(16.9f, 6.4f);
    private static readonly Vector2 RestOnMarkTwo = new(7f, 0f);
    private static readonly Vector2 ConeProteanAtTheWallSouth = new(19f, 3.1f);
    private static readonly Vector2 StackProteanAtTheWallSouth = new(17.3f, 6.5f);
    private static readonly Vector2 NortheastCloneStack = new(9f, -9f);
    private static readonly Vector2 SoutheastCloneStack = new(9f, 9f);

    private M12sReplication2State state = null!;
    private SimWorld world = null!;

    public void Run(M12sReplication2State stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(role => WaitWestOfTheBoss + Spread(role, 1.5f)));
        ai.Move(BossClonesShowAt + 0.1f, () => ByRole(TakeYourTether), jitter: 0f, sprint: true);
        ai.Move(TethersLockAt + 0.2f, () => ByRole(LineUpForFirefall), arrivalTime: JumpAt - 0.4f);
        ai.Move(ManaBurstAt + 0.2f, () => ByRole(StackBesideTheBoss));
        world.Events.Add(ProjectionAt - 0.5f, ConesFaceTheBoss);
        ai.Move(ProjectionAt + 0.15f, () => ByRole(role => BehindTheBoss + Spread(role, 1f)), sprint: true);
        ai.Move(SnakingKickCastAt + SnakingKickResolves + 0.3f, () => ByRole(BaitNetherwrath), jitter: 0f);
        ai.Move(TimelessSpiteAt + 0.4f, () => ByRole(ProteansOrFirstCloneStack));
        ai.Move(ReplayAt[1] + ReplayStackAfter + 0.4f, () => ByRole(role => TakesTheProteans(JobOf(role)) ? null : SoutheastCloneStack + Spread(role, 1f)));
        ai.Move(ReplayAt[3] + ReplayConeAfter + 0.5f, () => ByRole(role => WaitWestOfTheBoss + Spread(role, 1.5f)));
    }

    public static Job JobOf(int spot) => (Job)((spot - SpotOnB + 8) % 8);

    private Job JobOf(PartyRole role) => JobOf(state.CloneSpot[role]);

    public static bool InTheRightParty(Job job) => job is Job.Boss or Job.StackRight or Job.ConeRight or Job.DefamationRight;

    private static bool TakesTheProteans(Job job) => IsStack(job) || IsCone(job);

    private static bool IsStack(Job job) => job is Job.StackRight or Job.StackLeft;

    private static bool IsCone(Job job) => job is Job.ConeRight or Job.ConeLeft;

    private static Vector2 OnYourSide(Vector2 south, Job job) => InTheRightParty(job) ? south : new Vector2(south.X, -south.Y);

    private Vector2? TakeYourTether(PartyRole role)
    {
        var job = JobOf(role);
        if (job == Job.Boss) return Vector2.Zero;
        if (job == Job.Nothing) return NothingOnD;
        var mechanic = IsStack(job) ? CloneMechanic.Stack : IsCone(job) ? CloneMechanic.Cone : CloneMechanic.Defamation;
        var clone = (InTheRightParty(job) ? ClockwiseFromB : CounterClockwiseFromB).First(i => state.CloneMechanics[i] == mechanic);
        var at = M12sReplication2State.BossClonePosition(clone);
        return new Vector2(at.X, at.Z);
    }

    private Vector2? LineUpForFirefall(PartyRole role)
    {
        var job = JobOf(role);
        if (job == Job.Boss) return BossLandsBeforeB;
        if (job == Job.Nothing) return NothingOnD;
        return OnYourSide(IsCone(job) ? InnerConeOnTheEastWallSouth : IsStack(job) ? OuterStackOnTheEastWallSouth : DefamationOutSouth, job);
    }

    private Vector2? StackBesideTheBoss(PartyRole role)
    {
        var job = JobOf(role);
        if (IsCone(job)) return OnYourSide(ConeBetweenTheStackAndTheBoss, job);
        return OnYourSide(StackAtTheBossesFiveOClock, job) + (IsStack(job) ? Vector2.Zero : Spread(role, 1f));
    }

    private void ConesFaceTheBoss()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (!IsCone(JobOf(role)) || world.Party.Get(role) is not { } member || !world.Party.IsBotDriven(member)) continue;
            member.Face(new Vector3(BossLandsBeforeB.X, 0f, BossLandsBeforeB.Y));
        }
    }

    private Vector2? BaitNetherwrath(PartyRole role)
    {
        var job = JobOf(role);
        if (IsCone(job)) return OnYourSide(ConeInsideTheHitboxSouth, job);
        return IsStack(job) ? OnYourSide(StackOutsideTheHitboxSouth, job) : RestOnMarkTwo + Spread(role, 0.5f);
    }

    private Vector2? ProteansOrFirstCloneStack(PartyRole role)
    {
        var job = JobOf(role);
        if (IsCone(job)) return OnYourSide(ConeProteanAtTheWallSouth, job);
        return IsStack(job) ? OnYourSide(StackProteanAtTheWallSouth, job) : NortheastCloneStack + Spread(role, 1f);
    }

    private static Vector2 Spread(PartyRole role, float radius)
    {
        var angle = (int)role * MathF.PI / 4f;
        return new Vector2(radius * MathF.Sin(angle), -radius * MathF.Cos(angle));
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
