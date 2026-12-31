using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Umad;
using AsuMech.Scenarios.Umad.P5Orchestra;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Tests.NegativeRun;
using ActionId = AsuMech.Scenarios.Umad.UmadConstants.ActionId;
using StatusId = AsuMech.Scenarios.Umad.UmadConstants.StatusId;

namespace AsuMech.Tests;

public class UmadP5OrchestraScenarioTests
{
    private const int Yan = 2;

    private static Type Orchestra(bool second) => second ? typeof(UmadP5Orchestra2Scenario) : typeof(UmadP5Orchestra1Scenario);

    [Test]
    public void EverySeatClearsEveryStrat([Values] bool second, [Range(0, 3)] int strat, [Values] PartyRole seat)
    {
        for (var seed = 1; seed <= 4; seed++)
        {
            var run = ScenarioRun.Execute(Orchestra(second), strat, seed, new ScenarioRunOptions { PlayerRole = seat });
            Assert.That(run.Passed, run.ToString());
        }
    }

    // The tank holding Kefka gets the Flare. Yan has them the other way round from everyone else.
    [Test]
    public void TheTankHoldingKefkaIsLeftWithTheFlareAndTheOtherWithTheHoly([Values] bool second, [Range(0, 3)] int strat)
    {
        var flare = second == (strat == Yan) ? MainTank : OffTank;
        var seen = false;
        ScenarioRun.Execute(Orchestra(second), strat, 1, new ScenarioRunOptions
        {
            StopAt = 9f,
            Probe = p =>
            {
                if (!p.Crossed(8.5f)) return;
                seen = true;
                foreach (var tank in new[] { MainTank, OffTank })
                {
                    Assert.That(p.Member(tank)!.HasStatus(StatusId.SurpriseFlare), Is.EqualTo(tank == flare), $"{tank} Flare");
                    Assert.That(p.Member(tank)!.HasStatus(StatusId.SurpriseHoly), Is.EqualTo(tank != flare), $"{tank} Holy");
                }
            },
        });
        Assert.That(seen);
    }

    [Test]
    public void AThirdFellForcesComesOnlyAfterTheSecondOrchestra([Values] bool second)
    {
        var hits = CastTimelines.SimRows(Orchestra(second), 0, 1, out var failure).Count(r => r["kind"] == "ability" && r["id"] == ActionId.FellForces_Tank.ToString());
        Assert.That(failure, Is.Null);
        Assert.That(hits, Is.EqualTo(second ? 3 : 2));
    }

    [Test]
    public void TheFirstHoliesAreThreeOfTheSixWhoAreNotTanks()
    {
        var hitOften = PerRole.All.ToDictionary(r => r, _ => 0);
        for (var seed = 0; seed < 600; seed++)
        {
            var state = new UmadP5OrchestraState(false, new Rng(seed), MainTank, new UmadP5OrchestraStateOverrides());
            Assert.That(state.FirstHolies.Distinct().Count(), Is.EqualTo(3));
            foreach (var role in state.FirstHolies) hitOften[role]++;
        }
        Assert.That(hitOften[MainTank] + hitOften[OffTank], Is.Zero);
        Assert.That(UmadP5OrchestraState.NonTanks.Select(r => hitOften[r]), Is.All.InRange(240, 360));
    }

    [Test]
    public void ASeatsHolyCanBePicked([Values] OrchestraJob job, [Range(1, 10)] int seed)
    {
        var overrides = new UmadP5OrchestraStateOverrides();
        overrides.Holy.Mine = job;
        var state = new UmadP5OrchestraState(false, new Rng(seed), CasterDps, overrides);
        Assert.That(state.FirstHolies.Contains(CasterDps), Is.EqualTo(job == OrchestraJob.HitFirst));
        Assert.That(state.FirstHolies, Has.Count.EqualTo(3));
    }

    [Test]
    public void ARollNoHostCouldHaveDealtIsRefused()
    {
        Assert.That(UmadP5OrchestraState.FromNetworkReplay(false, [RegenHealer, MeleeDpsA, CasterDps])?.FirstHolies, Is.EqualTo(new[] { RegenHealer, MeleeDpsA, CasterDps }));
        Assert.That(UmadP5OrchestraState.FromNetworkReplay(false, null), Is.Null);
        Assert.That(UmadP5OrchestraState.FromNetworkReplay(false, [RegenHealer, MeleeDpsA]), Is.Null, "two");
        Assert.That(UmadP5OrchestraState.FromNetworkReplay(false, [RegenHealer, RegenHealer, CasterDps]), Is.Null, "one twice");
        Assert.That(UmadP5OrchestraState.FromNetworkReplay(false, [OffTank, RegenHealer, CasterDps]), Is.Null, "a tank");
    }

    // ---- Where the strats stand ----

    [Test]
    public void TheThreeNotHitStepInAndTheHitStepOut([Values] bool second, [Range(0, 3)] int strat, [Range(1, 6)] int seed)
    {
        ScenarioRun.Execute(Orchestra(second), strat, seed, new ScenarioRunOptions
        {
            StopAt = 10.5f,
            Started = s => scenario = (UmadP5OrchestraScenario)s,
            Probe = p =>
            {
                if (!p.Crossed(UmadP5OrchestraScenario.SecondHitAt - 0.05f)) return;
                foreach (var role in UmadP5OrchestraState.NonTanks)
                {
                    var radius = UmadKr.Flat(p.Member(role)!.Position).Length();
                    Assert.That(radius, scenario!.LastState!.FirstHolies.Contains(role) ? Is.GreaterThan(11f) : Is.LessThan(8.2f), role.ToString());
                }
            },
        });
    }

    private UmadP5OrchestraScenario? scenario;

    [Test]
    public void TheKoreanRingPutsTanksNorthRangedAboveMeleeAndHealersSouth()
    {
        var at = UmadKr.At<UmadP5Orchestra1Scenario>(1, UmadP5OrchestraScenario.FirstHitAt - 0.05f);
        var expected = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = new(-3.6f, -9.3f), [OffTank] = new(3.8f, -9f), [RegenHealer] = new(-3.7f, 9f), [ShieldHealer] = new(3.7f, 9.1f),
            [MeleeDpsA] = new(-9.2f, 3.6f), [MeleeDpsB] = new(9f, 3.6f), [PhysRangedDps] = new(-9.2f, -4.3f), [CasterDps] = new(9f, -3.5f),
        };
        foreach (var (role, spot) in expected) Assert.That(Vector2.Distance(at[role], spot), Is.LessThan(0.5f), $"{role} at {at[role]}");
    }

    // ---- What kills ----

    private static NegativeRun<UmadP5Orchestra1Scenario> First(PartyRole player, OrchestraJob? job = null)
        => Negative<UmadP5Orchestra1Scenario>(player).Seed(1).Overrides<UmadP5OrchestraStateOverrides>(o =>
        {
            if (job is { } j) o.Holy[player] = j;
        });

    [Test]
    public void TakingBothHoliesKills()
        => First(MeleeDpsA, OrchestraJob.HitFirst)
            .TeleportAt(9.5f, to: new(0f, 1f))
            .ShouldKill(ActionId.OrchestraHoly, MeleeDpsA)
            .ShouldKillNoOneElse();

    [Test]
    public void TanksTooCloseForTheFirstFlaresKillOneAnother()
        => First(OffTank)
            .TeleportAt(6f, to: new(2f, -9f))
            .ShouldKill(ActionId.OrchestraFlare, MainTank, OffTank);

    [Test]
    public void AChaoticFlareTakenAloneKills()
        => First(OffTank)
            .TeleportAt(9.8f, to: new(14f, -10f))
            .ShouldKill(ActionId.ChaoticFlare, OffTank);

    [Test]
    public void AHolyTankWithoutAnInvulnDies()
        => First(OffTank)
            .WithMitigationChecks()
            .TeleportAt(11.5f, to: new(0f, -8.7f))
            .ShouldKill(ActionId.ChaoticHoly, OffTank);

    [TestCase((ushort)82)]
    [TestCase((ushort)409)]
    [TestCase((ushort)810)]
    [TestCase((ushort)1836)]
    public void AnyTanksInvulnCarriesTheHolyTankThroughBothFellForces(ushort invuln)
        => First(OffTank)
            .WithMitigationChecks()
            .TeleportAt(11.5f, to: new(0f, -8.7f))
            .At(12.5f, p => p.Member(OffTank)!.AddStatus(invuln, 10f))
            .ShouldKillNoOneElse();

    [Test]
    public void StayingUnderKefkaForTheBigFlareKills()
        => First(MeleeDpsA)
            .TeleportAt(13f, to: new(0f, 0f))
            .ShouldKill(ActionId.FlareDiffusion, MeleeDpsA);

    [Test]
    public void TheThirdFellForcesTakenAloneKills()
        => Negative<UmadP5Orchestra2Scenario>(OffTank)
            .Seed(1)
            .FreezeAt(21.4f)
            .ShouldKill(ActionId.FellForces_Tank, MainTank)
            .ShouldKillNoOneElse();
}
