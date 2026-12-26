using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using static AsuMech.Tests.FruP3Tab;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// LPDU splits the pairs R1 > M1 > M2 > R2 (10s fires, first takes south-west) and H1 > MT > OT > H2
// (30s fires, first takes north-west), where NA puts R2 and H2 first.
public class FruP3UltimateRelativityLpduPriorityTests
{
    private static readonly int Lpdu = new FruP3OracleOfDarknessScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai.Name == "EU · LPDU")
        .index;

    private static readonly Dictionary<PartyRole, RelativityDebuff> Debuffs = new()
    {
        [MeleeDpsA] = RelativityDebuff.ShortDps,
        [CasterDps] = RelativityDebuff.ShortDps,
        [MeleeDpsB] = RelativityDebuff.MediumDps,
        [PhysRangedDps] = RelativityDebuff.LongDps,
        [MainTank] = RelativityDebuff.LongSupport,
        [ShieldHealer] = RelativityDebuff.LongSupport,
        [OffTank] = RelativityDebuff.MediumSupport,
        [RegenHealer] = RelativityDebuff.ShortSupport,
    };

    [Test]
    public void TheCasterAndTheShieldHealerYieldTheWestHourglass()
    {
        var firstFire = Capture(FruP3OracleOfDarknessState.UltimateRelativityRolls.FireAt(0) - 0.05f);
        var thirdFire = Capture(FruP3OracleOfDarknessState.UltimateRelativityRolls.FireAt(2) - 0.05f);
        Assert.Multiple(() =>
        {
            Assert.That(Clock(firstFire[MeleeDpsA]), Is.EqualTo(5), "M1 south-west");
            Assert.That(Clock(firstFire[CasterDps]), Is.EqualTo(3), "R2 south-east");
            Assert.That(Clock(thirdFire[MainTank]), Is.EqualTo(7), "MT north-west");
            Assert.That(Clock(thirdFire[ShieldHealer]), Is.EqualTo(1), "H2 north-east");
        });
    }

    [Test]
    public void LpduIsTheLastStratAndKeepsItsMenuName()
    {
        var last = new FruP3OracleOfDarknessScenario().AiStrats[^1];
        Assert.That((last.Name, last.Group), Is.EqualTo(("EU · LPDU", "EU")));
    }

    private static int Clock(Vector3 p) => ((int)MathF.Round(MathF.Atan2(p.X, -p.Z) / (MathF.PI / 4)) % 8 + 8) % 8;

    private static Dictionary<PartyRole, Vector3> Capture(float at)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            Overrides = o =>
            {
                var overrides = TabUltimateRelativity(o);
                overrides.Debuffs = Debuffs;
                overrides.DpsIce = true;
                overrides.North = 0;
            },
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member)
                        positions[role] = member.Position;
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), Lpdu, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return positions;
    }
}
