using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// The Korean strat's index in a scenario, and where its bots stand.
internal static class UmadKr
{
    public static int Index<TScenario>() where TScenario : IScenario, new() => Index(new TScenario());

    public static int Index(IScenario scenario) => scenario.AiStrats.Select((s, i) => (s, i)).Single(p => p.s.Name == "KR · 09STOP").i;

    public static Dictionary<PartyRole, Vector2> At<TScenario>(int seed, float time, Action<object>? overrides = null) where TScenario : IScenario, new()
        => BotSpots.At<TScenario>(seed, [time], Index<TScenario>(), overrides)[time];

    // The run stops shortly after the last of the times; `read` sees the scenario with its rolls.
    public static ScenarioRun Watch<TScenario>(int seed, float[] times, Action<ScenarioProbe, TScenario, float> read, Action<object>? overrides = null) where TScenario : class, IScenario, new()
    {
        TScenario? scenario = null;
        var options = new ScenarioRunOptions
        {
            StopAt = times.Max() + 0.5f,
            WriteArtifactsOnFailure = false,
            Started = s => scenario = (TScenario)s,
            Probe = p =>
            {
                foreach (var time in times.Where(t => p.Crossed(t))) read(p, scenario!, time);
            },
        };
        if (overrides is not null) options = options with { Overrides = overrides };
        return ScenarioRun.Execute(typeof(TScenario), Index<TScenario>(), seed, options);
    }

    public static Vector2 Flat(Vector3 at) => new(at.X, at.Z);
}
