using System.Collections.Generic;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;

namespace AsuMech.Scenarios.M12s;

// A strat drawn on its own markers rather than the phase's usual set.
public interface IM12sWaymarkStrat
{
    IReadOnlyList<Waymark> Waymarks { get; }

    static IReadOnlyList<Waymark> Of(IReadOnlyList<IScenarioAi> strats, int? selectedAi, IReadOnlyList<Waymark> fallback)
        => selectedAi is { } i && i >= 0 && i < strats.Count && strats[i] is IM12sWaymarkStrat strat ? strat.Waymarks : fallback;
}
