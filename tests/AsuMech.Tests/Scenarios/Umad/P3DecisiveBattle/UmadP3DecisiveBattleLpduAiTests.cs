using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Umad.P3DecisiveBattle;
using static AsuMech.Core.Game.Party.PartyRole;
using Scenario = AsuMech.Scenarios.Umad.P3DecisiveBattle.UmadP3DecisiveBattleScenario;

namespace AsuMech.Tests;

// Wind crystal north-west, fire clockwise of it (north-east), water south-west.
public class UmadP3DecisiveBattleLpduAiTests
{
    private static readonly int Lpdu = new Scenario().AiStrats.Select(a => a.Name).ToList().IndexOf("EU · LPDU");

    private static void Pin(UmadP3DecisiveBattleStateOverrides o, bool fireShort)
    {
        o.WindCrystalSpot = 3;
        o.FireClockwiseOfWind = true;
        o.FireShort = fireShort;
    }

    [Test]
    public void HealersBaitWaterAndRangedBaitFireEveryTime([Values] bool fireShort)
    {
        var fireCrystal = Scenario.Wall(0, Scenario.CrystalRadius);
        var waterCrystal = Scenario.Wall(2, Scenario.CrystalRadius);
        var closest = new List<string>();
        var run = ScenarioRun.Execute(typeof(Scenario), Lpdu, seed: 1, new ScenarioRunOptions
        {
            Overrides = o => Pin((UmadP3DecisiveBattleStateOverrides)o, fireShort),
            Probe = p =>
            {
                if (p.Crossed(Scenario.ShortCrystalAt - 0.05f)) closest.Add(TwoClosest(p, fireShort ? fireCrystal : waterCrystal));
                if (p.Crossed(Scenario.LongCrystalAt - 0.05f)) closest.Add(TwoClosest(p, fireShort ? waterCrystal : fireCrystal));
            },
        });
        Assert.That(run.Passed, run.ToString());
        var ranged = "PhysRangedDps,CasterDps";
        var healers = "RegenHealer,ShieldHealer";
        Assert.That(closest, Is.EqualTo(fireShort ? new[] { ranged, healers } : new[] { healers, ranged }));
    }

    // Wind north-west: its east is north-east, so a fire melee steps south-west along the wall and a fire tank north-east.
    [TestCase(MeleeDpsA, -1f)]
    [TestCase(MainTank, 1f)]
    public void AFireHolderInTheWindGroupStepsMeleeLeftTankRight(PartyRole holder, float side)
    {
        var wind = new Vector2(-1f, -1f) / MathF.Sqrt(2f) * 17.5f;
        var east = new Vector2(1f, -1f) / MathF.Sqrt(2f);
        Vector2? at = null;
        var run = ScenarioRun.Execute(typeof(Scenario), Lpdu, seed: 1, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (UmadP3DecisiveBattleStateOverrides)o;
                Pin(overrides, fireShort: true);
                overrides.EntropyOn = holder;
            },
            Probe = p =>
            {
                if (p.Crossed(Scenario.ShortDebuffsAt - 0.05f) && p.Member(holder) is { } member)
                    at = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(Vector2.Distance(at!.Value, wind + east * 7f * side), Is.LessThan(1.5f), $"{holder} at {at}");
    }

    private static string TwoClosest(ScenarioProbe p, Vector3 crystal)
        => string.Join(",", Enum.GetValues<PartyRole>()
            .OrderBy(r => Vector3.Distance(p.Member(r)!.Position, crystal)).Take(2).OrderBy(r => r));
}
