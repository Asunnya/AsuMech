using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Tests.FruP2Tab;

namespace AsuMech.Tests;

public class FruP2LightRampantPreFormationTests
{
    private const float EarlyInTheCast = 5.5f;
    private const float ChainsLand = 8.7f;
    private const int Lpdu = 2;

    [Test]
    public void TheBotsFormUpAsTheCastStartsWhenAskedTo([Values(0, 1, 2)] int strat)
    {
        var (early, final) = Run(strat, preFormation: true);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All) Assert.That(Vector3.Distance(early[role], final[role]), Is.LessThan(0.1f), $"{role}");
        });
    }

    [Test]
    public void LpduFormsAWideArcOfSupportsNorthAndDpsSouth()
    {
        var (_, final) = Run(Lpdu, preFormation: true);
        PartyRole[] north = [PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank];
        PartyRole[] south = [PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];
        Assert.Multiple(() =>
        {
            Assert.That(north.OrderBy(r => final[r].X), Is.EqualTo(north));
            Assert.That(south.OrderBy(r => final[r].X), Is.EqualTo(south));
            foreach (var role in PerRole.All)
            {
                Assert.That(final[role].Length(), Is.EqualTo(9f).Within(0.5f), $"{role}");
                Assert.That(final[role].Z < 0, Is.EqualTo(north.Contains(role)), $"{role}");
            }
        });
    }

    [Test]
    public void TheWideArcStillClearsWhoeverBaits([Range(1, 24)] int seed) => Run(Lpdu, preFormation: true, seed);

    [Test]
    public void OtherwiseTheyAreOnTheirFirstSpotsEarlyInTheCastToo([Values(0, 1, 2)] int strat)
    {
        var (early, final) = Run(strat, preFormation: false);
        Assert.That(PerRole.All.Count(r => Vector3.Distance(early[r], final[r]) > 1f), Is.Zero);
    }

    private static (Dictionary<PartyRole, Vector3> Early, Dictionary<PartyRole, Vector3> Final) Run(int strat, bool preFormation, int seed = 1)
    {
        Dictionary<PartyRole, Vector3> early = [], final = [];
        var options = new ScenarioRunOptions
        {
            Overrides = o => (TabLightRampant(o)).PreFormation = preFormation,
            Probe = p =>
            {
                if (p.Crossed(LightRampantStarts + EarlyInTheCast)) early = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
                if (p.Crossed(LightRampantStarts + ChainsLand)) final = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), strat, seed, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return (early, final);
    }
}
