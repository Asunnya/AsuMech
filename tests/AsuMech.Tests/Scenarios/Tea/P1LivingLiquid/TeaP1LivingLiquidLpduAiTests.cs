using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Tea;
using AsuMech.Scenarios.Tea.P1LivingLiquid;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TeaP1LivingLiquidLpduAiTests
{
    private const int Apt = 0;

    // The second tornadoes open north, so north is -Z.
    private static Dictionary<PartyRole, float> SouthOfTheBossAtTheThrottles(int strat, int seed)
    {
        var south = new Dictionary<PartyRole, float>();
        var run = ScenarioRun.Execute(typeof(TeaP1LivingLiquidScenario), strat, seed, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            StopAt = 103f,
            Overrides = o => ((TeaP1LivingLiquidStateOverrides)o).SecondTornadoesOpenSide = 0,
            Probe = p =>
            {
                if (!p.Crossed(102.9f)) return;
                var boss = p.World.Children.OfType<SimEnemy>().First(e => e.IsActive && e.BNpcBaseId == TeaConstants.BNpcBaseId.LivingLiquid);
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member) south[role] = member.Position.Z - boss.Position.Z;
            },
        });
        Assert.That(run.Passed, run.ToString);
        return south;
    }

    [TestCase(3)]
    [TestCase(11)]
    public void OnlyTheMainTankRegenHealerAndCasterStackNorthForTheThrottles(int seed)
    {
        var south = SouthOfTheBossAtTheThrottles(TeaLpduStratTests.StratOf(typeof(TeaP1LivingLiquidScenario)), seed);
        Assert.Multiple(() =>
        {
            foreach (var (role, z) in south)
                Assert.That(z, role is MainTank or RegenHealer or CasterDps ? Is.LessThan(0f) : Is.GreaterThan(0f), role.ToString());
        });
    }

    [Test]
    public void TheNaStratKeepsTheOffTankNorth()
        => Assert.That(SouthOfTheBossAtTheThrottles(Apt, 3)[OffTank], Is.LessThan(0f));
}
