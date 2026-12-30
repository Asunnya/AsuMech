using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Ucob;
using AsuMech.Scenarios.Ucob.P2Nael;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Ucob.UcobConstants;
using static AsuMech.Tests.NegativeRun;
using static AsuMech.Tests.UcobKr;
using Scenario = AsuMech.Scenarios.Ucob.P2Nael.UcobP2NaelScenario;

namespace AsuMech.Tests;

public class UcobP2NaelKrTests
{
    private static readonly int Kr = Index<Scenario>();

    private static NegativeRun<Scenario> Nael(PartyRole player) => Negative<Scenario>(player, Kr);

    [Test]
    public void TheOffTankTakesTheOpeningDiveUnderAnInvulnAndTheMainTankProvokesAtBahamutsFavor()
        => Nael(PhysRangedDps)
            .At(Scenario.DalamudDive + 0.1f, p =>
            {
                Assert.That(Vector2.Distance(Enemy(p, BNpcBaseId.NaelDeusDarnus), At(p, OffTank)), Is.LessThan(1.5f));
                Assert.That(IsInvulnerable(p, OffTank));
            })
            .At(Scenario.ClawStarts[0] + 3.3f, p => Assert.That(IsInvulnerable(p, OffTank)))
            .At(Scenario.BahamutsFavor - 0.5f, p => Assert.That(FacedTank(p, BNpcBaseId.NaelDeusDarnus), Is.EqualTo(OffTank)))
            .At(Scenario.BahamutsFavor + 4f, p => Assert.That(FacedTank(p, BNpcBaseId.NaelDeusDarnus), Is.EqualTo(MainTank)))
            .ShouldKillNoOneElse();

    [Test]
    public void OnTheOtherStratsTheMainTankHoldsHerThroughout([Values(0, 1)] int strat)
        => Negative<Scenario>(PhysRangedDps, strat)
            .At(Scenario.DalamudDive + 0.1f, p => Assert.That(FacedTank(p, BNpcBaseId.NaelDeusDarnus), Is.EqualTo(MainTank)))
            .At(Scenario.BahamutsFavor - 0.5f, p => Assert.That(FacedTank(p, BNpcBaseId.NaelDeusDarnus), Is.EqualTo(MainTank)))
            .ShouldKillNoOneElse();

    [Test]
    public void ADamageDealerBesideTheOffTankDiesToTheOpeningDive()
        => Nael(CasterDps)
            .TeleportAt(Scenario.DalamudDive - 0.2f, to: new(5f, -5f))
            .ShouldKill(ActionId.DalamudDive, CasterDps)
            .ShouldKillNoOneElse();

    [Test]
    public void SheIsHeldInTheMiddleWithTheWholePartySouthOfHer([Range(0, 4)] int seed)
        => Nael(PhysRangedDps).Seed(seed)
            .At(35.5f, p =>
            {
                var nael = Enemy(p, BNpcBaseId.NaelDeusDarnus);
                Assert.That(nael.Length(), Is.LessThan(1f));
                Assert.That(PerRole.All.Select(r => At(p, r).Y - nael.Y), Is.All.GreaterThan(2f));
            })
            .ShouldKillNoOneElse();

    [TestCase(RegenHealer, MeleeDpsA)]
    [TestCase(CasterDps, PhysRangedDps)]
    [TestCase(OffTank, CasterDps)]
    [TestCase(ShieldHealer, OffTank)]
    public void TheFirstThundersGoBehindHerLeftAndRightByPriority(PartyRole left, PartyRole right)
    {
        var splash = Scenario.ThunderMarks[0] + Scenario.ThunderstruckAfterMark + Scenario.ThunderstruckSeconds;
        Nael(MeleeDpsB)
            .Overrides<UcobP2NaelStateOverrides>(o => o.ThunderTargets = [[right, left], [MeleeDpsA, MeleeDpsB], [MeleeDpsA, MeleeDpsB], [MeleeDpsA, MeleeDpsB]])
            .At(splash - 0.2f, p =>
            {
                var nael = Enemy(p, BNpcBaseId.NaelDeusDarnus);
                Assert.That(At(p, left).X, Is.LessThan(nael.X - 3f), $"{left}");
                Assert.That(At(p, right).X, Is.GreaterThan(nael.X + 3f), $"{right}");
                Assert.That(new[] { left, right }.Select(r => At(p, r).Y), Is.All.LessThan(nael.Y - 3f));
            })
            .Play();
    }

    [Test]
    public void TheRavenSpreadTurnsWithHerHead([Range(1, 6)] int seed)
        => Nael(PhysRangedDps).Seed(seed)
            .At(Scenario.QuoteMoves[2][0] - 0.1f, p =>
            {
                var nael = Enemy(p, BNpcBaseId.NaelDeusDarnus);
                var head = Vector2.Normalize(At(p, MainTank) - nael);
                float Ahead(PartyRole r) => Vector2.Dot(At(p, r) - nael, head);
                Assert.That(Ahead(OffTank), Is.LessThan(-3f), "ST behind her");
                Assert.That(new[] { RegenHealer, ShieldHealer }.Select(Ahead), Is.All.GreaterThan(6f), "healers in front");
                Assert.That(new[] { PhysRangedDps, CasterDps }.Select(Ahead), Is.All.LessThan(-6f), "ranged behind");
                Assert.That(new[] { MeleeDpsA, MeleeDpsB }.Select(r => MathF.Abs(Ahead(r))), Is.All.LessThan(1.5f), "melee on her flanks");
            })
            .ShouldKillNoOneElse();

    // ---- Divebombs ----

    private static IEnumerable<int[]> EveryDragonLayout()
        => from a in Enumerable.Range(0, 8)
           from b in Enumerable.Range(a + 1, 8 - a - 1)
           from c in Enumerable.Range(b + 1, 8 - b - 1)
           from d in Enumerable.Range(c + 1, 8 - c - 1)
           from e in Enumerable.Range(d + 1, 8 - d - 1)
           select new[] { a, b, c, d, e };

    [TestCaseSource(nameof(EveryDragonLayout))]
    public void EveryDiveIsBaitedBetweenItsDragonsOrRightBesideThem(int a, int b, int c, int d, int e)
    {
        PartyRole[] baiters = [RegenHealer, CasterDps, MeleeDpsA];
        var spots = new float[3];
        var run = Nael(PhysRangedDps)
            .Overrides<UcobP2NaelStateOverrides>(o =>
            {
                o.Push = NaelPush.DivebombsOnly;
                o.DragonSlots = [a, b, c, d, e];
                for (var i = 0; i < baiters.Length; i++) o.DivebombPicks[i] = baiters[i];
            });
        for (var i = 0; i < baiters.Length; i++)
        {
            var dive = i;
            run = run.At(Scenario.DivebombLocks[i] - 0.02f, p => spots[dive] = Bearing(At(p, baiters[dive])));
        }
        run.ShouldKillNoOneElse();

        var threeTogether = b == a + 1 && c == b + 1;
        Assert.Multiple(() =>
        {
            if (b > a + 1) Between(spots[0], a, b);
            else if (threeTogether) CounterClockwiseOf(spots[0], a);
            else Beside(spots[0], a, b);
            if (threeTogether && d > c + 1) ClockwiseOf(spots[1], c);
            else Beside(spots[1], c, c);
            if (e > d + 1) Between(spots[2], d, e);
            else Beside(spots[2], d, e);
        });

        static void Between(float bait, int from, int to) => Assert.That(AngleBetween(bait, (from + to) * 22.5f), Is.LessThan(5f), $"between {from} and {to}, at {bait:F0}");
        static void ClockwiseOf(float bait, int dragon) => Assert.That((bait - dragon * 45f + 360f) % 360f, Is.InRange(10f, 40f), $"clockwise of {dragon}, at {bait:F0}");
        static void CounterClockwiseOf(float bait, int dragon) => Assert.That((dragon * 45f - bait + 360f) % 360f, Is.InRange(10f, 40f), $"counter-clockwise of {dragon}, at {bait:F0}");
        static void Beside(float bait, int first, int last)
            => Assert.That((bait - last * 45f + 360f) % 360f is > 10f and < 40f || (first * 45f - bait + 360f) % 360f is > 10f and < 40f, $"beside {first}-{last}, at {bait:F0}");
    }

    [Test]
    public void ABaiterWhoStaysInTheLaneDies()
        => Nael(RegenHealer)
            .Overrides<UcobP2NaelStateOverrides>(o =>
            {
                o.Push = NaelPush.DivebombsOnly;
                o.DragonSlots = [0, 2, 4, 5, 7];
                o.DivebombPicks[0] = RegenHealer;
            })
            .TeleportAt(Scenario.DivebombLocks[0] + Scenario.CauterizeCastSeconds - 0.3f, to: new(7f, -19f))
            .ShouldKill(ActionId.CauterizeFirehorn, RegenHealer);

    // The opening tank is the strat's; the peers' copy of it must name the same one.
    [Test]
    public void BotPeersPlayIt([Values(NaelPush.Push, NaelPush.DivebombsOnly)] NaelPush push)
    {
        var host = new PlayerSeat(MeleeDpsA);
        var peers = PerRole.All.Where(r => r != host.Role).Select(r => new PlayerSeat(r)).ToList();
        var run = MultiplayerRun.Play(typeof(Scenario), Kr, 1, host, peers, configure: client =>
        {
            if (client.Name == "Host")
                client.Do(() => ((UcobP2NaelStateOverrides)client.Game.Catalog.Scenarios.OfType<Scenario>().Single().SettingsOverrides).Push = push);
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Deaths, Is.Empty, () => string.Join(", ", run.Deaths.Select(d => $"{d.Role}: {d.Cause} at {d.Time:F1}s")));
    }
}
