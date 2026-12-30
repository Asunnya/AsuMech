using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M11s.ArenaSplit;
using AsuMech.Scenarios.M11s.Ecliptic;
using AsuMech.Scenarios.M11s.Meteorain;
using AsuMech.Scenarios.M11s.Opener;
using AsuMech.Scenarios.M11s.OrbitalOmen;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.M11s.M11sConstants;
using static AsuMech.Tests.KrAac;

namespace AsuMech.Tests;

public class M11sKrStratTests
{
    [Test]
    public void TheCornersRunTheirFirstPuddlesAlongTheWall()
    {
        var times = M11sOpenerScenario.CometiteAt[0].Select(t => t - 0.05f).ToArray();
        var spots = BotSpots.At<M11sOpenerScenario>(4, times, Index<M11sOpenerScenario>());
        spots[times[0]].Stands(PhysRangedDps, -19f, -19f);
        spots[times[0]].Stands(ShieldHealer, 19f, 19f);
        spots[times[1]].Stands(CasterDps, 19f, -11.7f);
        spots[times[1]].Stands(RegenHealer, -19f, 11.7f);
        spots[times[2]].Stands(PhysRangedDps, -5f, -18.7f);
    }

    [Test]
    public void TheAxeSpreadSendsRangedToTheSidesAndHealersSouth()
    {
        Assert.That(M11sOpenerKrAi.RawSteelSpot(PhysRangedDps, axe: true).X, Is.LessThan(-13f));
        Assert.That(M11sOpenerKrAi.RawSteelSpot(RegenHealer, axe: true).Y, Is.GreaterThan(18f));
        foreach (var role in PerRole.All)
            Assert.That(M11sOpenerKrAi.RawSteelSpot(role, axe: false), Is.EqualTo(M11sOpenerAi.RawSteelSpot(role, axe: false)));
    }

    [Test]
    public void StandingInYourOwnPuddleHurtsOnTheWall()
        => Kr<M11sOpenerScenario>(PhysRangedDps)
            .FreezeAt(M11sOpenerScenario.CometiteAt[0][1] - 0.1f)
            .ShouldKill(ActionId.Cometite, PhysRangedDps);

    [Test]
    public void TheOffTankTakesBothWallLinesThenTheSecondTimeTheySwap()
    {
        var omen = Index<M11sOrbitalOmenScenario>();
        float[] times = [M11sOrbitalOmenScenario.LineAt[0], M11sOrbitalOmenScenario.LineAt[1]];
        var first = BotSpots.At<M11sOrbitalOmenScenario>(2, times, omen);
        first[times[0]].Stands(OffTank, 1.8f, 4.6f);
        first[times[1]].Stands(OffTank, -2.1f, 4.4f);
        Assert.That(first[times[1]][MainTank].Y, Is.LessThan(-5f), "the main tank waits with the party");
        var second = BotSpots.At<M11sOrbitalOmenScenario>(2, times, omen, o => ((M11sOrbitalOmenStateOverrides)o).KrSecondOmen = true);
        second[times[0]].Stands(OffTank, -1.7f, -4.1f);
        second[times[1]].Stands(MainTank, 2f, -4.4f);
    }

    [Test]
    public void TheOffTankAloneOnTheWallLinesNeedsAnInvuln()
        => Kr<M11sOrbitalOmenScenario>(OffTank)
            .WithMitigationChecks()
            .FreezeAt(M11sOrbitalOmenScenario.LineAt[0] - 1f)
            .ShouldKill(ActionId.GreatWallOfFireLine, OffTank);

    [Test]
    public void TheMeteorsGoHealersThenOddThenEvenDps()
    {
        var falls = M11sMeteorainScenario.MeteorMarkedAt.Select(t => t + M11sMeteorainScenario.MeteorFallsAfter - 0.1f).ToArray();
        for (var seed = 1; seed <= 4; seed++)
        {
            var spots = BotSpots.At<M11sMeteorainScenario>(seed, falls, Index<M11sMeteorainScenario>());
            spots[falls[0]].Stands(RegenHealer, -4.8f, -4.7f, 0.5f);
            spots[falls[0]].Stands(ShieldHealer, 3.6f, -3.6f, 0.5f);
            spots[falls[1]].Stands(MeleeDpsA, 3.6f, 3.6f, 0.5f);
            spots[falls[1]].Stands(PhysRangedDps, -10f, -10f, 0.5f);
            spots[falls[2]].Stands(MeleeDpsB, -4f, 3.7f, 0.5f);
            spots[falls[2]].Stands(CasterDps, -16.3f, -16.1f, 0.5f);
        }
    }

    [Test]
    public void DroppingTheFirstTwoMeteorsTogetherWipes()
        => Kr<M11sMeteorainScenario>(ShieldHealer)
            .TeleportAt(M11sMeteorainScenario.MeteorMarkedAt[0] + 5f, new Vector2(-2f, -4f))
            .ShouldKillSomeone(ActionId.UnmitigatedExplosion);

    [Test]
    public void EveryArenaSplitTowerPairsTheTetheredWithTheFree()
    {
        var checkedPairs = 0;
        for (var seed = 1; seed <= 12; seed++)
            for (var round = 0; round < M11sArenaSplitState.Rounds; round++)
            {
                var at = M11sArenaSplitScenario.TowerCastAt[round] + M11sArenaSplitScenario.TowerResolves - 0.2f;
                var spots = At<M11sArenaSplitScenario>(seed, at);
                var towers = spots.GroupBy(s => (s.Value.X > 0f, s.Value.Y > 0f)).ToList();
                Assert.That(towers.Select(t => t.Count()), Is.All.EqualTo(2), $"seed {seed} round {round}");
                checkedPairs += towers.Count;
            }
        Assert.That(checkedPairs, Is.EqualTo(12 * 4 * M11sArenaSplitState.Rounds));
    }

    [Test]
    public void LeavingYourArenaSplitTowerHurtsEveryone()
        => Kr<M11sArenaSplitScenario>(MeleeDpsA)
            .TeleportAt(M11sArenaSplitScenario.TowerCastAt[0] + M11sArenaSplitScenario.TowerResolves - 0.5f, new Vector2(-9f, 0f))
            .At(M11sArenaSplitScenario.TowerCastAt[0] + M11sArenaSplitScenario.TowerResolves + 2f,
                p => Assert.That(p.Member(CasterDps)!.HasStatus(StatusId.DamageDown), Is.True))
            .Play();

    [Test]
    public void TheMarkedRunTheEastAndWestWalls()
    {
        for (var seed = 1; seed <= 6; seed++)
        {
            var spots = At<M11sEclipticScenario>(seed, M11sEclipticScenario.AtomicHitAt[0] - 0.1f);
            Assert.That(spots.Values.Count(p => p.X < -18f), Is.EqualTo(1), $"seed {seed} west");
            Assert.That(spots.Values.Count(p => p.X > 18f), Is.EqualTo(1), $"seed {seed} east");
        }
    }

    [Test]
    public void EachShadeSendsItsTetherToTheOppositeCornerClockwise()
        => Assert.That(Enumerable.Range(0, 4).Select(M11sEclipticKrAi.CornerForShade), Is.EqualTo(new[] { 1, 2, 3, 0 }));

    [Test]
    public void TheTankTakesTheSharedKickTowerThenTheOtherLeaves()
    {
        float[] times = [M11sEclipticScenario.KickCastAt[1] + M11sEclipticScenario.FirstKickAfter, M11sEclipticScenario.KickCastAt[1] + M11sEclipticScenario.FirstKickAfter + 1.9f];
        var spots = BotSpots.At<M11sEclipticScenario>(3, times, Index<M11sEclipticScenario>());
        Assert.That(spots[times[0]].Where(s => s.Value.Length() < 4f).Select(s => s.Key), Is.EquivalentTo(new[] { MainTank, OffTank }));
        Assert.That(spots[times[1]].Where(s => s.Value.Length() < 4f).Select(s => s.Key), Is.EquivalentTo(new[] { MainTank }));
    }
}
