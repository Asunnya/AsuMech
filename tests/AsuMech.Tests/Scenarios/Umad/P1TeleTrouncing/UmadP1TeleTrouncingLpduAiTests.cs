using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Umad.P1TeleTrouncing;
using static AsuMech.Core.Game.Party.PartyRole;
using Scenario = AsuMech.Scenarios.Umad.P1TeleTrouncing.UmadP1TeleTrouncingScenario;

namespace AsuMech.Tests;

// The formation is read just before Flagrant Fire, once everyone has walked to it.
public class UmadP1TeleTrouncingLpduAiTests
{
    private const float FormationSettled = 41.2f;
    private static readonly int Lpdu = new Scenario().AiStrats.Select(a => a.Name).ToList().IndexOf("EU · LPDU");

    [TestCase(true, PhysRangedDps, 90f)]
    [TestCase(true, CasterDps, 0f)]
    [TestCase(true, RegenHealer, 180f)]
    [TestCase(false, RegenHealer, 270f)]
    [TestCase(false, ShieldHealer, 180f)]
    [TestCase(false, PhysRangedDps, 0f)]
    public void TheTeleportedRoleSpreadsOneCardinalClockwise(bool dpsConfused, PartyRole role, float bearing)
    {
        var at = Formation(dpsConfused, fireIsStack: false);
        Assert.That(at[role].Length(), Is.GreaterThan(12f), $"{role} at {at[role]}");
        Assert.That(AngleBetween(Bearing(at[role]), bearing), Is.LessThan(65f), $"{role} at {at[role]}");
    }

    // A real lightning lane can push a near spot away, so each role must sit on its intercard in at least one lane layout.
    [Test]
    public void TanksAndMeleesSpreadOnTheIntercardsNearTheBoss()
    {
        var intercards = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = new(-5f, 5f), [OffTank] = new(5f, 5f), [MeleeDpsA] = new(-5f, -5f), [MeleeDpsB] = new(5f, -5f),
        };
        var closest = intercards.Keys.ToDictionary(r => r, _ => float.MaxValue);
        foreach (var offset in new[] { 0, 1 })
            foreach (var flipped in new[] { false, true })
            {
                var at = Formation(dpsConfused: false, fireIsStack: false, player: CasterDps, offset, flipped);
                foreach (var (role, spot) in intercards)
                    closest[role] = MathF.Min(closest[role], Vector2.Distance(at[role], spot));
            }
        foreach (var (role, distance) in closest)
            Assert.That(distance, Is.LessThan(1.5f), role.ToString());
    }

    [Test]
    public void DpsStackNorthAndSupportsSouth()
    {
        var at = Formation(dpsConfused: true, fireIsStack: true);
        foreach (var role in PerRole.All)
            Assert.That(at[role].Y, role.IsDps() ? Is.LessThan(0f) : Is.GreaterThan(0f), $"{role} at {at[role]}");
    }

    private static Dictionary<PartyRole, Vector2> Formation(bool dpsConfused, bool fireIsStack, PartyRole player = MainTank,
        int? thunderOffset = null, bool? thunderFlipped = null)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(Scenario), Lpdu, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o =>
            {
                var overrides = (UmadP1TeleTrouncingStateOverrides)o;
                overrides.DpsGetsConfused = dpsConfused;
                overrides.FireIsStack = fireIsStack;
                overrides.ThunderRealOffset = thunderOffset;
                overrides.ThunderOrientationFlipped = thunderFlipped;
            },
            Probe = p =>
            {
                if (!p.Crossed(FormationSettled)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString());
        return at;
    }

    private static float Bearing(Vector2 p) => (MathF.Atan2(p.X, -p.Y) * 180f / MathF.PI + 360f) % 360f;

    private static float AngleBetween(float a, float b) => MathF.Abs(((a - b) % 360f + 540f) % 360f - 180f);
}
