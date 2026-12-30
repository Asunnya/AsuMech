using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AsuMech.Core;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Core.Native.Interfaces;

namespace AsuMech.Scenarios.Top.P3Intermission;

public sealed class TopP3IntermissionAi(TopP3IntermissionAi.Layout layout, bool automarkers) : IScenarioAi<TopP3IntermissionState>
{
    public string Name => automarkers ? $"{layout.Name} (automarkers)" : layout.Name;

    public readonly record struct Exit(float LeaveAt, float SouthwardSortStep = 0f, bool RoundsTheMiddle = false);

    public sealed record Layout(
        string Name, PartyRole[] Conga,
        float[] SpreadHomes, float[] PairHomes,
        Exit Spreads, Exit Stacks, Exit Unmarked,
        float CrossingDeparture = 0f, float UnhurriedDeparture = 0f,
        float SpreadCountOffStep = 0f, float StackCountOffStep = 0f);

    private const float MovePrompt = 0.3f;

    private const float CongaRow = 10.8f;
    private const float CongaGap = 2.6f;
    private const float DepartureSpread = 0.5f;
    private const float CrossingRadius = 8f;
    private const float SortOutOfTheCongaAt = 10.6f;
    private const float CountOffAt = 10.2f;
    private const float HoldTheCountFor = 1f;
    private static readonly Vector2 AroundTheMiddle = new(8f, 3f);

    private const float Wall = 19f;
    private const float UnderTheOuterRing = 15.4f;
    private const float HandEdge = 38f;
    private const float InsideTheHand = 14f;
    private const float TuckRadius = 16.2f;
    private const float PartnerInset = 0.5f;
    private const float ClockRadius = 10f;

    private static readonly Dictionary<PartyRole, float> ClockSpots = new()
    {
        [PartyRole.MainTank] = 0f, [PartyRole.PhysRangedDps] = 45f, [PartyRole.ShieldHealer] = 90f, [PartyRole.MeleeDpsB] = 135f,
        [PartyRole.OffTank] = 180f, [PartyRole.MeleeDpsA] = 225f, [PartyRole.RegenHealer] = 270f, [PartyRole.CasterDps] = 315f,
    };

    private readonly record struct Plan(PartyRole Role, float Home, float Edge, float Tuck, float Inset, Exit Exit);

    private TopP3IntermissionState state = null!;
    private Rng noise = null!;
    private AiManager ai = null!;
    private readonly Dictionary<PartyRole, Vector2> planned = new();

    public void Run(TopP3IntermissionState s, SimWorld world)
    {
        state = s;
        noise = new Rng(state.BotSeed);
        ai = new AiManager(world);
        planned.Clear();

        LineUpInTheConga(0.5f);
        if (CountsOffWithoutMarkers) StepForwardOrBackByDebuff();
        foreach (var plan in Plans())
        {
            var atHome = HeadHomeToTheWall(LeaveTheConga(plan) + Stagger(), plan);
            HugTheFirstHandsEdge(MathF.Max(14.4f, atHome), plan);
            DuckUnderTheOuterRing(19.5f, plan);
            BackToTheWall(21.8f, plan);
            TuckIntoTheBlownHand(27.3f, plan);
            TakeTheHelloWorldClockSpot(30.1f + Stagger(), plan);
        }

        if (!automarkers) return;
        ai.Automarker(10.5f, IntermissionMarkers);
        ai.Automarker(29.5f, () => new Dictionary<PartyRole, Sign>());
    }

    private bool CountsOffWithoutMarkers => !automarkers && (layout.SpreadCountOffStep != 0f || layout.StackCountOffStep != 0f);

    private float LeaveTheConga(Plan plan)
    {
        if (plan.Exit.SouthwardSortStep != 0f) StepOutOfTheConga(plan.Role, plan.Exit.SouthwardSortStep);
        var leaveAt = plan.Exit.LeaveAt + (CrossesTheMiddle(plan) ? layout.CrossingDeparture : layout.UnhurriedDeparture);
        return CountsOffWithoutMarkers ? MathF.Max(leaveAt, CountOffAt + HoldTheCountFor) : leaveAt;
    }

    private void StepForwardOrBackByDebuff()
    {
        foreach (var role in layout.Conga)
        {
            var step = state.Spreads.Contains(role) ? -layout.SpreadCountOffStep : state.Stacks.Contains(role) ? layout.StackCountOffStep : 0f;
            if (step == 0f) continue;
            var spot = planned[role] + new Vector2(0f, step);
            ai.Move(CountOffAt, () => AiMove.Single(role, spot));
            planned[role] = spot;
        }
    }

    private bool CrossesTheMiddle(Plan plan)
    {
        var from = planned[plan.Role];
        var segment = TopCompass.Point(Wall, plan.Home) - from;
        var along = Math.Clamp(-Vector2.Dot(from, segment) / segment.LengthSquared(), 0f, 1f);
        return (from + segment * along).Length() < CrossingRadius;
    }

    private Dictionary<PartyRole, Sign> IntermissionMarkers()
    {
        var marks = new Dictionary<PartyRole, Sign>();
        Sign[] spreadSigns = [Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4];
        Sign[] stackSigns = [Sign.Bind1, Sign.Bind2];
        Sign[] unmarkedSigns = [Sign.Ignore1, Sign.Ignore2];
        var spreads = layout.Conga.Where(role => state.Spreads.Contains(role)).ToList();
        var stacks = layout.Conga.Where(role => state.Stacks.Contains(role)).ToList();
        var unmarked = layout.Conga.Where(role => state.Unmarked.Contains(role)).ToList();
        for (var i = 0; i < spreads.Count && i < spreadSigns.Length; i++) marks[spreads[i]] = spreadSigns[i];
        for (var i = 0; i < stacks.Count && i < stackSigns.Length; i++) marks[stacks[i]] = stackSigns[i];
        for (var i = 0; i < unmarked.Count && i < unmarkedSigns.Length; i++) marks[unmarked[i]] = unmarkedSigns[i];
        return marks;
    }

    private float Stagger() => noise.NextFloat(0f, DepartureSpread);

    private void LineUpInTheConga(float time)
    {
        for (var slot = 0; slot < layout.Conga.Length; slot++)
        {
            var role = layout.Conga[slot];
            var spot = new Vector2((slot - 3.5f) * CongaGap, CongaRow);
            ai.Move(time + MovePrompt, () => AiMove.Single(role, spot));
            planned[role] = spot;
        }
    }

    private void StepOutOfTheConga(PartyRole role, float southwards)
    {
        var spot = planned[role] + new Vector2(0f, southwards);
        ai.Move(SortOutOfTheCongaAt + MovePrompt, () => AiMove.Single(role, spot));
        planned[role] = spot;
    }

    private float HeadHomeToTheWall(float time, Plan plan, [CallerLineNumber] int line = 0)
    {
        var home = TopCompass.Point(Wall, plan.Home);
        if (!plan.Exit.RoundsTheMiddle) return GoAlong(time, plan.Role, [home], 0.2f, line);
        var aroundTheMiddle = AroundTheMiddle with { X = MathF.Sign(home.X) * AroundTheMiddle.X };
        return GoAlong(time, plan.Role, [aroundTheMiddle, home], 0.2f, line);
    }

    private void HugTheFirstHandsEdge(float time, Plan plan, [CallerLineNumber] int line = 0)
        => GoAlong(time, plan.Role, Arc(Wall, plan.Home, plan.Edge), 0f, line);

    private void DuckUnderTheOuterRing(float time, Plan plan, [CallerLineNumber] int line = 0)
        => GoAlong(time, plan.Role, [TopCompass.Point(UnderTheOuterRing, plan.Edge)], 0f, line);

    private void BackToTheWall(float time, Plan plan, [CallerLineNumber] int line = 0)
        => GoAlong(time, plan.Role, [TopCompass.Point(Wall, plan.Edge)], 0f, line);

    private void TuckIntoTheBlownHand(float time, Plan plan, [CallerLineNumber] int line = 0)
        => GoAlong(time, plan.Role, [TopCompass.Point(TuckRadius - plan.Inset, plan.Tuck)], 0f, line);

    private void TakeTheHelloWorldClockSpot(float time, Plan plan, [CallerLineNumber] int line = 0)
        => GoAlong(time, plan.Role, [TopCompass.Point(ClockRadius, plan.Tuck), .. Arc(ClockRadius, plan.Tuck, ClockSpots[plan.Role])], 0.2f, line);

    private IEnumerable<Plan> Plans()
    {
        var spreads = layout.Conga.Where(role => state.Spreads.Contains(role)).ToList();
        for (var i = 0; i < spreads.Count; i++)
            yield return PlanFor(spreads[i], layout.SpreadHomes[i], 0f, layout.Spreads);
        var stacks = layout.Conga.Where(role => state.Stacks.Contains(role)).ToList();
        var unmarked = layout.Conga.Where(role => state.Unmarked.Contains(role)).ToList();
        for (var i = 0; i < layout.PairHomes.Length; i++)
        {
            yield return PlanFor(stacks[i], layout.PairHomes[i], 0f, layout.Stacks);
            yield return PlanFor(unmarked[i], layout.PairHomes[i], PartnerInset, layout.Unmarked);
        }
    }

    private Plan PlanFor(PartyRole role, float home, float inset, Exit exit)
    {
        var hand = state.SetSpots(0).Select(TopP3IntermissionState.SpotBearing).MinBy(bearing => MathF.Abs(TopCompass.Turn(bearing, home)));
        var side = MathF.Sign(TopCompass.Turn(hand, home));
        return new Plan(role, home, hand + side * HandEdge, hand + side * InsideTheHand, inset, exit);
    }

    private float GoAlong(float time, PartyRole role, IEnumerable<Vector2> waypoints, float jitter, int line)
    {
        var from = planned[role];
        var step = time + MovePrompt;
        foreach (var waypoint in waypoints)
        {
            ai.Move(time + MovePrompt, () => AiMove.Single(role, waypoint), jitter, at: step, line: line);
            time += Vector2.Distance(from, waypoint) / AiManager.RunSpeed + 0.05f;
            from = waypoint;
        }
        planned[role] = from;
        return time;
    }

    private static List<Vector2> Arc(float radius, float from, float to)
    {
        var turn = TopCompass.Turn(from, to);
        var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(turn) / 20f));
        return Enumerable.Range(1, steps).Select(i => TopCompass.Point(radius, from + turn * i / steps)).ToList();
    }

    public static readonly Layout Na = new(
        "NA",
        [
            PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MainTank,
            PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.ShieldHealer,
        ],
        SpreadHomes: [270f, 330f, 30f, 90f], PairHomes: [204f, 156f],
        Spreads: new Exit(10.5f), Stacks: new Exit(11.1f), Unmarked: new Exit(12.9f),
        CrossingDeparture: 0.5f, UnhurriedDeparture: 2f,
        SpreadCountOffStep: 3.3f, StackCountOffStep: 2.7f);

    public static readonly Layout Lpdu = new(
        "LPDU",
        [
            PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MainTank, PartyRole.RegenHealer,
            PartyRole.ShieldHealer, PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.CasterDps,
        ],
        SpreadHomes: [270f, 210f, 150f, 90f], PairHomes: [336f, 24f],
        Spreads: new Exit(12.5f, SouthwardSortStep: 2.5f),
        Stacks: new Exit(11.1f, SouthwardSortStep: -2.5f, RoundsTheMiddle: true),
        Unmarked: new Exit(11.5f, RoundsTheMiddle: true));

    public static readonly Layout Kr = Lpdu with { Name = TopKr.Name, Conga = TopKr.Priority };
}
