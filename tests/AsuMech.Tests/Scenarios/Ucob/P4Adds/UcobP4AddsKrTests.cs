using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Ucob;
using AsuMech.Scenarios.Ucob.P4Adds;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Ucob.UcobConstants;
using static AsuMech.Tests.NegativeRun;
using static AsuMech.Tests.UcobKr;
using Scenario = AsuMech.Scenarios.Ucob.P4Adds.UcobP4AddsScenario;

namespace AsuMech.Tests;

public class UcobP4AddsKrTests
{
    private static readonly int Kr = Index<Scenario>();

    private static NegativeRun<Scenario> Adds(PartyRole player) => Negative<Scenario>(player, Kr);

    [Test]
    public void TheStratPutsTheOffTankOnTwintaniaUnlessTheUserPicked()
    {
        Assert.Multiple(() =>
        {
            var free = new UcobP4AddsState(new Rng(1));
            free.StratPutsOnTwintania(OffTank);
            Assert.That(free.TwintaniaTank, Is.EqualTo(OffTank));
            Assert.That(free.NaelTank, Is.EqualTo(MainTank));
            var picked = new UcobP4AddsState(new Rng(1), new UcobP4AddsStateOverrides { TwintaniaTank = MainTank });
            picked.StratPutsOnTwintania(OffTank);
            Assert.That(picked.TwintaniaTank, Is.EqualTo(MainTank));
        });
    }

    [Test]
    public void AReplayedStateKeepsTheHostsTank()
    {
        var state = UcobP4AddsState.FromNetworkReplay(MainTank, [0, 2], [[MeleeDpsA, MeleeDpsB, PhysRangedDps], [MeleeDpsA, MeleeDpsB, CasterDps]])!;
        state.StratPutsOnTwintania(OffTank);
        Assert.That(state.TwintaniaTank, Is.EqualTo(MainTank));
    }

    [TestCase(null, OffTank)]
    [TestCase(MainTank, MainTank)]
    public void TheTanksTradeBossesWithoutTradingPlaces(PartyRole? picked, PartyRole onTwintania)
    {
        var onNael = onTwintania == MainTank ? OffTank : MainTank;
        Vector2 left = default, right = default;
        Adds(PhysRangedDps)
            .Overrides<UcobP4AddsStateOverrides>(o => o.TwintaniaTank = picked)
            .At(66f, p =>
            {
                (left, right) = (At(p, onTwintania), At(p, onNael));
                Assert.That(left.X, Is.LessThan(-3f));
                Assert.That(right.X, Is.GreaterThan(3f));
                Assert.That(FacedTank(p, BNpcBaseId.Twintania), Is.EqualTo(onTwintania));
                Assert.That(FacedTank(p, BNpcBaseId.NaelDeusDarnus), Is.EqualTo(onNael));
            })
            .At(80f, p =>
            {
                Assert.That(Vector2.Distance(At(p, onTwintania), left), Is.LessThan(0.5f));
                Assert.That(Vector2.Distance(At(p, onNael), right), Is.LessThan(0.5f));
                Assert.That(FacedTank(p, BNpcBaseId.Twintania), Is.EqualTo(onNael));
                Assert.That(FacedTank(p, BNpcBaseId.NaelDeusDarnus), Is.EqualTo(onTwintania));
            })
            .ShouldKillNoOneElse();
    }

    [Test]
    public void ThePhysicalRangedDrawsLiquidHellAcrossTheWestTowardMarkerFour()
    {
        var baits = new List<Vector2>();
        var run = Adds(MainTank);
        foreach (var drop in Scenario.LiquidHellDrops[0]) run = run.At(drop - 0.02f, p => baits.Add(At(p, PhysRangedDps)));
        run.ShouldKillNoOneElse();
        Assert.That(baits.Select(b => b.X), Is.Ordered.Ascending);
        Assert.That(baits.Select(b => b.X), Is.All.LessThan(-5f));
        Assert.That(baits.Select(b => b.Y), Is.Ordered.Ascending);
        foreach (var neurolink in new[] { UcobP4AddsTuuflessAi.TopLeftNeurolink, UcobP4AddsTuuflessAi.BottomNeurolink })
            Assert.That(baits.Select(b => Vector2.Distance(b, neurolink)), Is.All.GreaterThan(UcobLiquidHell.PuddleRadius));
    }

    [TestCase(PhysRangedDps)]
    [TestCase(CasterDps)]
    public void AnUnmarkedRangedWaitsEastOfThePuddles(PartyRole unmarked)
        => Adds(MainTank)
            .Overrides<UcobP4AddsStateOverrides>(o => o.HatchTargets = [Dps.Except([unmarked]).ToList(), Dps.Except([unmarked]).ToList()])
            .At(Scenario.TwisterSnapshots[0] - 0.1f, p => Assert.That(At(p, unmarked).X, Is.GreaterThan(12f)))
            .ShouldKillNoOneElse();

    [Test]
    public void TheRavenSpreadCentresOnTheTwintaniaTankWithTheNaelTankNorth()
    {
        const int dynamoRavenBeam = 1;
        Adds(PhysRangedDps)
            .Overrides<UcobP4AddsStateOverrides>(o => o.FirstQuote = dynamoRavenBeam)
            .At(Scenario.QuoteMoves[0][1] - 0.05f, p =>
            {
                Assert.That(At(p, OffTank).Length(), Is.LessThan(1f));
                Assert.That(Vector2.Distance(At(p, MainTank), new(0f, -7.4f)), Is.LessThan(1f));
                Assert.That(At(p, RegenHealer).X, Is.LessThan(-6f));
                Assert.That(At(p, ShieldHealer).X, Is.GreaterThan(6f));
            })
            .ShouldKillNoOneElse();
    }

    [Test]
    public void ABaiterWhoStopsRunningBurns()
        => Adds(PhysRangedDps)
            .FreezeAt(Scenario.LiquidHellDrops[0][0] + 0.1f)
            .ShouldKill(ActionId.LiquidHell, PhysRangedDps);

    [Test]
    public void BotPeersPlayItWithTheHostsTank([Values(null, MainTank)] PartyRole? picked)
    {
        var host = new PlayerSeat(MeleeDpsA);
        var peers = PerRole.All.Where(r => r != host.Role).Select(r => new PlayerSeat(r)).ToList();
        var run = MultiplayerRun.Play(typeof(Scenario), Kr, 1, host, peers, configure: client =>
        {
            if (client.Name == "Host")
                client.Do(() => ((UcobP4AddsStateOverrides)client.Game.Catalog.Scenarios.OfType<Scenario>().Single().SettingsOverrides).TwintaniaTank = picked);
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Deaths, Is.Empty, () => string.Join(", ", run.Deaths.Select(d => $"{d.Role}: {d.Cause} at {d.Time:F1}s")));
    }

    private static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
}
