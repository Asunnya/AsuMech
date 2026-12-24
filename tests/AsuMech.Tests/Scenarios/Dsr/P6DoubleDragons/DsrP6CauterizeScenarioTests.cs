using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Dsr.P6DoubleDragons;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Second half, pinned like the first. Fire on H1, H2 and the caster for the second Wyrmsbreath; north
// wing with the head up and Hot Wing, so the party waits east in the middle strip; Nidhogg dives the
// west half of the north wall. The Vow started on the ranged, so M1 takes the third pass.
public class DsrP6CauterizeScenarioTests
{
    private static void Pinned(DsrP6DoubleDragonsStateOverrides o) => DsrP6DoubleDragonsScenarioTests.Pinned(o);

    [Test]
    public void NobodyTakingTheThirdPassWipes()
        => Negative<DsrP6CauterizeScenario>(MeleeDpsA)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .At(99.5f, p =>
            {
                Assert.That(p.Member(OffTank)!.HasStatus(StatusId.MortalVow));
                Assert.That(p.Member(MainTank)!.HasStatus(StatusId.MortalAtonement));
                Assert.That(p.Member(PhysRangedDps)!.HasStatus(StatusId.MortalAtonement));
            })
            .TeleportAt(125f, to: new Vector2(10f, 10f))
            .ShouldKill(ActionId.MortalVowPass, AllBut());

    [Test]
    public void StandingUnderTheSecondWingKills()
        => Negative<DsrP6CauterizeScenario>(CasterDps)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(121f, to: new Vector2(19f, -2f))
            .ShouldKill(ActionId.HallowedWingsNorth, CasterDps);

    [Test]
    public void StandingFarWhenTheHeadIsUpKills()
        => Negative<DsrP6CauterizeScenario>(MeleeDpsB)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(121.5f, to: new Vector2(-10f, 2f))
            .ShouldKill(ActionId.HallowedPlume, MeleeDpsB, MainTank);

    [Test]
    public void StaticSpotsTakeExactlyOneBreathEach()
        => Negative<DsrP6CauterizeScenario>(MeleeDpsB)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .At(143f, p =>
            {
                var roles = new[] { RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps };
                Assert.That(roles.Count(r => p.Member(r)!.HasStatus(StatusId.Boiling)), Is.EqualTo(3));
                Assert.That(roles.Count(r => p.Member(r)!.HasStatus(StatusId.Freezing)), Is.EqualTo(3));
            })
            .TeleportAt(160f, to: new Vector2(0f, -5f))
            .ShouldKill(ActionId.TouchdownHit, MeleeDpsB);

    // LPDU 5 north 1 south: H1 south, H2 north middle, DPS stretch across (fire east, ice west), melee
    // on the outer spot. When both healers share a tether, H2 takes the free inner spot on its side
    // and the last DPS of the crowded side takes the middle.
    private static IEnumerable<TestCaseData> FiveNorthOneSouthCases()
    {
        yield return new TestCaseData(new[] { RegenHealer, MeleeDpsA, CasterDps }, new Dictionary<PartyRole, Vector2>
        {
            [RegenHealer] = new(0f, 19.6f), [ShieldHealer] = new(0f, -19.7f),
            [MeleeDpsA] = new(13.4f, -14.7f), [CasterDps] = new(7.5f, -18.5f),
            [MeleeDpsB] = new(-13.4f, -14.7f), [PhysRangedDps] = new(-7.5f, -18.5f),
        }).SetName("HealersSplit");
        yield return new TestCaseData(new[] { RegenHealer, ShieldHealer, CasterDps }, new Dictionary<PartyRole, Vector2>
        {
            [RegenHealer] = new(0f, 19.6f), [PhysRangedDps] = new(0f, -19.7f),
            [CasterDps] = new(13.4f, -14.7f), [ShieldHealer] = new(7.5f, -18.5f),
            [MeleeDpsA] = new(-13.4f, -14.7f), [MeleeDpsB] = new(-7.5f, -18.5f),
        }).SetName("HealersShareFire");
        yield return new TestCaseData(new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps }, new Dictionary<PartyRole, Vector2>
        {
            [RegenHealer] = new(0f, 19.6f), [PhysRangedDps] = new(0f, -19.7f),
            [MeleeDpsA] = new(13.4f, -14.7f), [MeleeDpsB] = new(7.5f, -18.5f),
            [CasterDps] = new(-13.4f, -14.7f), [ShieldHealer] = new(-7.5f, -18.5f),
        }).SetName("HealersShareIce");
    }

    [TestCaseSource(nameof(FiveNorthOneSouthCases))]
    public void LpduSecondWyrmsbreathIsFiveNorthOneSouth(PartyRole[] fire, Dictionary<PartyRole, Vector2> expected)
    {
        var checkedIt = false;
        var run = ScenarioRun.Execute(typeof(DsrP6CauterizeScenario), 1, 3, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => { Pinned((DsrP6DoubleDragonsStateOverrides)o); ((DsrP6DoubleDragonsStateOverrides)o).SecondNidhoggTethers = fire; },
            Probe = p =>
            {
                if (!p.Crossed(DsrP6DoubleDragonsScenario.SecondBreathsLand - 0.05f)) return;
                foreach (var (role, at) in expected)
                {
                    var pos = p.Member(role)!.Position;
                    Assert.That(Vector2.Distance(new Vector2(pos.X, pos.Z), at), Is.LessThan(0.3f), role.ToString());
                }
                Assert.That(p.Member(OffTank)!.Position.X, Is.LessThan(-15f));
                Assert.That(p.Member(MainTank)!.Position.X, Is.GreaterThan(15f));
                checkedIt = true;
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(checkedIt, Is.True);
    }

    [Test]
    public void SharingAnIceBreathKillsBoth()
        => Negative<DsrP6CauterizeScenario>(MeleeDpsB)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(140f, to: new Vector2(2.6f, -9.3f))
            .ShouldKill(ActionId.IceBreath, MeleeDpsB, MeleeDpsA);

    [Test]
    public void DeepFreezeInHraesvelgrsDiveKills()
        => Negative<DsrP6CauterizeScenario>(MeleeDpsA)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(152f, to: new Vector2(6.5f, -8f))
            .ShouldKill(ActionId.CauterizeHraesvelgr, MeleeDpsA);

    [Test]
    public void StandingInFrontOfTheTankKills()
        => Negative<DsrP6CauterizeScenario>(ShieldHealer)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(152f, to: new Vector2(9f, -21.5f))
            .ShouldKill(ActionId.CauterizeHraesvelgr, ShieldHealer);

    [Test]
    public void MovingWithPyreticKills()
        => Negative<DsrP6CauterizeScenario>(ShieldHealer)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(153.6f, to: new Vector2(9f, -8f))
            .ShouldKill(ActionId.CauterizeHraesvelgr, ShieldHealer);

    // OCE runs the static second Wyrmsbreath mirrored by role: H2, the caster and M2 north, H1, R and M1
    // south; both tanks invuln Cauterize and the ranged takes the last Vow.
    [Test]
    public void OceStaticSecondWyrmsbreathTankInvulnsAndRangedTakesTheLastVow()
    {
        var checkedSpots = false;
        var checkedInvuln = false;
        var run = ScenarioRun.Execute(typeof(DsrP6CauterizeScenario), 2, 3, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => Pinned((DsrP6DoubleDragonsStateOverrides)o),
            Probe = p =>
            {
                if (p.Crossed(DsrP6DoubleDragonsScenario.SecondBreathsLand - 0.05f))
                {
                    var expected = new Dictionary<PartyRole, Vector2>
                    {
                        [ShieldHealer] = new(0f, -19.5f), [CasterDps] = new(7.6f, -17.8f), [MeleeDpsB] = new(2.1f, -9.3f),
                        [RegenHealer] = new(0.1f, 19f), [PhysRangedDps] = new(-7.5f, 18f), [MeleeDpsA] = new(-2.75f, 9.7f),
                    };
                    foreach (var (role, at) in expected)
                    {
                        var pos = p.Member(role)!.Position;
                        Assert.That(Vector2.Distance(new Vector2(pos.X, pos.Z), at), Is.LessThan(0.6f), role.ToString());
                    }
                    checkedSpots = true;
                }
                if (p.Crossed(DsrP6DoubleDragonsScenario.CauterizeLands - 0.05f))
                {
                    Assert.That(AsuMech.Scenarios.Legacy.DamageSolver.IsInvulnerable(p.Member(MainTank)!), Is.True);
                    Assert.That(AsuMech.Scenarios.Legacy.DamageSolver.IsInvulnerable(p.Member(OffTank)!), Is.True);
                    checkedInvuln = true;
                }
                if (p.Crossed(DsrP6DoubleDragonsScenario.VowPasses[3] + 0.5f))
                    Assert.That(p.Member(PhysRangedDps)!.HasStatus(StatusId.MortalVow), Is.True);
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(checkedSpots && checkedInvuln, Is.True);
    }

    [Test]
    public void NaSecondWyrmsbreathHasTheCasterNorthEastAndTheRangedSouthWest()
        => Negative<DsrP6CauterizeScenario>(MeleeDpsB)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .At(DsrP6DoubleDragonsScenario.SecondBreathsLand - 0.05f, p =>
            {
                Assert.That(Vector3.Distance(p.Member(CasterDps)!.Position, new Vector3(7.6f, 0f, -17.8f)), Is.LessThan(0.6f));
                Assert.That(Vector3.Distance(p.Member(PhysRangedDps)!.Position, new Vector3(-7.5f, 0f, 18f)), Is.LessThan(0.6f));
            })
            .ShouldKillNoOneElse();
}
