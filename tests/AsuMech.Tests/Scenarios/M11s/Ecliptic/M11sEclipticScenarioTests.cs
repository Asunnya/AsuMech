using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M11s.Ecliptic;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.M11s.M11sConstants;
using static AsuMech.Tests.NegativeRun;
using Scenario = AsuMech.Scenarios.M11s.Ecliptic.M11sEclipticScenario;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
public class M11sEclipticScenarioTests
{
    [Test]
    public void TethersStretchAcrossThenTurnClockwise()
    {
        Assert.That(M11sEclipticAi.CornerForShade(1), Is.EqualTo(3));
        Assert.That(M11sEclipticAi.CornerForShade(2), Is.EqualTo(0));
        Assert.That(M11sEclipticAi.CornerForShade(0), Is.EqualTo(2));
        Assert.That(M11sEclipticAi.CornerForShade(3), Is.EqualTo(1));
        for (var seed = 0; seed < 200; seed++)
        {
            var state = new M11sEclipticState(new Rng(seed));
            Assert.That(state.SingleTowers.Distinct().Count(), Is.EqualTo(2));
            Assert.That(state.ShadeForTower, Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
            Assert.That(state.MammothSpots().Select(m => (int)MathF.Round(MathF.Atan2(m.X, m.Z) * 2 / MathF.PI)), Is.Unique);
        }
    }

    [Test]
    public void AMarkedPlayerStandingStillBurnsInTheirPuddle()
        => Negative<Scenario>(PhysRangedDps)
            .Overrides<M11sEclipticStateOverrides>(o => o.PlayerMarked = true)
            .FreezeAt(Scenario.AtomicHitAt[0] - 0.2f)
            .ShouldKill(ActionId.AtomicImpact, PhysRangedDps);

    [Test]
    public void StandingByAMammothMeteorKills()
        => Negative<Scenario>(MeleeDpsA)
            .Overrides<M11sEclipticStateOverrides>(o => o.MammothNortheast = true)
            .TeleportAt(Scenario.MammothCastAt + 2f, to: new Vector2(13f, -13f))
            .ShouldKill(ActionId.MammothMeteor, MeleeDpsA);

    [Test]
    public void AnUnstretchedTetherKillsItsHolder()
        => Negative<Scenario>(MainTank)
            .Seed(1)
            .TeleportAt(Scenario.WrathAt - 1f, to: new Vector2(0f, 0f))
            .ShouldKill(ActionId.EclipticMeteowrath, MainTank);

    [Test]
    public void JoiningTheMainTankInTheFirstKickTowerKills()
        => Negative<Scenario>(MeleeDpsA)
            .TeleportAt(Scenario.KickCastAt[0] + 1f, to: new Vector2(1f, -1f))
            .ShouldKill(ActionId.HeartbreakKickTower, MeleeDpsA);

    [Test]
    public void TheMainTankTakesTheFirstKickTowerOnlyWithAnInvuln()
        => Negative<Scenario>(MainTank)
            .WithMitigationChecks()
            .TeleportAt(Scenario.KickCastAt[0] + 1f, to: new Vector2(0f, -2f))
            .ShouldKill(ActionId.HeartbreakKickTower, MainTank);

    [Test]
    public void LeavingTheLastKickTowerShortKillsThePartyInIt()
        => Negative<Scenario>(MeleeDpsA)
            .TeleportAt(Scenario.KickCastAt[2] + 1f, to: new Vector2(15f, 15f))
            .ShouldKill(ActionId.HeartbreakKickTower, RegenHealer, ShieldHealer, MeleeDpsB, PhysRangedDps, CasterDps);

    [Test]
    public void ASecondTankWithoutMitigationDiesInTheKickTower()
        => Negative<Scenario>(OffTank)
            .WithMitigationChecks()
            .TeleportAt(Scenario.KickCastAt[0] + 1f, to: new Vector2(1f, -1f))
            .ShouldKill(ActionId.HeartbreakKickTower, OffTank);

    [Test]
    public void TwoTanksOnMitigationShareAKickTower()
        => Negative<Scenario>(OffTank)
            .WithMitigationChecks()
            .TeleportAt(Scenario.KickCastAt[0] + 1f, to: new Vector2(1f, -1f))
            .At(Scenario.KickCastAt[0] + Scenario.FirstKickAfter - 0.3f, p =>
            {
                foreach (var status in new ushort[] { 1191, 3829 }) p.Member(OffTank)!.AddStatus(status, 12f);
            })
            .At(Scenario.KickCastAt[0] + Scenario.FirstKickAfter + 1f, p =>
                Assert.That(new[] { MainTank, OffTank }.Select(r => p.Member(r)!.IsAlive()), Is.All.True))
            .Play();

    [Test]
    public void AtomicImpactMarksTwoOfTheFourFurthest()
    {
        var pairs = new HashSet<(bool, bool)>();
        for (var seed = 1; seed <= 12; seed++)
        {
            var spots = KrAac.At<Scenario>(seed, Scenario.AtomicMarkedAt);
            var furthest = spots.OrderByDescending(s => s.Value.Length()).Take(4).Select(s => s.Key).ToList();
            var ran = KrAac.At<Scenario>(seed, Scenario.AtomicHitAt[0] - 0.1f).Where(s => MathF.Abs(s.Value.X) > 18f).Select(s => s.Key).ToList();
            Assert.That(ran, Has.Count.EqualTo(2));
            Assert.That(ran, Is.SubsetOf(furthest), $"seed {seed}");
            pairs.Add((furthest.Take(2).Contains(ran[0]), furthest.Take(2).Contains(ran[1])));
        }
        Assert.That(pairs, Has.Count.GreaterThan(1), "not always the two furthest");
    }

    [Test]
    public void ThePairTowersTetherGoesToWhoeverStoodNearestItsCentre()
    {
        var checkedTowers = 0;
        for (var seed = 1; seed <= 6; seed++)
        {
            float[] times = [Scenario.TowerCastAt + Scenario.TowerResolves - 0.1f, Scenario.WrathAt - 0.1f];
            var spots = BotSpots.At<Scenario>(seed, times);
            for (var tower = 0; tower < 4; tower++)
            {
                var centre = M11sEclipticState.Intercard(tower, M11sEclipticState.TowerOffset);
                var soakers = spots[times[0]].Select(s => (s.Key, Off: Vector2.Distance(s.Value, new Vector2(centre.X, centre.Z))))
                    .Where(s => s.Off <= Scenario.TowerRadius).OrderBy(s => s.Off).ToList();
                if (soakers.Count != 2) continue;
                checkedTowers++;
                Assert.That(spots[times[1]][soakers[0].Key].Length(), Is.GreaterThan(20f), $"seed {seed}: {soakers[0].Key} was nearest");
                Assert.That(spots[times[1]][soakers[1].Key].Length(), Is.LessThan(5f), $"seed {seed}: {soakers[1].Key} was further");
            }
        }
        Assert.That(checkedTowers, Is.EqualTo(12));
    }

    private static IEnumerable<int> Seeds() => Enumerable.Range(0, 40);

    // Nobody takes an unsoaked tower or dies before the player walks off the arena after the kicks.
    [TestCaseSource(nameof(Seeds))]
    public void TheStratSoaksEveryTowerAndClearsEveryLine(int seed)
        => Negative<Scenario>(MeleeDpsA)
            .Seed(seed)
            .At(Scenario.CrownCastAt[1] + 1f, p =>
            {
                foreach (var role in Enum.GetValues<PartyRole>())
                {
                    Assert.That(p.Member(role)!.HasStatus(StatusId.DamageDown), Is.False, $"{role} took an unsoaked tower");
                    Assert.That(p.Member(role)!.IsAlive(), Is.True, $"{role} died");
                }
            })
            .TeleportAt(Scenario.HeartbreakerCastAt, to: new Vector2(25f, 0f))
            .ShouldKill(TheEnvironment, MeleeDpsA);
}
