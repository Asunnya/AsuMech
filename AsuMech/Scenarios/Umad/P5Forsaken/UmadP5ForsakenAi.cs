using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Umad.P5Forsaken.UmadP5ForsakenScenario;

namespace AsuMech.Scenarios.Umad.P5Forsaken;

public sealed class UmadP5ForsakenAi : IScenarioAi<UmadP5ForsakenState>
{
    private const float OnTheBossEdge = 9.5f;
    private const float LeaveAfterThePuddleShows = 0.5f;
    private const float SecondLegAfter = 1.35f;

    public static UmadP5ForsakenAi Standard => new("Standard", "NA", new Vector2(0f, 9.7f), [new(-7f, 6.8f), new(-7.2f, -6.7f), new(6.8f, -6.6f), new(6.6f, 7.2f)]);
    public static UmadP5ForsakenAi Lpdu => new("EU · LPDU", "EU", new Vector2(0f, 9.5f), [new(-7f, 7f), new(-7.5f, -7.1f), new(7.4f, -6.4f), new(7.4f, 6.4f)]);
    public static UmadP5ForsakenAi Yan => new("Yan", "JP", new Vector2(7.4f, -7.4f), [new(7.4f, 7.4f), new(-7.4f, 7.4f), new(-7.4f, -7.4f), new(6.8f, -7.4f)]);
    public static UmadP5ForsakenAi Kr => new("KR · 09STOP", "KR", new Vector2(-6.5f, 6.5f), [new(-6.5f, -6.5f), new(6.5f, -6.5f), new(6.5f, 6.5f), new(-6.5f, 6.5f)]);

    private readonly Vector2 start;
    private readonly Vector2[] stacks;

    private UmadP5ForsakenAi(string name, string group, Vector2 start, Vector2[] stacks)
    {
        Name = name;
        Group = group;
        this.start = start;
        this.stacks = stacks;
    }

    public string Name { get; }
    public string Group { get; }

    public void Run(UmadP5ForsakenState state, SimWorld world)
    {
        var ai = new AiManager(world);
        ai.Move(1.5f, () => AiMove.All(start), arrivalTime: 9f);
        for (var i = 0; i < UmadP5ForsakenState.Sets; i++)
        {
            var set = i;
            var from = set == 0 ? start : stacks[set - 1];
            var leaveAt = CirclesAt[set] + LeaveAfterThePuddleShows;
            if (Vector2.Distance(from, stacks[set]) > OnTheBossEdge)
            {
                ai.Move(leaveAt, () => RoundTheMiddlePoolOnTheWayTo(from, stacks[set]));
                leaveAt += SecondLegAfter;
            }
            ai.Move(leaveAt, () => StackAtTheNextMarkerClockwise(set));
        }
    }

    private static IAiMove RoundTheMiddlePoolOnTheWayTo(Vector2 from, Vector2 to) => AiMove.All(OnTheBossEdge * Vector2.Normalize(from + to));

    private IAiMove StackAtTheNextMarkerClockwise(int set) => AiMove.All(stacks[set]);
}
