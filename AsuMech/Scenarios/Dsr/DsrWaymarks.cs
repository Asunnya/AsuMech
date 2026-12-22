using System.Collections.Generic;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;

namespace AsuMech.Scenarios.Dsr;

// From Thordan's arrival on, the preset the scenario puts down is the strat's.
public sealed record DsrWaymarks(IReadOnlyList<Waymark> Arena)
{
    public static readonly DsrWaymarks Naur = new(DsrConstants.NaurWaymarks);
    public static readonly DsrWaymarks Oce = new(DsrConstants.OceWaymarks);

    public static DsrWaymarks Of(IReadOnlyList<IScenarioAi> strats, int? selected) =>
        selected is { } i && i < strats.Count && strats[i] is IDsrStrat strat ? strat.Waymarks : Naur;
}

public interface IDsrStrat
{
    DsrWaymarks Waymarks => DsrWaymarks.Naur;
}
