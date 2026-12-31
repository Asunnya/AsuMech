using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Top.TopConstants;

namespace AsuMech.Scenarios.Top.P2LimitlessSynergy;

public sealed class TopP2LimitlessSynergyAi : IScenarioAi<TopP2LimitlessSynergyState>
{
    private const float BaitRadius = 19.5f;
    private static readonly float[] BaitDegreesClockwiseOfTheBlade = [25f, 30f, 20f, 35f, 15f, 40f, 12f, 45f, 50f];
    private const float ArrowClearance = 5.8f;
    private static readonly (float Arrow, float Cone)[] DodgeClearances = [(ArrowClearance, 1f), (5.5f, 0.7f), (5.4f, 0.4f), (5.3f, 0.3f)];
    private const float ShieldBaitRadius = 7.5f;
    private const float ShieldBaitDegrees = 35f;
    private const float RunAwayDegrees = 153f;
    private const float ClearOfTheBeamsEnds = 1.5f;
    private static readonly float[] TetherFetchTimes = [18.6f, 18.9f, 19.2f, 19.5f, 19.8f, 20.1f, 20.4f, 20.7f, 21.0f, 21.5f, 22.0f, 22.5f];
    private static readonly PartyRole[] Tanks = [PartyRole.MainTank, PartyRole.OffTank];

    public string Name => TopKr.Name;

    private TopP2LimitlessSynergyState state = null!;
    private SimWorld world = null!;
    private readonly HashSet<PartyRole> fetchingTanks = [];

    public void Run(TopP2LimitlessSynergyState s, SimWorld worldParam)
    {
        state = s;
        world = worldParam;
        fetchingTanks.Clear();
        var ai = new AiManager(world);
        ai.Move(0.5f, StackInFrontOfCWithTheTanksBeside, jitter: 0.4f);
        foreach (var at in TetherFetchTimes)
            ai.Move(at, BotTanksFetchTheirTethers, jitter: 0f, sprint: true, live: true);
        ai.Move(18.7f, TanksPullTheConesOutClockwise, jitter: 0.1f, sprint: true);
        ai.Move(20.5f, PartyDodgesTheArrowBetweenTheCones, jitter: 0.2f, live: true);
        ai.Move(26.9f, PartyInTheHitboxAndTanksBeforeTheShield, jitter: 0.2f);
        ai.Move(38.1f, HitTankRunsRoundAndTheRestStack, jitter: 0.2f, sprint: true);
    }

    private IAiMove StackInFrontOfCWithTheTanksBeside() => AiMove.Create(
        new(-3.4f, 5.6f), new(2.8f, 7.6f),
        new(-0.8f, 6.6f), new(0.8f, 6.6f),
        new(-0.4f, 6f), new(0.4f, 6f),
        new(-0.4f, 7.2f), new(0.4f, 7.2f)).NaturalOrder();

    private IAiMove TanksPullTheConesOutClockwise() => ForTanks(tank => HoldsTheirBlade(tank) || !IsBot(tank) ? BaitSpot(tank) : null);

    private IAiMove BotTanksFetchTheirTethers() => ForTanks(tank =>
    {
        if (!IsBot(tank)) return null;
        if (HoldsTheirBlade(tank)) return fetchingTanks.Remove(tank) ? BaitSpot(tank) : null;
        if (TetherOf(tank) is not { A: { } blade, B: { } holder }) return null;
        fetchingTanks.Add(tank);
        return NearestPointOnTheBeam(Flat(world.Party.Get(tank)!.Position), Flat(blade.Position), Flat(holder.Position));
    });

    private IAiMove PartyDodgesTheArrowBetweenTheCones()
    {
        var spot = SafeSpotNearestTheCentre();
        return AiMove.Create(null, null, spot, spot, spot, spot, spot, spot).NaturalOrder();
    }

    private IAiMove PartyInTheHitboxAndTanksBeforeTheShield()
    {
        var shield = TopP2LimitlessSynergyState.AtClock(state.ShieldClock);
        var centre = Vector2.Zero;
        return AiMove.Create(
            At(shield, -ShieldBaitDegrees, ShieldBaitRadius), At(shield, ShieldBaitDegrees, ShieldBaitRadius),
            centre, centre, centre, centre, centre, centre).NaturalOrder();
    }

    private IAiMove HitTankRunsRoundAndTheRestStack()
    {
        var spots = Enumerable.Repeat((Vector2?)Vector2.Zero, 8).ToArray();
        if (state.BeyondDefenseTarget is { } hit)
            spots[(int)hit] = At(TopP2LimitlessSynergyState.AtClock(state.ShieldClock), hit == PartyRole.OffTank ? RunAwayDegrees : -RunAwayDegrees, ShieldBaitRadius);
        return AiMove.Create(spots).NaturalOrder();
    }

    private Vector2 SafeSpotNearestTheCentre()
    {
        var spots = (from x in Enumerable.Range(-48, 97)
                     from z in Enumerable.Range(-48, 97)
                     let spot = new Vector2(x, z) * 0.25f
                     orderby spot.LengthSquared()
                     select spot).ToList();
        return DodgeClearances
            .SelectMany(room => spots.Where(spot => ClearOfTheArrow(spot, room.Arrow) && Tanks.All(tank => ClearOfTheCone(spot, tank, room.Cone))))
            .FirstOrDefault();
    }

    private bool ClearOfTheArrow(Vector2 spot, float clearance)
    {
        var from = TopP2LimitlessSynergyState.OnTheEdge(TopP2LimitlessSynergyState.AtClock(state.ArrowClock)).Position;
        if (world.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId == BNpcBaseId.OmegaMClone)
                .MinBy(e => Vector3.DistanceSquared(e.Position, from)) is not { } archer) return true;
        var aim = new Vector2(MathF.Sin(archer.Rotation), MathF.Cos(archer.Rotation));
        var offset = spot - Flat(archer.Position);
        return MathF.Abs(offset.X * aim.Y - offset.Y * aim.X) >= clearance;
    }

    private bool ClearOfTheCone(Vector2 spot, PartyRole tank, float clearance)
    {
        var blade = Flat(TopP2LimitlessSynergyState.OnTheEdge(BladeOf(tank)).Position);
        var toTank = Vector2.Normalize(BaitSpot(tank) - blade);
        var offset = spot - blade;
        var outside = MathF.Acos(Math.Clamp(Vector2.Dot(toTank, Vector2.Normalize(offset)), -1f, 1f)) - MathF.PI / 4f;
        return outside > 0f && offset.Length() * MathF.Sin(outside) >= clearance;
    }

    private Direction BladeOf(PartyRole tank)
    {
        var west = state.BladeM.RadiansFromNorth > MathF.PI ? state.BladeM : state.BladeF;
        return tank == PartyRole.MainTank ? west : west.Flip();
    }

    private Vector2 BaitSpot(PartyRole tank)
    {
        var spots = BaitDegreesClockwiseOfTheBlade.Select(degrees => At(BladeOf(tank), degrees, BaitRadius)).ToList();
        return spots.Where(spot => ClearOfTheArrow(spot, ArrowClearance)).DefaultIfEmpty(spots[0]).First();
    }

    private SimTether? TetherOf(PartyRole tank)
    {
        var blade = TopP2LimitlessSynergyState.OnTheEdge(BladeOf(tank)).Position;
        return world.Children.OfType<SimTether>()
            .Where(t => t.IsActive && t.TetherId == TetherId.Bladedance && t.A is not null)
            .MinBy(t => Vector3.DistanceSquared(t.A!.Position, blade));
    }

    private bool HoldsTheirBlade(PartyRole tank) => TetherOf(tank)?.B is { } holder && ReferenceEquals(holder, world.Party.Get(tank));

    private bool IsBot(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() && world.Party.IsBotDriven(member);

    private static IAiMove ForTanks(Func<PartyRole, Vector2?> spot)
        => AiMove.Create(spot(PartyRole.MainTank), spot(PartyRole.OffTank), null, null, null, null, null, null).NaturalOrder();

    private static Vector2 NearestPointOnTheBeam(Vector2 from, Vector2 blade, Vector2 holder)
    {
        var length = Vector2.Distance(blade, holder);
        if (length < 2f * ClearOfTheBeamsEnds) return (blade + holder) / 2f;
        var along = (holder - blade) / length;
        return blade + along * Math.Clamp(Vector2.Dot(from - blade, along), ClearOfTheBeamsEnds, length - ClearOfTheBeamsEnds);
    }

    private static Vector2 At(Direction bearing, float degreesClockwise, float radius)
        => Flat(bearing.RotateRad(degreesClockwise * MathF.PI / 180f).Apply(new Vector3(0f, 0f, -radius)));

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
}
