using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr.P6DoubleDragons;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;
using First = AsuMech.Scenarios.Dsr.P6DoubleDragons.DsrP6DoubleDragonsScenario;
using Second = AsuMech.Scenarios.Dsr.P6DoubleDragons.DsrP6CauterizeScenario;

namespace AsuMech.Tests;

public class DsrP6KrAiTests
{
    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static Action<object> Pinned(Action<DsrP6DoubleDragonsStateOverrides>? also = null) => o =>
    {
        DsrP6DoubleDragonsScenarioTests.Pinned((DsrP6DoubleDragonsStateOverrides)o);
        also?.Invoke((DsrP6DoubleDragonsStateOverrides)o);
    };

    // Each pair is one of each colour; the first melee keeps the front, the second healer the back.
    [TestCase(new[] { MeleeDpsA, RegenHealer, CasterDps })]
    [TestCase(new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps })]
    [TestCase(new[] { RegenHealer, ShieldHealer, CasterDps })]
    public void PairsStandInAColumnWithBothColours(PartyRole[] fire)
    {
        var at = DsrKr.At<First>(1, First.BreathsLand - 0.05f, Pinned(o => o.NidhoggTethers = fire));
        var rows = NonTanks.OrderBy(r => at[r].Y).Chunk(2).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(rows[0], Does.Contain(MeleeDpsA));
            Assert.That(rows[2], Does.Contain(ShieldHealer));
            foreach (var row in rows)
            {
                Assert.That(row.Count(fire.Contains), Is.EqualTo(1), string.Join(" ", row));
                Assert.That(MathF.Abs(at[row[0]].Y - at[row[1]].Y), Is.LessThan(1.5f));
            }
        });
    }

    [TestCase(MeleeDpsA, PhysRangedDps, CasterDps)]
    [TestCase(MeleeDpsB, PhysRangedDps, CasterDps)]
    [TestCase(CasterDps, PhysRangedDps, CasterDps)]
    [TestCase(PhysRangedDps, CasterDps, PhysRangedDps)]
    public void TheVowGoesToTheOffTankThenTheMainTankThenTheRanged(PartyRole first, PartyRole third, PartyRole last)
    {
        var one = Holders<First>(First.VowPasses[..2], first);
        var two = Holders<Second>(First.VowPasses[2..], first);
        Assert.Multiple(() =>
        {
            Assert.That(one, Is.EqualTo(new[] { OffTank, MainTank }));
            Assert.That(two[0], Is.EqualTo(third));
            Assert.That(two[1], Is.EqualTo(last));
        });
    }

    // The second half opens as the first one leaves it.
    [Test]
    public void StartingAtTheSecondHalfMatchesPlayingTheFirst([Values(MeleeDpsA, PhysRangedDps, CasterDps)] PartyRole vow)
    {
        Assert.That(VowState<Second>(vow), Is.EqualTo(VowState<First>(vow)));

        static string VowState<TScenario>(PartyRole target) where TScenario : IScenario, new()
        {
            var seen = "";
            Run<TScenario>(1, Pinned(o => o.VowTarget = target), First.SecondHalfStart + 1f, p =>
            {
                if (p.Crossed(First.SecondHalfStart + 0.5f)) seen = string.Join("; ", PerRole.All.Select(r =>
                    $"{r}: {(p.Member(r)!.HasStatus(StatusId.MortalVow) ? "vow" : "")}{(p.Member(r)!.HasStatus(StatusId.MortalAtonement) ? "atoned" : "")}"));
            });
            return seen;
        }
    }

    [Test]
    public void TheOffTankMissingTheFirstPassWipes()
        => Negative<First>(OffTank, DsrKr.Index<First>())
            .Overrides<DsrP6DoubleDragonsStateOverrides>(o => DsrP6DoubleDragonsScenarioTests.Pinned(o))
            .TeleportAt(61f, to: new Vector2(0f, 0f))
            .ShouldKill(ActionId.MortalVowPass, AllBut());

    [TestCase(-1, 1)]
    [TestCase(1, 1)]
    [TestCase(1, -1)]
    public void TheDiagonalStartsInACornerAndTheCrossAtAnEdge(int x, int z)
    {
        Vector2 Start(KrAkhMornRoute route) => DsrKr.At<First>(1, First.AkhMornHits[0] - 0.1f, Pinned(o =>
        {
            o.AkhMornRoute = route;
            o.SecondSetCorner = (x, z);
        }))[MeleeDpsA];
        var diagonal = Start(KrAkhMornRoute.Diagonal);
        var cross = Start(KrAkhMornRoute.Cross);
        Assert.Multiple(() =>
        {
            Assert.That(MathF.Min(MathF.Abs(diagonal.X), MathF.Abs(diagonal.Y)), Is.GreaterThan(10f), $"diagonal {diagonal}");
            Assert.That(MathF.Min(MathF.Abs(cross.X), MathF.Abs(cross.Y)), Is.LessThan(10f), $"cross {cross}");
        });
    }

    [Test]
    public void AMemberOnTheOtherAkhMornRouteLeavesTheStackShort()
        => Negative<First>(MeleeDpsA, DsrKr.Index<First>())
            .Overrides<DsrP6DoubleDragonsStateOverrides>(o => { DsrP6DoubleDragonsScenarioTests.Pinned(o); o.AkhMornTarget = MeleeDpsA; })
            .TeleportAt(76f, to: new Vector2(-19f, 0f))
            .ShouldKillSomeone(ActionId.AkhMorn);

    [Test]
    public void TheSecondWyrmsbreathCanBeTakenThreeAndThreeAtTheSouth()
    {
        var fixedSpots = DsrKr.At<Second>(1, First.SecondBreathsLand - 0.05f, Pinned());
        var south = DsrKr.At<Second>(1, First.SecondBreathsLand - 0.05f, Pinned(o => o.SecondWyrmsbreathSpots = KrSecondWyrmsbreath.SouthThreeAndThree));
        PartyRole[] fire = [RegenHealer, ShieldHealer, CasterDps];
        Assert.Multiple(() =>
        {
            Assert.That(NonTanks.Count(r => fixedSpots[r].Y < 0f), Is.GreaterThan(0), "the fixed spots go all around");
            foreach (var role in NonTanks)
            {
                Assert.That(south[role].Y, Is.GreaterThan(10f), $"{role}");
                Assert.That(south[role].X > 0f, Is.EqualTo(fire.Contains(role)), $"{role} on the side of the other colour's dragon");
            }
        });
    }

    [Test]
    public void AFixedSpotDuringTheSouthThreeAndThreeKills()
        => Negative<Second>(MeleeDpsA, DsrKr.Index<Second>())
            .Overrides<DsrP6DoubleDragonsStateOverrides>(o => { DsrP6DoubleDragonsScenarioTests.Pinned(o); o.SecondWyrmsbreathSpots = KrSecondWyrmsbreath.SouthThreeAndThree; })
            .TeleportAt(140f, to: new Vector2(-10.6f, 15.8f))
            .ShouldKillSomeone(ActionId.IceBreath);

    private static PartyRole[] Holders<TScenario>(float[] passes, PartyRole vow) where TScenario : IScenario, new()
    {
        var holders = new List<PartyRole>();
        Run<TScenario>(1, Pinned(o => o.VowTarget = vow), passes[^1] + 1f, p =>
        {
            foreach (var pass in passes)
                if (p.Crossed(pass + 0.3f)) holders.Add(PerRole.All.Single(r => p.Member(r)!.HasStatus(StatusId.MortalVow)));
        });
        return holders.ToArray();
    }

    private static void Run<TScenario>(int seed, Action<object> overrides, float stopAt, Action<ScenarioProbe> probe) where TScenario : IScenario, new()
    {
        var run = ScenarioRun.Execute(typeof(TScenario), DsrKr.Index<TScenario>(), seed, new ScenarioRunOptions { StopAt = stopAt, Overrides = overrides, Probe = probe });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths, Is.Empty, run.ToString);
    }
}
