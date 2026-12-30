using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Ucob.P5GoldenBahamut;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Ucob.UcobConstants;
using static AsuMech.Tests.NegativeRun;
using static AsuMech.Tests.UcobKr;
using Scenario = AsuMech.Scenarios.Ucob.P5GoldenBahamut.UcobP5GoldenBahamutScenario;

namespace AsuMech.Tests;

public class UcobP5GoldenBahamutKrTests
{
    private static readonly int Kr = Index<Scenario>();

    private static NegativeRun<Scenario> GoldenBahamut(PartyRole player) => Negative<Scenario>(player, Kr);

    [TestCase(MainTank)]
    [TestCase(OffTank)]
    public void TheFirstAndThirdAkhMornAreTakenAloneAndTheOthersShared(PartyRole first)
    {
        var second = UcobP5GoldenBahamutState.OtherTank(first);
        var run = GoldenBahamut(PhysRangedDps).Overrides<UcobP5GoldenBahamutStateOverrides>(o => o.FirstInvulnTank = first);
        PartyRole[] holders = [first, first, second, first];
        for (var k = 0; k < holders.Length; k++)
        {
            var (akhMorn, holder, alone) = (k, holders[k], k is 0 or 2);
            run = run.At(Scenario.AkhMornCasts[k] + Scenario.AkhMornResolve - 0.5f, p =>
            {
                Assert.That(CastTarget(p, BNpcBaseId.BahamutPrime), Is.EqualTo(holder), $"Akh Morn {akhMorn + 1}");
                Assert.That(IsInvulnerable(p, holder), Is.EqualTo(alone), $"Akh Morn {akhMorn + 1}");
                var together = Vector2.Distance(At(p, MainTank), At(p, OffTank)) < 2f;
                Assert.That(together, Is.EqualTo(!alone), $"Akh Morn {akhMorn + 1}");
            });
        }
        run.ShouldKillNoOneElse();
    }

    [Test]
    public void TheLimitBreakCoversBothSharedAkhMorns()
    {
        var covered = new bool[4];
        var run = GoldenBahamut(PhysRangedDps).WithMitigationChecks();
        for (var k = 0; k < covered.Length; k++)
        {
            var akhMorn = k;
            run = run.At(Scenario.AkhMornCasts[k] + Scenario.AkhMornResolve - 0.1f, p => covered[akhMorn] = IsUnderTankLimitBreak(p, MainTank));
        }
        run.ShouldKillNoOneElse();
        Assert.That(covered, Is.EqualTo(new[] { false, true, false, true }));
    }

    [Test]
    public void TheFirstAkhMornWithoutAnInvulnKills()
        => GoldenBahamut(MainTank)
            .WithMitigationChecks()
            .TeleportAt(Scenario.AkhMornCasts[0] + 1f, to: new(0f, -3f))
            .ShouldKill(ActionId.AkhMorn, MainTank);

    [Test]
    public void TheOtherStratsKeepSharingTheFirstAkhMorn([Values(0, 1)] int strat)
        => Negative<Scenario>(PhysRangedDps, strat)
            .At(Scenario.AkhMornCasts[0] + Scenario.AkhMornResolve - 0.5f, p => Assert.That(IsInvulnerable(p, MainTank), Is.False))
            .At(Scenario.AkhMornCasts[1] + Scenario.AkhMornResolve - 0.5f, p => Assert.That(IsInvulnerable(p, MainTank)))
            .ShouldKillNoOneElse();

    [Test]
    public void BotPeersFollowTheHostsInvulnOrder([Values(MainTank, OffTank)] PartyRole first)
    {
        var host = new PlayerSeat(MeleeDpsA);
        var peers = PerRole.All.Where(r => r != host.Role).Select(r => new PlayerSeat(r)).ToList();
        var run = MultiplayerRun.Play(typeof(Scenario), Kr, 1, host, peers, configure: client =>
        {
            if (client.Name == "Host")
                client.Do(() => ((UcobP5GoldenBahamutStateOverrides)client.Game.Catalog.Scenarios.OfType<Scenario>().Single().SettingsOverrides).FirstInvulnTank = first);
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Deaths, Is.Empty, () => string.Join(", ", run.Deaths.Select(d => $"{d.Role}: {d.Cause} at {d.Time:F1}s")));
    }
}
