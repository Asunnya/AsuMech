using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// The Korean strat's index in a scenario, and where its bots stand.
internal static class UcobKr
{
    public static int Index<TScenario>(string name = "KR") where TScenario : IScenario, new()
        => new TScenario().AiStrats.Select((s, i) => (s, i)).Single(p => p.s.Name == name).i;

    public static Dictionary<PartyRole, Vector2> At<TScenario>(int seed, float time, Action<object>? overrides = null) where TScenario : IScenario, new()
        => BotSpots.At<TScenario>(seed, [time], Index<TScenario>(), overrides)[time];

    public static Vector2 Enemy(ScenarioProbe p, uint baseId)
        => Flat(p.World.Children.OfType<SimEnemy>().First(e => e.IsActive && e.BNpcBaseId == baseId).Position);

    // The tank an enemy that isn't casting is turned to.
    public static PartyRole FacedTank(ScenarioProbe p, uint baseId)
    {
        var enemy = p.World.Children.OfType<SimEnemy>().First(e => e.IsActive && e.BNpcBaseId == baseId);
        var forward = new Vector2(MathF.Sin(enemy.Rotation), MathF.Cos(enemy.Rotation));
        return new[] { PartyRole.MainTank, PartyRole.OffTank }.MaxBy(r => Vector2.Dot(Vector2.Normalize(At(p, r) - Flat(enemy.Position)), forward));
    }

    public static PartyRole? CastTarget(ScenarioProbe p, uint baseId)
    {
        var target = p.World.Children.OfType<SimEnemy>().First(e => e.IsActive && e.BNpcBaseId == baseId).Casting.TargetId;
        return PerRole.All.Where(r => target is { } id && p.Member(r)!.GameObjectId.Equals(id)).Select(r => (PartyRole?)r).FirstOrDefault();
    }

    public static bool IsInvulnerable(ScenarioProbe p, PartyRole tank) => InvulnStatuses.Any(p.Member(tank)!.HasStatus);

    public static bool IsUnderTankLimitBreak(ScenarioProbe p, PartyRole role) => LimitBreakStatuses.Any(p.Member(role)!.HasStatus);

    private static readonly ushort[] LimitBreakStatuses = [196, 863, 864, 1931];
    private static readonly ushort[] InvulnStatuses = [82, 409, 810, 1836];

    public static Vector2 At(ScenarioProbe p, PartyRole role) => Flat(p.Member(role)!.Position);

    public static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    // Degrees clockwise from north.
    public static float Bearing(Vector2 at) => (MathF.Atan2(at.X, -at.Y) * 180f / MathF.PI + 360f) % 360f;

    public static float AngleBetween(float a, float b)
    {
        var d = MathF.Abs(a - b) % 360f;
        return d > 180f ? 360f - d : d;
    }
}
