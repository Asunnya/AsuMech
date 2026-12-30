using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// The Korean strat's index in a scenario, and where its bots stand.
internal static class DsrKr
{
    public static int Index<TScenario>() where TScenario : IScenario, new()
        => new TScenario().AiStrats.Select((s, i) => (s, i)).Single(p => p.s.Name.StartsWith("KR")).i;

    public static Dictionary<PartyRole, Vector2> At<TScenario>(int seed, float time, Action<object>? overrides = null) where TScenario : IScenario, new()
        => BotSpots.At<TScenario>(seed, [time], Index<TScenario>(), overrides)[time];

    public static Dictionary<float, Dictionary<PartyRole, Vector2>> At<TScenario>(int seed, float[] times, Action<object>? overrides = null) where TScenario : IScenario, new()
        => BotSpots.At<TScenario>(seed, times, Index<TScenario>(), overrides);

    // 0 = north, 90 = east.
    public static float Bearing(Vector2 at) => (MathF.Atan2(at.X, -at.Y) * 180f / MathF.PI + 360f) % 360f;

    public static float Between(float a, float b) => MathF.Abs(((a - b) % 360f + 540f) % 360f - 180f);
}
