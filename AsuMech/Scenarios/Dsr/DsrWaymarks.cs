using System.Collections.Generic;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;

namespace AsuMech.Scenarios.Dsr;

public enum DsrStrat { Naur, Oce, Lpdu, Kr }

// The preset the scenario puts down is the strat's: P1 has its own, Thordan's arrival swaps to the arena one.
public sealed record DsrWaymarks(IReadOnlyList<Waymark> Knights, IReadOnlyList<Waymark> Arena)
{
    public static readonly DsrWaymarks Naur = new(DsrConstants.Phase1Waymarks, DsrConstants.NaurWaymarks);
    public static readonly DsrWaymarks Oce = new(DsrConstants.OceP1Waymarks, DsrConstants.OceWaymarks);

    public static readonly DsrWaymarks Lpdu = new(DsrConstants.Phase1Waymarks, DsrConstants.LpduWaymarks);

    public static readonly DsrWaymarks Kr = new(DsrConstants.KrP1Waymarks, DsrConstants.KrWaymarks);

    public static DsrWaymarks For(DsrStrat strat) => strat switch
    {
        DsrStrat.Oce => Oce,
        DsrStrat.Lpdu => Lpdu,
        DsrStrat.Kr => Kr,
        _ => Naur,
    };

    public static DsrWaymarks Of(IReadOnlyList<IScenarioAi> strats, int? selected) =>
        selected is { } i && i < strats.Count && strats[i] is IDsrStrat strat ? strat.Waymarks : Naur;
}

public interface IDsrStrat
{
    DsrWaymarks Waymarks => DsrWaymarks.Naur;
}
