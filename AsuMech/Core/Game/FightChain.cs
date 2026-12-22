using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Ai;
using AsuMech.Scenarios;

namespace AsuMech.Core.Game;

// Run to end: a fight played as one run, its scenarios back to back in the fight's order.
public static class FightChain
{
    // The run that opens the fight `p` is in; null when none of its scenarios can be played this way.
    public static RunScenarioParams? First(ScenarioCatalog catalog, RunScenarioParams p)
        => First(catalog.FightOf(p.Scenario.Phase.Zone), p);

    // The run that follows `p` in its fight; null once the fight is over.
    public static RunScenarioParams? Next(ScenarioCatalog catalog, RunScenarioParams p)
        => Next(catalog.FightOf(p.Scenario.Phase.Zone), p);

    // The same over any stretch of the fight, such as one phase's parts.
    public static RunScenarioParams? First(IReadOnlyList<IScenario> chain, RunScenarioParams p)
        => FirstPlayable(chain, p, continued: false);

    public static RunScenarioParams? Next(IReadOnlyList<IScenario> fight, RunScenarioParams p)
    {
        var index = IndexOf(fight, p.Scenario);
        return index < 0 ? null : FirstPlayable(fight.Skip(index + 1), p, continued: true);
    }

    // Strats of different scenarios are different objects: the one carrying on `played` has the
    // name picked at the start, else its own name, else one of either's family, else its group, else
    // it is the scenario's default.
    public static int? StratFor(IScenario scenario, IScenarioAi? played, string? picked = null)
    {
        if (played is null) return null;
        var strats = scenario.AiStrats;
        if (strats.Count == 0) return null;
        foreach (var name in new[] { picked, played.Name })
            for (var i = 0; i < strats.Count; i++)
                if (name is not null && strats[i].Name == name) return i;
        foreach (var name in new[] { picked, played.Name })
            if (name is not null && ClosestOfFamily(strats, Family(name)) is { } kin) return kin;
        if (played.Group is { } group)
            for (var i = 0; i < strats.Count; i++)
                if (strats[i].Group == group) return i;
        return 0;
    }

    // "OCE (PF)", "OCE (Easthogg)" and "OCE" are one family; its plain strat goes before a variant.
    private static string Family(string name)
        => name.LastIndexOf(" (") is var at and > 0 && name.EndsWith(')') ? Family(name[..at]) : name;

    private static int? ClosestOfFamily(IReadOnlyList<IScenarioAi> strats, string family)
    {
        int? variant = null;
        for (var i = 0; i < strats.Count; i++)
        {
            if (strats[i].Name == family) return i;
            if (variant is null && Family(strats[i].Name) == family) variant = i;
        }
        return variant;
    }

    private static RunScenarioParams? FirstPlayable(IEnumerable<IScenario> scenarios, RunScenarioParams p, bool continued)
    {
        var played = Strat(p);
        var picked = p.ChainStrat ?? played?.Name;
        foreach (var scenario in scenarios)
        {
            if (!scenario.InWholeRun) continue;
            if (played is null)
            {
                if (p.SelectedAi is null && scenario.SupportsSolo)
                    return p with { Scenario = scenario, SelectedAi = null, Continued = continued };
                continue;
            }
            if (StratFor(scenario, played, picked) is { } strat)
                return p with { Scenario = scenario, SelectedAi = strat, Continued = continued, ChainStrat = picked };
        }
        return null;
    }

    private static IScenarioAi? Strat(RunScenarioParams p)
        => p.SelectedAi is { } i && i >= 0 && i < p.Scenario.AiStrats.Count ? p.Scenario.AiStrats[i] : null;

    private static int IndexOf(IReadOnlyList<IScenario> fight, IScenario scenario)
    {
        for (var i = 0; i < fight.Count; i++)
            if (ReferenceEquals(fight[i], scenario)) return i;
        return -1;
    }
}
