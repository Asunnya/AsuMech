using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P1Fatebreaker;
using static AsuMech.Tests.FruP1Tab;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// Utopian Sky lightning with the N-S line safe: light party 1 spreads at the north end, light
// party 2 at the south. Two of each end stand on the line itself, one close and one at the wall,
// with the two DPS at the wall either side.
public class FruP1UtopianSkySafeLineTests
{
    private const float Close = 13f;
    private const float AtTheWall = 19f;

    [Test]
    public void LpduPutsTheHealersCloseAndTheTanksAtTheWall()
    {
        var spread = Spread("EU · LPDU");
        Assert.Multiple(() =>
        {
            Expect(spread, RegenHealer, north: true, Close);
            Expect(spread, ShieldHealer, north: false, Close);
            Expect(spread, MainTank, north: true, AtTheWall);
            Expect(spread, OffTank, north: false, AtTheWall);
        });
    }

    [Test]
    public void LesBinPutsTheTanksCloseAndTheHealersAtTheWall()
    {
        var spread = Spread("NA · LesBin");
        Assert.Multiple(() =>
        {
            Expect(spread, MainTank, north: true, Close);
            Expect(spread, OffTank, north: false, Close);
            Expect(spread, RegenHealer, north: true, AtTheWall);
            Expect(spread, ShieldHealer, north: false, AtTheWall);
        });
    }

    [TestCase("EU · LPDU")]
    [TestCase("NA · LesBin")]
    public void TheDpsFlankTheirEndAtTheWall(string strat)
    {
        var spread = Spread(strat);
        Assert.Multiple(() =>
        {
            foreach (var role in new[] { MeleeDpsA, PhysRangedDps })
                Assert.That(spread[role].Z, Is.LessThan(0), $"{role} north");
            foreach (var role in new[] { MeleeDpsB, CasterDps })
                Assert.That(spread[role].Z, Is.GreaterThan(0), $"{role} south");
            foreach (var role in new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps })
            {
                Assert.That(spread[role].Length(), Is.EqualTo(AtTheWall).Within(0.5f), $"{role} radius");
                Assert.That(MathF.Abs(spread[role].X), Is.GreaterThan(4f), $"{role} off the line");
            }
        });
    }

    private static void Expect(Dictionary<PartyRole, Vector3> spread, PartyRole role, bool north, float radius)
    {
        var p = spread[role];
        Assert.That(p.X, Is.EqualTo(0f).Within(0.5f), $"{role} on the N-S line");
        Assert.That(p.Z, Is.EqualTo(north ? -radius : radius).Within(0.5f), $"{role} {(north ? "north" : "south")} at {radius}");
    }

    private static Dictionary<PartyRole, Vector3> Spread(string strat)
    {
        var index = new FruP1FatebreakerScenario().AiStrats
            .Select((ai, i) => (ai, i))
            .Single(s => s.ai.Name == strat)
            .i;
        var positions = new Dictionary<PartyRole, Vector3>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = TabUtopianSky(o);
                overrides.CyclonicFire = false;
                overrides.UtopianFire = false;
                overrides.SafeAxis = 0;
                overrides.FireOnTanks = true;
            },
            Probe = p =>
            {
                if (!p.Crossed(44.8f)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member)
                        positions[role] = member.Position;
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), index, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return positions;
    }
}
