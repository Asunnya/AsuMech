using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;

namespace AsuMech;

// What the main window has set up for the next Start. Strat is null when the selected region has
// no strat to run.
public sealed record ScenarioSelection(IScenario Scenario, int? Strat, int Waymark, int? Seed, PartyRole? RoleOverride)
{
    // A scenario without strats plays the same whatever index the session names.
    public int? SessionStrat => Scenario.AiStrats.Count == 0 ? 0 : Strat;
}
