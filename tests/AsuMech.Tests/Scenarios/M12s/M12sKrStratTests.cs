using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Game;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M12s;
using AsuMech.Scenarios.M12s.Act1;
using AsuMech.Scenarios.M12s.Act2;
using AsuMech.Scenarios.M12s.Act3;
using AsuMech.Scenarios.M12s.CurtainCall;
using AsuMech.Scenarios.M12s.Finale;
using AsuMech.Scenarios.M12s.IdyllicDream;
using AsuMech.Scenarios.M12s.MutatingCells;
using AsuMech.Scenarios.M12s.Opener;
using AsuMech.Scenarios.M12s.Replication1;
using AsuMech.Scenarios.M12s.Replication2;
using AsuMech.Scenarios.M12s.Slaughtershed;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.M12s.M12sConstants;
using static AsuMech.Tests.KrAac;

namespace AsuMech.Tests;

public class M12sKrStratTests
{
    private static void PlacesTheKoreanMarkers<TScenario>() where TScenario : IScenario, new()
        => Kr<TScenario>(MainTank).At(1f, _ =>
        {
            var placed = ((FakeWaymarks)Natives.Waymarks).Placed;
            var one = placed.Single(p => p.Slot == WaymarkSlot.One).Position - M12sZone.Instance.Origin;
            Assert.That(one.X, Is.GreaterThan(14f), "1 is north-east");
        }).Play();

    [Test]
    public void EveryPartOfPhaseOnePutsMarkOneNorthEast()
    {
        Assert.That(M12sZone.Instance.WaymarkPresets[^1].Name, Is.EqualTo("KR"));
        PlacesTheKoreanMarkers<M12sOpenerScenario>();
        PlacesTheKoreanMarkers<M12sAct1Scenario>();
        PlacesTheKoreanMarkers<M12sAct2Scenario>();
        PlacesTheKoreanMarkers<M12sAct3Scenario>();
        PlacesTheKoreanMarkers<M12sCurtainCallScenario>();
        PlacesTheKoreanMarkers<M12sSlaughtershedScenario>();
    }

    [Test]
    public void TanksAndMeleesTakeThePurpleSideAndTheRestLineUpAcrossTheMiddle()
    {
        foreach (var purpleEast in new[] { true, false })
        {
            var spots = At<M12sOpenerScenario>(5, M12sOpenerScenario.OrbsHitAt[0] - 0.1f, o => ((M12sOpenerStateOverrides)o).PurpleEast = purpleEast);
            var side = purpleEast ? 1f : -1f;
            foreach (var role in new[] { MainTank, OffTank, MeleeDpsA, MeleeDpsB })
                Assert.That(spots[role].X * side, Is.GreaterThan(5f), role.ToString());
            spots.Stands(RegenHealer, -0.8f * side, -0.4f, 0.5f);
            spots.Stands(PhysRangedDps, -0.8f * side, 6.1f, 0.5f);
            spots.Stands(ShieldHealer, -0.8f * side, 14.2f, 0.5f);
            spots.Stands(CasterDps, -9f * side, 14.2f, 0.5f);
        }
    }

    [Test]
    public void EachOnTheFarSideCrossesOnceHit()
    {
        var slayer = new M12sMortalSlayerKr(1, (pair, east) => east ? [pair < 2] : [false]);
        Assert.That(slayer.Station(RegenHealer, 0).X, Is.LessThan(0f));
        Assert.That(slayer.Station(RegenHealer, 1).X, Is.GreaterThan(0f), "crosses once hit");
        Assert.That(slayer.Station(PhysRangedDps, 1).X, Is.LessThan(0f));
    }

    [Test]
    public void StayingOnTheFarSideAfterYourOrbKills()
        => Kr<M12sOpenerScenario>(RegenHealer)
            .FreezeAt(M12sOpenerScenario.OrbsHitAt[0] - 0.5f)
            .ShouldKillSomeone(ActionId.MortalSlayerGreen);

    [Test]
    public void OnTheIntercardinalPlatformsSupportsTakeTheUpperLeftCorner()
    {
        var spots = At<M12sAct3Scenario>(3, 14.5f, o => ((M12sAct3StateOverrides)o).CardinalPlatforms = false);
        foreach (var platform in spots.GroupBy(s => (s.Value.X > 0f, s.Value.Y > 0f)))
        {
            var support = platform.Single(s => !s.Key.IsDps()).Value;
            var dps = platform.Single(s => s.Key.IsDps()).Value;
            Assert.That(support.X < dps.X && support.Y < dps.Y, $"support {support}, dps {dps}");
        }
    }

    [Test]
    public void ATankWithoutAnInvulnDiesToTheSecondHeadHit([Values] bool cardinal)
        => Kr<M12sAct3Scenario>(MainTank)
            .Overrides<M12sAct3StateOverrides>(o => o.CardinalPlatforms = cardinal)
            .TeleportAt(M12sAct3Scenario.SplitScourgeCastAt, cardinal ? new Vector2(-9.2f, -14.2f) : new Vector2(-11.6f, -5.9f))
            .ShouldKill(ActionId.VenomousScourge, MainTank);

    [Test]
    public void ChainsBreakOnFixedSpots()
    {
        var spots = At<M12sCurtainCallScenario>(2, M12sCurtainCallScenario.ChainsAt + 3.3f);
        foreach (var support in M12sCurtainCallState.Supports) Assert.That(spots[support].X, Is.LessThan(-11f), support.ToString());
        foreach (var dps in M12sCurtainCallState.Dps) Assert.That(spots[dps].X, Is.GreaterThan(11f), dps.ToString());
    }

    [Test]
    public void StayingInTheMiddleKeepsYouChained()
        => Kr<M12sCurtainCallScenario>(MainTank)
            .FreezeAt(M12sCurtainCallScenario.ChainsAt)
            .ShouldKillSomeone(ActionId.DramaticLysisChainFail);

    [Test]
    public void TanksShareDoubleSobatInFront()
    {
        At<M12sReplication1Scenario>(1, M12sReplication1Scenario.SobatKickAt - 0.1f).SharedInFront();
        At<M12sMutatingCellsScenario>(1, M12sMutatingCellsScenario.SobatBusterAt - 0.1f).SharedInFront();
        At<M12sFinaleScenario>(1, M12sFinaleScenario.FirstKickAt - 0.1f).SharedInFront();
    }

    [Test]
    public void AnOffTankAwayFromTheShareLeavesTheMainTankNeedingAnInvuln()
        => Kr<M12sFinaleScenario>(MainTank)
            .WithMitigationChecks()
            .MoveBotAt(M12sFinaleScenario.FirstKickAt - 1f, OffTank, new Vector2(0f, 6f))
            .FreezeAt(M12sFinaleScenario.FirstKickAt - 1f)
            .ShouldKill(ActionId.DoubleSobatFirst, MainTank);

    [Test]
    public void ThePairsTurnToSupportsLeftAndDpsRight()
    {
        var spots = At<M12sReplication1Scenario>(1, 10f);
        foreach (var (support, dps) in new[] { (MainTank, MeleeDpsA), (ShieldHealer, CasterDps), (OffTank, MeleeDpsB), (RegenHealer, PhysRangedDps) })
        {
            var inward = -(spots[support] + spots[dps]);
            var right = new Vector2(-inward.Y, inward.X);
            Assert.That(Vector2.Dot(spots[dps] - spots[support], right), Is.GreaterThan(0f), $"{support} {dps}");
        }
    }

    [Test]
    public void Replication2IsBananaCodexTurnedHalfRound()
    {
        for (var spot = 0; spot < 8; spot++)
        {
            var banana = M12sReplication2BananaCodexAi.JobOf((spot + 4) % 8).ToString();
            var kr = M12sReplication2KrAi.JobOf(spot).ToString();
            Assert.That(kr.Replace("Right", "").Replace("Left", ""), Is.EqualTo(banana.Replace("CounterClockwise", "").Replace("Clockwise", "")), $"spot {spot}");
        }
        Assert.That(M12sReplication2KrAi.JobOf(2), Is.EqualTo(M12sReplication2KrAi.Job.Boss));
        Assert.That(M12sReplication2KrAi.BossLandsBeforeB.X, Is.GreaterThan(0f));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ConesTakeTheNearBaitAndStacksTheFarOne(bool far)
    {
        var spots = At<M12sReplication2Scenario>(6, M12sReplication2Scenario.TimelessSpiteAt - 0.1f, o => ((M12sReplication2StateOverrides)o).NetherwrathFar = far);
        var byDistance = spots.OrderBy(s => Vector2.Distance(s.Value, M12sReplication2KrAi.BossLandsBeforeB)).Select(s => s.Value).ToList();
        foreach (var near in byDistance.Take(2)) Assert.That(near.X, Is.EqualTo(14.5f).Within(0.6f));
        foreach (var away in byDistance.TakeLast(2)) Assert.That(away.X, Is.EqualTo(16.9f).Within(0.6f));
    }

    [Test]
    public void IdyllicDreamSplitsTheClonesFourAndFourByLightParty()
    {
        var at = M12sIdyllicDreamScenario.ReenactAt[0];
        var spots = At<M12sIdyllicDreamScenario>(2, at, o => ((M12sIdyllicDreamStateOverrides)o).CardinalClonesFirst = true);
        foreach (var odd in LightParties[0]) spots.Stands(odd, 0f, -16.5f);
        foreach (var even in LightParties[1]) spots.Stands(even, 16.5f, 0f);
    }

    [Test]
    public void TheWindTowersSoakersBaitFromTheInnerEdgeOfTheirIsland()
    {
        var spots = At<M12sIdyllicDreamScenario>(2, 146.5f);
        Assert.That(spots.Values.Count(p => MathF.Abs(MathF.Abs(p.X) - 4.9f) < 0.3f && MathF.Abs(p.Y) < 0.3f), Is.EqualTo(2));
    }
}

internal static class M12sKrSpots
{
    public static void SharedInFront(this Dictionary<PartyRole, Vector2> spots)
        => Assert.That(spots.Where(s => s.Value.Y < 0f).Select(s => s.Key), Is.EquivalentTo(new[] { MainTank, OffTank }));
}
