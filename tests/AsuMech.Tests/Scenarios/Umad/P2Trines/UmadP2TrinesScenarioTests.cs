using System.Globalization;
using System.Numerics;
using AsuMech.Scenarios.Umad;
using AsuMech.Scenarios.Umad.P2Trines;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Tests.NegativeRun;
using ActionId = AsuMech.Scenarios.Umad.UmadConstants.ActionId;
using StatusId = AsuMech.Scenarios.Umad.UmadConstants.StatusId;
using Scenario = AsuMech.Scenarios.Umad.P2Trines.UmadP2TrinesScenario;

namespace AsuMech.Tests;

public class UmadP2TrinesScenarioTests
{
    [Test]
    public void StandingInTheWingsHalfKills()
        => Negative<Scenario>(RegenHealer)
            .Overrides<UmadP2TrinesStateOverrides>(o => o.CleaveWest = true)
            .TeleportAt(Scenario.CleaveAt - 0.4f, to: new Vector2(-5f, 0f))
            .ShouldKill(ActionId.WingsOfDestruction_West, RegenHealer);

    // The far tank waits 18-19.3y out; the edge of the arena outranges them. The party waits at
    // the trine north of the middle, far from that edge.
    [Test]
    public void ADpsFurtherOutThanTheFarTankTakesTheBuster()
        => Negative<Scenario>(PhysRangedDps)
            .Overrides<UmadP2TrinesStateOverrides>(o => o.FirstSet = [1, 2, 3])
            .TeleportAt(Scenario.NearFarSnapshotAt - 0.3f, to: new Vector2(19.9f, 0f))
            .ShouldKill(ActionId.WingsOfDestruction_Buster, PhysRangedDps);

    // Retail's hit leaves a player alive with Damage Down; it only kills on top of a vuln.
    [Test]
    public void StandingInATrineCircleIsSurvivedWithDamageDown()
        => Negative<Scenario>(CasterDps)
            .Overrides<UmadP2TrinesStateOverrides>(o => o.FirstSet = [1, 2, 3])
            .TeleportAt(Scenario.TrineExplodeAt[0] - 0.5f, to: FirstSetLoneCircle)
            .At(Scenario.TrineExplodeAt[0] + 1f, p => Assert.That(p.Member(CasterDps)!.HasStatus(StatusId.DamageDown)))
            .Play()
            .ShouldKillNoOneElse();

    [Test]
    public void StandingInATrineCircleWithMagicVulnerabilityKills()
        => Negative<Scenario>(CasterDps)
            .Overrides<UmadP2TrinesStateOverrides>(o => o.FirstSet = [1, 2, 3])
            .TeleportAt(Scenario.TrineExplodeAt[0] - 0.5f, to: FirstSetLoneCircle)
            .At(Scenario.TrineExplodeAt[0] - 0.2f, p => p.Member(CasterDps)!.AddStatus(StatusId.MagicVulnerabilityUp, 2f))
            .ShouldKill(ActionId.TrineExplosion, CasterDps);

    [Test]
    public void StandingWhereTwoTrineCirclesOverlapKills()
        => Negative<Scenario>(CasterDps)
            .Overrides<UmadP2TrinesStateOverrides>(o => o.FirstSet = [1, 2, 3])
            .TeleportAt(Scenario.TrineExplodeAt[0] - 0.5f, to: FirstSetTwoCircleOverlap)
            .ShouldKill(ActionId.TrineExplosion, CasterDps);

    [Test]
    public void StandingInTheMiddleOfATrineKills()
        => Negative<Scenario>(CasterDps)
            .Overrides<UmadP2TrinesStateOverrides>(o => o.FirstSet = [1, 2, 3])
            .TeleportAt(Scenario.TrineExplodeAt[0] - 0.5f, to: Scenario.Trines[1].Centre)
            .ShouldKill(ActionId.TrineExplosion, CasterDps);

    private static readonly Vector2 FirstSetLoneCircle = Scenario.Trines[1].Centre + new Vector2(5.774f, 0f);
    // 5y from both west circles of the trine, 8.7y from its lone one.
    private static readonly Vector2 FirstSetTwoCircleOverlap = Scenario.Trines[1].Centre + new Vector2(-2.887f, 0f);

    [TestCase(true, UmadConstants.EObjId.TrineLoneEast, 5.77f)]
    [TestCase(false, UmadConstants.EObjId.TrineLoneWest, -5.77f)]
    public void TheMiddleTrineShowsAndExplodesTheWayItWasRolled(bool loneEast, uint eobjId, float loneX)
    {
        List<Dictionary<string, string>> rows = [];
        var run = ScenarioRun.Execute(typeof(Scenario), 0, 1, new ScenarioRunOptions
        {
            Overrides = o => ((UmadP2TrinesStateOverrides)o).MiddleLoneEast = loneEast,
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
        Assert.That(run.Passed, run.ToString);
        var middle = rows.Single(r => r["kind"] == "eobj_spawn" && r["detail"].Contains("layout=0xBC17E1"));
        Assert.That(middle["id"], Is.EqualTo(eobjId.ToString()));
        var lone = new Vector2(100f + loneX, 100f);
        Assert.That(rows.Any(r => r["kind"] == "ability" && r["id"] == ActionId.TrineExplosion.ToString()
                                  && Vector2.Distance(new Vector2(float.Parse(r["x"], CultureInfo.InvariantCulture), float.Parse(r["z"], CultureInfo.InvariantCulture)), lone) < 0.05f));
    }
}
