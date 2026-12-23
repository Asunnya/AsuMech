using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.SimObjects;

namespace AsuMech.Multiplayer;

// The steps a strat decides from where everyone stands as they come up. The host decides for every
// seat; a peer's bot walks the host's answer, its own copy of the party being a delivery late.
public sealed class LivePlan
{
    private const int MaxStepsPerUpdate = 64;

    private readonly bool decidedByHost;
    private readonly List<LivePlanStep> unsent = [];

    private LivePlan(bool decidedByHost) => this.decidedByHost = decidedByHost;

    public static LivePlan Own() => new(false);
    public static LivePlan FromHost() => new(true);

    // `at` is the step's time literal, so every client names it alike; `sprint` as the step's own.
    public IAiMove Decide(float at, Func<IAiMove> decide, bool sprint = false)
    {
        if (decidedByHost) return AiMove.Create(new Vector2?[8]).NaturalOrder();
        var move = decide();
        var spots = Enumerable.Range(0, 8).Select(slot => move[slot]).ToArray();
        if (spots.Any(s => s is not null))
            unsent.Add(new LivePlanStep(at, spots.Select(s => s?.X).ToArray(), spots.Select(s => s?.Y).ToArray(), sprint));
        return move;
    }

    public LivePlanUpdateMessage? TakeUpdate()
    {
        if (unsent.Count == 0) return null;
        var update = new LivePlanUpdateMessage([.. unsent]);
        unsent.Clear();
        return update;
    }

    public void Apply(LivePlanUpdateMessage update, SimWorld world, float jitter)
    {
        if (!decidedByHost) return;
        var ai = new AiManager(world);
        foreach (var step in NetGuard.Cap(update.Steps, MaxStepsPerUpdate))
        {
            if (step is not { X.Length: 8, Z.Length: 8 } || !NetGuard.IsFinite(step.At)) continue;
            var spots = step.X.Zip(step.Z, (x, z) => NetGuard.TryPosition(x, 0f, z) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray();
            ai.Move(0f, () => AiMove.Create(spots).NaturalOrder(), jitter, sprint: step.Sprint, at: step.At);
        }
    }
}
