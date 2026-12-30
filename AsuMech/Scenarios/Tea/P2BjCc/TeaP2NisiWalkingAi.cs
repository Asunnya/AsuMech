using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Tea.TeaConstants;

namespace AsuMech.Scenarios.Tea.P2BjCc;

public abstract class TeaP2NisiWalkingAi : IScenarioAi<TeaP2BjCcState>
{
    public abstract string Name { get; }
    public abstract string Group { get; }

    private const float LookEvery = 0.1f;
    private const float LastLook = 185f;
    private const float Arrived = 0.15f;
    private const float Clearance = 1.9f;
    private const float ClearanceOfStanding = 1.55f;
    private const float Standing = 0.5f;
    private const float StandingSlack = 0.4f;
    private const float LooksAhead = 0.9f;
    private const float NoticedWithin = 7f;
    private const float PartnerOffItsSpot = 6f;
    private const float LatestStart = 0.4f;
    private const float Scatter = 0.2f;
    private const float EdgeRadius = 18.3f;
    protected const float WallSpot = 18.9f;
    private const float ClearOfDash = 5f;
    private const float EdgeSpacing = 11f;
    protected const float JudgmentCopiesLastFrom = 97.4f;

    private static readonly float[] Headings = [0f, 20f, -20f, 40f, -40f, 65f, -65f, 90f, -90f, 125f, -125f];
    protected static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    protected static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];

    protected TeaP2BjCcState state = null!;
    protected SimWorld world = null!;
    private AiManager ai = null!;
    protected readonly Seat[] seats = Enumerable.Range(0, 8).Select(_ => new Seat()).ToArray();

    protected sealed class Seat
    {
        public Vector2? Goal;
        public float StartsAt;
        public PartyRole? Partner;
        public bool Steered;
        public Vector2 LastSeen;
        public Vector2 Velocity;
        public Action? OnceMet;
    }

    public void Run(TeaP2BjCcState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world);
        foreach (var role in PerRole.All)
            seats[(int)role] = new Seat { LastSeen = At(role) };
        Plan();
        world.Events.Add(0f, Look);
    }

    protected abstract void Plan();

    protected virtual void WatchTheFight() { }

    protected virtual bool CutsThroughTheLine(PartyRole role, Vector2 next) => false;

    protected IEnumerable<(PartyRole, Vector2)> OutOfTheChakrams(IEnumerable<(PartyRole Role, Vector2 Spot)> spread, IReadOnlyList<PartyRole> clockwise)
    {
        var dashes = state.Objects.Chakrams.Where(c => c.IsActive)
            .Select(c => (From: Flat(c.Position), Along: new Vector2(MathF.Sin(c.Rotation), MathF.Cos(c.Rotation)))).ToList();
        var homes = spread.ToDictionary(s => s.Role, s => Bearing(s.Spot));
        var taken = new List<float>();
        foreach (var role in clockwise)
        {
            var bearing = ClearBearings(homes[role]).FirstOrDefault(b => dashes.All(d => MathF.Abs(Cross(d.Along, OnCompass(b) - d.From)) >= ClearOfDash)
                                                                          && taken.All(t => Apart(t, b) >= EdgeSpacing), homes[role]);
            taken.Add(bearing);
            yield return (role, OnCompass(bearing));
        }
    }

    private static IEnumerable<float> ClearBearings(float home)
    {
        for (var turn = 0f; turn <= 180f; turn += 2f)
        {
            yield return home + turn;
            yield return home - turn;
        }
    }

    protected static void MoveOn(Seat seat)
    {
        var then = seat.OnceMet;
        seat.OnceMet = null;
        then?.Invoke();
    }

    protected void Go(float time, float by, Func<IEnumerable<(PartyRole Role, Vector2 Spot)>> spots, float? at = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => world.Events.Add(time, () =>
        {
            foreach (var (role, spot) in spots()) Send(role, spot, null, at ?? time, by, NameOf(spots), file, line);
        }, file, line);

    protected void Pass(float time, float by, Func<IEnumerable<(PartyRole Dps, PartyRole Support)>> pairs, Func<PartyRole, Vector2> spotBeside, float? at = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => world.Events.Add(time, () =>
        {
            foreach (var (dps, support) in pairs())
            {
                Send(dps, spotBeside(support), support, at ?? time, by, NameOf(pairs), file, line);
                seats[(int)support].Partner = dps;
            }
        }, file, line);

    protected void Meet(float time, PartyRole dps, PartyRole support)
        => world.Events.Add(time, () =>
        {
            seats[(int)dps].Partner = support;
            seats[(int)support].Partner = dps;
        });

    private static string NameOf(Delegate positions) => positions.Method.Name.StartsWith('<') ? "" : positions.Method.Name;

    private void Send(PartyRole role, Vector2 spot, PartyRole? partner, float at, float by, string method, string file, int line)
    {
        if (world.Party.Get(role) is not { } member || !member.IsAlive()) return;
        var seat = seats[(int)role];
        ai.Order(member, new Vector3(spot.X, 0f, spot.Y), at, by, method: method, file: file, line: line);
        var dice = world.Stream("tollgate-bots");
        var (turn, off, late) = (dice.NextSingle() * MathF.Tau, dice.NextSingle() * Scatter, dice.NextSingle() * LatestStart);
        var isPlayer = ReferenceEquals(member, world.Party.Player);
        seat.Goal = isPlayer ? spot : spot + new Vector2(MathF.Cos(turn), MathF.Sin(turn)) * off;
        seat.StartsAt = world.Events.Elapsed + (isPlayer ? 0f : late);
        seat.Partner = partner ?? seat.Partner;
        seat.Steered = false;
    }

    private void Look()
    {
        foreach (var role in PerRole.All)
        {
            var seat = seats[(int)role];
            seat.Velocity = (At(role) - seat.LastSeen) / LookEvery;
            seat.LastSeen = At(role);
        }
        WatchTheFight();
        foreach (var role in PerRole.All)
        {
            if (!IsUp(role)) continue;
            FinishThePass(role);
            Steer(role);
        }
        if (world.Events.Elapsed < LastLook) world.Events.Add(LookEvery, Look);
    }

    private void FinishThePass(PartyRole role)
    {
        var seat = seats[(int)role];
        if (seat.Partner is not { } partner || NisiOf(role) is not { } mine || NisiOf(partner) != mine) return;
        seat.Partner = null;
        MoveOn(seat);
    }

    private void Steer(PartyRole role)
    {
        var seat = seats[(int)role];
        if (world.Party.Get(role) is not { } member || seat.Goal is not { } spot || world.Events.Elapsed < seat.StartsAt) return;
        var from = At(role);
        var goal = role.IsDps() && seat.Partner is { } partner && Vector2.Distance(At(partner), spot) < PartnerOffItsSpot ? At(partner) : spot;
        var toGoal = goal - from;
        var distance = toGoal.Length();
        var threats = PerRole.All.Where(other => other != role && IsUp(other) && Harmful(role, other) && Vector2.Distance(At(other), from) < NoticedWithin).ToList();
        if (distance < Arrived) return;
        var ahead = MathF.Min(LooksAhead, distance / AiManager.RunSpeed);
        var straight = toGoal / distance;
        if (Room(from, straight * AiManager.RunSpeed, ahead, threats) >= 0f)
        {
            if (seat.Steered || member.MoveDestination is not { } headed || Vector2.Distance(Flat(headed), goal) > 0.1f) Head(role, member, goal);
            seat.Steered = false;
            return;
        }
        seat.Steered = true;
        var ways = Headings.Select(turn => Rotate(straight, turn))
            .Where(way => !CutsThroughTheLine(role, from + way * 1.5f))
            .Where(way => (from + way * 1.5f).Length() < WallSpot || from.Length() >= WallSpot && Vector2.Dot(way, from) < 0f)
            .Select(way => (Way: way, Room: Room(from, way * AiManager.RunSpeed, LooksAhead, threats))).ToList();
        var clear = ways.Where(w => w.Room >= 0f).ToList();
        if (clear.Count > 0) Head(role, member, from + clear[0].Way * 1.5f);
        else if (ways.Count == 0 || Room(from, Vector2.Zero, LooksAhead, threats) >= -StandingSlack) Halt(role, member);
        else Head(role, member, from + ways.MaxBy(w => w.Room).Way * 1.5f);
    }

    private float Room(Vector2 from, Vector2 velocity, float ahead, List<PartyRole> threats)
        => threats.Count == 0 ? float.MaxValue : threats.Min(other =>
        {
            var offset = At(other) - from;
            var closing = seats[(int)other].Velocity - velocity;
            var nearest = closing.LengthSquared() < 1e-3f ? 0f : Math.Clamp(-Vector2.Dot(offset, closing) / closing.LengthSquared(), 0f, ahead);
            return (offset + closing * nearest).Length() - MathF.Min(seats[(int)other].Velocity.Length() < Standing ? ClearanceOfStanding : Clearance, offset.Length() - 0.01f);
        });

    private bool Harmful(PartyRole role, PartyRole other)
    {
        var (mine, theirs) = (NisiOf(role), NisiOf(other));
        if (mine is null && theirs is null) return AboutToTakeDifferentNisi(role, other);
        if (mine == theirs || CopyLastsToGavel(role, mine, theirs) || CopyLastsToGavel(other, theirs, mine)) return false;
        return mine is not null && theirs is not null || seats[(int)role].Partner != other;
    }

    protected virtual bool TakesAPassersByJudgment => true;

    protected virtual bool AboutToTakeDifferentNisi(PartyRole role, PartyRole other) => false;

    private bool CopyLastsToGavel(PartyRole taker, NisiLetter? held, NisiLetter? offered)
        => TakesAPassersByJudgment && world.Events.Elapsed > JudgmentCopiesLastFrom && held is null && offered == state.Judgment[taker];

    private void Head(PartyRole role, SimCharacter member, Vector2 to)
    {
        member.MoveTo(new Vector3(to.X, 0f, to.Y), AiManager.RunSpeed);
        var way = to - At(role);
        if (way.LengthSquared() > 1e-4f) seats[(int)role].Velocity = Vector2.Normalize(way) * AiManager.RunSpeed;
    }

    private void Halt(PartyRole role, SimCharacter member)
    {
        member.StopMoving();
        seats[(int)role].Velocity = Vector2.Zero;
    }

    protected bool IsUp(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive();

    protected bool Shows(PartyRole role, ushort status) => world.Party.Get(role)?.ShowsStatus(status) ?? false;

    protected NisiLetter? NisiOf(PartyRole role)
    {
        foreach (var letter in Enum.GetValues<NisiLetter>())
            if (Shows(role, StatusId.FinalDecreeNisi(letter))) return letter;
        return null;
    }

    protected Vector2 At(PartyRole role) => world.Party.Get(role) is { } member ? Flat(member.Position) : Vector2.Zero;

    protected static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    private static float Bearing(Vector2 at) => float.RadiansToDegrees(MathF.Atan2(at.X, -at.Y));

    private static Vector2 OnCompass(float bearing) => Flat(Geometry.OnCompass(bearing, EdgeRadius));

    private static float Apart(float a, float b) => MathF.Abs(MathF.IEEERemainder(a - b, 360f));

    protected static Vector2 Rotate(Vector2 v, float degrees)
    {
        var (sin, cos) = MathF.SinCos(float.DegreesToRadians(degrees));
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }
}
