using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Dsr.P3Nidhogg;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class DsrP3KrAiTests
{
    [Test]
    public void PairsWaitAtTheirOwnTowersWithTheMainTankNorthWest([Values(1, 2, 3)] int seed)
    {
        var at = DsrKr.At<DsrP3NidhoggScenario>(seed, 73.9f);
        (float Bearing, PartyRole Partner, PartyRole Anchor)[] pairs =
            [(45f, OffTank, CasterDps), (135f, MeleeDpsB, ShieldHealer), (225f, MeleeDpsA, RegenHealer), (315f, MainTank, PhysRangedDps)];
        Assert.Multiple(() =>
        {
            foreach (var (bearing, partner, anchor) in pairs)
            {
                Assert.That(Vector2.Distance(at[partner], new Vector2(MathF.Sin(bearing * MathF.PI / 180f), -MathF.Cos(bearing * MathF.PI / 180f)) * 8f), Is.LessThan(1f), $"{partner}");
                Assert.That(DsrKr.Between(DsrKr.Bearing(at[anchor]), bearing), Is.LessThan(20f), $"{anchor}");
                Assert.That(at[anchor].Length(), Is.GreaterThan(at[partner].Length() + 2f), $"{anchor} outside {partner}");
            }
        });
    }

    // The first tank to touch a tether keeps it, so a beam landing on the wrong tank makes them trade.
    [Test]
    public void TheMainTankTakesNidhoggsSoulTetherUnlessABeamLandsOnTheOtherTankFirst()
    {
        var fromNidhogg = Enumerable.Range(1, 40).Select(seed => HolderOfNidhoggsTether(seed)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(fromNidhogg, Has.All.AnyOf(MainTank, OffTank));
            Assert.That(fromNidhogg.Count(r => r == MainTank), Is.GreaterThanOrEqualTo(34));
        });
    }

    private static PartyRole? HolderOfNidhoggsTether(int seed)
    {
        PartyRole? holder = null;
        var run = ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), DsrKr.Index<DsrP3NidhoggScenario>(), seed, new ScenarioRunOptions
        {
            StopAt = 91.5f,
            Probe = p =>
            {
                if (p.Crossed(91f))
                    holder = p.World.Children.OfType<SimTether>()
                        .Where(t => t.IsActive && t.TetherId == TetherId.SoulTether && t.A!.Position.Length() < 3f)
                        .Select(t => (t.B as ISimPartyMember)?.Role).Single();
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        return holder;
    }

    [Test]
    public void TheNorthWestAnchorStayingPutDiesToDrachenlance()
        => Negative<DsrP3NidhoggScenario>(PhysRangedDps, DsrKr.Index<DsrP3NidhoggScenario>())
            .FreezeAt(74.1f)
            .ShouldKill(ActionId.Drachenlance, PhysRangedDps);
}
