using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// The Korean strat of an AAC Heavyweight scenario: its index, and where its bots stand.
internal static class KrAac
{
    public static int Index<TScenario>() where TScenario : IScenario, new()
        => new TScenario().AiStrats.Select((s, i) => (s, i)).Single(p => p.s is { Name: "KR · 09STOP", Group: "KR" }).i;

    public static Dictionary<PartyRole, Vector2> At<TScenario>(int seed, float time, Action<object>? overrides = null) where TScenario : IScenario, new()
        => BotSpots.At<TScenario>(seed, [time], Index<TScenario>(), overrides)[time];

    public static NegativeRun<TScenario> Kr<TScenario>(PartyRole role) where TScenario : IScenario, new()
        => NegativeRun.Negative<TScenario>(role, Index<TScenario>());

    public static void Stands(this Dictionary<PartyRole, Vector2> spots, PartyRole role, float x, float z, float within = 1f)
        => Assert.That(Vector2.Distance(spots[role], new Vector2(x, z)), Is.LessThan(within), $"{role} stood at {spots[role]}, not ({x}, {z})");
}
