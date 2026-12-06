using System.Numerics;
using AsuMech.Scenarios.Dsr.P2Thordan;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
public class DsrP2ThordanScenarioTests
{
    private static readonly AsuMech.Core.Game.Party.PartyRole[] Everyone =
        [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    [Test]
    public void BroadSwingCutsRightLeftBackOrLeftRightBack()
    {
        Assert.That(DsrP2ThordanScenario.BroadSwingOffset(true, 0), Is.EqualTo(-MathF.PI / 3f));
        Assert.That(DsrP2ThordanScenario.BroadSwingOffset(true, 1), Is.EqualTo(MathF.PI / 3f));
        Assert.That(DsrP2ThordanScenario.BroadSwingOffset(false, 0), Is.EqualTo(MathF.PI / 3f));
        Assert.That(DsrP2ThordanScenario.BroadSwingOffset(false, 2), Is.EqualTo(MathF.PI));
    }

    [Test]
    public void TheMeteorsTabPlaysOnlyTheMeteorsAndTheBotsClearThem([Values(1, 2, 3)] int seed)
    {
        float? firstTick = null;
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => ((DsrP2ThordanStateOverrides)o).Practice = DsrP2Practice.Meteors,
            Probe = p => firstTick ??= p.Game.World.Events.Elapsed,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(firstTick, Is.GreaterThanOrEqualTo(119.67f));
        Assert.That(run.Elapsed, Is.LessThan(160f));
    }

    [Test]
    public void StandingStillInTheStackDiesToMercyConcealed()
        => Negative<DsrP2ThordanScenario>(MeleeDpsA)
            .TeleportAt(13f, to: new Vector2(0f, 6f))
            .ShouldKill(ActionId.AscalonsMercyConcealedCone, MeleeDpsA);

    [Test]
    public void SharingALightningCircleKillsBoth()
        => Negative<DsrP2ThordanScenario>(MainTank)
            .Overrides<DsrP2ThordanStateOverrides>(o =>
            {
                o.SafeLineBearing = 0f;
                o.GuerriqueBearing = 90f;
            })
            .TeleportAt(43f, to: new Vector2(0f, -11.8f))
            .ShouldKill(ActionId.LightningStormHit, MainTank, OffTank);

    [Test]
    public void StandingOnGuerriqueDiesToTheFirstHeavyImpact()
        => Negative<DsrP2ThordanScenario>(CasterDps)
            .Overrides<DsrP2ThordanStateOverrides>(o =>
            {
                o.SafeLineBearing = 90f;
                o.GuerriqueBearing = 90f;
            })
            .TeleportAt(44f, to: new Vector2(12.8f, 0f))
            .ShouldKill(ActionId.HeavyImpact, CasterDps);

    [Test]
    public void TakingTheOneSwordPlungeAloneIsLethal()
        => Negative<DsrP2ThordanScenario>(MeleeDpsA)
            .Overrides<DsrP2ThordanStateOverrides>(o =>
            {
                o.SanctityClockwise = true;
                o.DarkKnightBearing = 45f;
                o.FirstPlungeTarget = MeleeDpsA;
                o.SecondPlungeTarget = OffTank;
            })
            .TeleportAt(112f, to: Flat(AtBearing(147f, 20f)))
            .ShouldKill(ActionId.SacredSever, MeleeDpsA);

    [Test]
    public void DroppingMeteorsOnTheSameSpotSetsOffHolyImpact()
        => Negative<DsrP2ThordanScenario>(MeleeDpsA)
            .Overrides<DsrP2ThordanStateOverrides>(o => o.MeteorTargets = [MeleeDpsA, MeleeDpsB])
            .TeleportAt(137f, to: new Vector2(0f, -19f))
            .ShouldKill(ActionId.HolyImpact, Everyone);

    [Test]
    public void MissingTheKnockbackIntoTheLastTowersWipes()
        => Negative<DsrP2ThordanScenario>(RegenHealer)
            .Overrides<DsrP2ThordanStateOverrides>(o => o.MeteorTargets = [MeleeDpsA, MeleeDpsB])
            .TeleportAt(140f, to: Flat(AtBearing(22.5f, 1f)))
            .ShouldKill(ActionId.EternalConviction, Everyone);

    [Test]
    public void StandingInAnotherDefamationKillsBothDefamationTargets()
        => Negative<DsrP2ThordanScenario>(RegenHealer)
            .Overrides<DsrP2ThordanStateOverrides>(o =>
            {
                o.ThordanBearing = 0f;
                o.Defamations = [RegenHealer, ShieldHealer, MeleeDpsA];
            })
            .TeleportAt(59f, to: new Vector2(0f, 20f))
            .ShouldKill(ActionId.SkywardLeap, RegenHealer, ShieldHealer);

    [Test]
    public void WalkingIntoAFirePuddleBleedsOut()
        => Negative<DsrP2ThordanScenario>(CasterDps)
            .Overrides<DsrP2ThordanStateOverrides>(o => o.MeteorTargets = [MainTank, OffTank])
            .TeleportAt(140f, to: Flat(AtBearing(45f, 12f)))
            .ShouldKill(ActionId.HeavensStakeCircle, CasterDps);

    [Test]
    public void StayingInTheIcePuddleAsItSettlesBleedsOut()
        => Negative<DsrP2ThordanScenario>(CasterDps)
            .Overrides<DsrP2ThordanStateOverrides>(o => o.MeteorTargets = [MainTank, OffTank])
            .TeleportAt(136.77f, to: Flat(AtBearing(180f, 10f)))
            .ShouldKill(ActionId.HiemalStormHit, CasterDps);

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);

    // Who stands within 10y of the centre is pushed unless knockback immunity covers them.
    [Test]
    public void FaithUnmovingSparesWhoeverCarriesKnockbackImmunity()
    {
        const float faithUnmoving = 146.97f;
        var moves = new ForcedMoves();
        var near = new List<AsuMech.Core.Game.Party.PartyRole>();
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = faithUnmoving + 1f,
            Probe = p =>
            {
                if (!p.Crossed(faithUnmoving - 0.05f)) return;
                moves.Watch(p);
                near.AddRange(Everyone.Where(r => p.Member(r) is { } m && new Vector2(m.Position.X, m.Position.Z).Length() < 9.5f));
                foreach (var role in near.Skip(1)) p.Member(role)!.AddStatus(AsuMech.Core.UserActions.KnockbackImmunity.InnerStrength, 6f);
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(near, Has.Count.GreaterThanOrEqualTo(2), "members in the knockback's reach");
        Assert.Multiple(() =>
        {
            Assert.That(moves.Moved(near[0], faithUnmoving - 0.1f, faithUnmoving + 0.5f), Is.True, $"{near[0]} has no immunity");
            foreach (var role in near.Skip(1))
                Assert.That(moves.Moved(role, faithUnmoving - 0.1f, faithUnmoving + 0.5f), Is.False, $"{role} is immune");
        });
    }
}
