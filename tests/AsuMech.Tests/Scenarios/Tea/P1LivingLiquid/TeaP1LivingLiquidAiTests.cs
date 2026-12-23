using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.P1LivingLiquid;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// Both tornado Ts open north: tornadoes at (-15,0), (15,0) and (0,15). Read with the closed end up, as the
// guide draws it, the (0,15) one is the guide's north puddle, (15,0) its west and (-15,0) its east.
public class TeaP1LivingLiquidAiTests
{
    private const int Tuufless = 1;
    private static readonly Vector2 GuideNorthPuddle = new(0f, 15f);
    private static readonly Vector2 GuideWestPuddle = new(15f, 0f);
    private static readonly Vector2 GuideEastPuddle = new(-15f, 0f);

    private static (Dictionary<PartyRole, Vector2> Party, Vector2 LivingLiquid) SpotsAt(float time, int seed)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var livingLiquid = Vector2.Zero;
        var run = ScenarioRun.Execute(typeof(TeaP1LivingLiquidScenario), Tuufless, seed, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            StopAt = time + 0.5f,
            Overrides = o =>
            {
                var overrides = (TeaP1LivingLiquidStateOverrides)o;
                overrides.FirstTornadoesOpenSide = 0;
                overrides.SecondTornadoesOpenSide = 0;
            },
            Probe = p =>
            {
                if (!p.Crossed(time)) return;
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
                var boss = p.World.Children.OfType<AsuMech.Core.SimObjects.SimEnemy>()
                    .First(e => e.IsActive && e.BNpcBaseId == AsuMech.Scenarios.Tea.TeaConstants.BNpcBaseId.LivingLiquid);
                livingLiquid = new Vector2(boss.Position.X, boss.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return (at, livingLiquid);
    }

    private static PartyRole ClosestTo(Dictionary<PartyRole, Vector2> at, Vector2 puddle)
        => at.MinBy(kv => Vector2.Distance(kv.Value, puddle)).Key;

    [TestCase(3)]
    [TestCase(11)]
    public void TuuflessHealersAndTheMainTankBaitTheFirstPuddles(int seed)
    {
        var (at, _) = SpotsAt(37.4f, seed);
        Assert.Multiple(() =>
        {
            Assert.That(ClosestTo(at, GuideNorthPuddle), Is.EqualTo(MainTank), "north puddle");
            Assert.That(ClosestTo(at, GuideWestPuddle), Is.EqualTo(RegenHealer), "west puddle");
            Assert.That(ClosestTo(at, GuideEastPuddle), Is.EqualTo(ShieldHealer), "east puddle");
        });
    }

    [TestCase(3)]
    [TestCase(11)]
    public void TuuflessThrottleStacksPutTanksAndRangedNorth(int seed)
    {
        var (at, livingLiquid) = SpotsAt(102.9f, seed);
        Assert.Multiple(() =>
        {
            foreach (var role in new[] { MainTank, OffTank, PhysRangedDps, CasterDps })
                Assert.That(at[role].Y, Is.GreaterThan(livingLiquid.Y), $"{role} on the north puddle's side");
            foreach (var role in new[] { RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB })
                Assert.That(at[role].Y, Is.LessThan(livingLiquid.Y), $"{role} on the open side");
        });
    }

    [TestCase(3)]
    [TestCase(11)]
    public void TuuflessMeleeAndTheMainTankBaitTheLastPuddles(int seed)
    {
        var (at, _) = SpotsAt(114.1f, seed);
        Assert.Multiple(() =>
        {
            Assert.That(ClosestTo(at, GuideNorthPuddle), Is.EqualTo(MainTank), "north puddle");
            Assert.That(ClosestTo(at, GuideWestPuddle), Is.EqualTo(MeleeDpsA), "west puddle");
            Assert.That(ClosestTo(at, GuideEastPuddle), Is.EqualTo(MeleeDpsB), "east puddle");
        });
    }

    [Test]
    public void SecondProteanConesStayOffWhoeverStandsBehindTheirTarget()
    {
        const float coneHalfAngle = 15f;
        foreach (var seed in Enumerable.Range(1, 30).Append(521880245))
        {
            var gaps = new List<(PartyRole Near, PartyRole Behind, float Degrees)>();
            var run = ScenarioRun.Execute(typeof(TeaP1LivingLiquidScenario), Tuufless, seed, new ScenarioRunOptions
            {
                StopAt = 109f,
                Probe = p =>
                {
                    if (!p.Crossed(107.95f)) return;
                    var boss = p.World.Children.OfType<AsuMech.Core.SimObjects.SimEnemy>()
                        .First(e => e.IsActive && e.BNpcBaseId == AsuMech.Scenarios.Tea.TeaConstants.BNpcBaseId.LivingLiquid).Position;
                    float Heading(PartyRole role) => MathF.Atan2(p.Member(role)!.Position.X - boss.X, p.Member(role)!.Position.Z - boss.Z);
                    foreach (var near in new[] { MainTank, OffTank, MeleeDpsA, MeleeDpsB })
                    foreach (var behind in new[] { RegenHealer, ShieldHealer, PhysRangedDps, CasterDps })
                        gaps.Add((near, behind, float.RadiansToDegrees(MathF.Abs(MathF.IEEERemainder(Heading(near) - Heading(behind), MathF.Tau)))));
                },
            });
            Assert.That(run.Passed, run.ToString);
            Assert.That(gaps, Has.Count.EqualTo(16));
            var tightest = gaps.MinBy(g => g.Degrees);
            Assert.That(tightest.Degrees, Is.GreaterThan(coneHalfAngle + 1.5f), $"seed {seed}: {tightest}");
        }
    }
}
