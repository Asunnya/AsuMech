using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using NUnit.Framework;

namespace AsuMech.Tests;

// Where every seat stands at each of the given times, everyone following the strat.
internal static class BotSpots
{
    public static Dictionary<float, Dictionary<PartyRole, Vector2>> At<TScenario>(int seed, float[] times, int strat = 0, Action<object>? overrides = null)
        where TScenario : IScenario
    {
        var spots = new Dictionary<float, Dictionary<PartyRole, Vector2>>();
        var options = new ScenarioRunOptions
        {
            StopAt = times.Max() + 0.5f,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                foreach (var time in times.Where(t => p.Crossed(t)))
                    spots[time] = PerRole.All.ToDictionary(r => r, r => new Vector2(p.Member(r)!.Position.X, p.Member(r)!.Position.Z));
            },
        };
        if (overrides is not null) options = options with { Overrides = overrides };
        var run = ScenarioRun.Execute(typeof(TScenario), strat, seed, options);
        Assert.That(run.Failure, Is.Null);
        return spots;
    }
}
