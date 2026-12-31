using System.Globalization;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Umad.P5Forsaken;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Tests.NegativeRun;
using ActionId = AsuMech.Scenarios.Umad.UmadConstants.ActionId;

namespace AsuMech.Tests;

public class UmadP5ForsakenScenarioTests
{
    private const int Middle = 0x14;
    private static readonly int[] Cardinals = [0x16, 0x15, 0x18, 0x17];
    private static readonly int[] Corners = [0x1A, 0x19, 0x1C, 0x1B];

    [Test]
    public void EverySeatClearsEveryStrat([Range(0, 3)] int strat, [Values] PartyRole seat)
    {
        for (var seed = 1; seed <= 4; seed++)
        {
            var run = ScenarioRun.Execute(typeof(UmadP5ForsakenScenario), strat, seed, new ScenarioRunOptions { PlayerRole = seat });
            Assert.That(run.Passed, run.ToString());
        }
    }

    // The pools each set leaves, by map effect, in the order they darken.
    private static List<int[]> PoolSets(int strat, int seed)
    {
        var rows = CastTimelines.SimRows(typeof(UmadP5ForsakenScenario), strat, seed, out var failure);
        Assert.That(failure, Is.Null);
        return rows.Where(r => r["kind"] == "map_effect" && int.Parse(r["id"]) is >= Middle and <= 0x1C && r["detail"].Contains("0x20"))
            .GroupBy(r => MathF.Round(float.Parse(r["t"], CultureInfo.InvariantCulture)))
            .Select(g => g.Select(r => int.Parse(r["id"])).ToArray())
            .ToList();
    }

    [Test]
    public void ThePoolsFillEverythingButOneCardinal([Range(0, 3)] int strat, [Range(1, 12)] int seed)
    {
        var sets = PoolSets(strat, seed);
        Assert.That(sets, Has.Count.EqualTo(4));
        Assert.That(sets.Select(s => s.Length), Is.All.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(sets[0], Does.Contain(Middle));
            Assert.That(sets[0].Count(Corners.Contains), Is.EqualTo(1));
            Assert.That(sets[1].Count(Corners.Contains), Is.EqualTo(2));
            Assert.That(sets[2].Count(Corners.Contains), Is.EqualTo(1));
            Assert.That(sets[2].Count(Cardinals.Contains), Is.EqualTo(1));
            Assert.That(sets[3].Count(Cardinals.Contains), Is.EqualTo(2));
            Assert.That(sets.SelectMany(s => s).Distinct().Count(), Is.EqualTo(8));
        });
    }

    // Started south, as every recorded pull did.
    [Test]
    public void FromTheSouthTheFirstCornerIsSouthAndTheFirstCardinalNorthOrWest([Range(0, 1)] int strat, [Range(1, 12)] int seed)
    {
        var sets = PoolSets(strat, seed);
        Assert.That(sets[0].Single(p => p != Middle), Is.AnyOf(0x19, 0x1C));
        Assert.That(sets[2].Single(Cardinals.Contains), Is.AnyOf(0x16, 0x17));
    }

    [TestCase(4, true, false, 3)]
    [TestCase(4, true, true, 5)]
    [TestCase(5, true, false, 5)]
    [TestCase(1, true, true, 3)]
    [TestCase(1, false, true, 2)]
    [TestCase(7, false, false, 6)]
    [TestCase(7, false, true, 0)]
    public void TheFirstOfEachKindKeepsBesideTheBait(int bait, bool corner, bool ahead, int pool)
        => Assert.That(UmadP5ForsakenScenario.Beside(bait, corner, ahead), Is.EqualTo(pool));

    [TestCase(0f, 10f, 0f, 13.5f)]
    [TestCase(-7f, 6f, -6.75f, 6.75f)]
    [TestCase(1f, -4f, 0f, -13.5f)]
    [TestCase(9f, -8f, 6.75f, -6.75f)]
    public void ThePuddleTakesTheNearestEighth(float x, float z, float puddleX, float puddleZ)
    {
        var spot = UmadP5ForsakenScenario.PuddleSpot(UmadP5ForsakenScenario.EighthOf(new Vector3(x, 0f, z)));
        Assert.That(new Vector2(spot.X, spot.Z), Is.EqualTo(new Vector2(puddleX, puddleZ)));
    }

    [Test]
    public void TheKoreanPartyStartsSouthwestAndGoesOnceRoundClockwise([Values(1, 2, 3)] int seed)
    {
        float[] times = [10.9f, .. UmadP5ForsakenScenario.StackAt.Select(t => t - 0.05f)];
        var spots = BotSpots.At<UmadP5ForsakenScenario>(seed, times, UmadKr.Index<UmadP5ForsakenScenario>());
        Vector2[] corners = [new(-6.5f, 6.5f), new(-6.5f, -6.5f), new(6.5f, -6.5f), new(6.5f, 6.5f), new(-6.5f, 6.5f)];
        for (var i = 0; i < times.Length; i++)
            foreach (var role in PerRole.All)
                Assert.That(Vector2.Distance(spots[times[i]][role], corners[i]), Is.LessThan(0.6f), $"{role} at {times[i]}");
    }

    // ---- What kills ----

    [Test]
    public void StandingInThePuddleKills()
        => Negative<UmadP5ForsakenScenario>(MeleeDpsA).Seed(1).FreezeAt(11.2f).ShouldKill(ActionId.ForsakenPuddle, MeleeDpsA);

    // It has him the moment he touches it, wherever he runs after.
    [Test]
    public void TouchingAPoolKillsAFewSecondsLater()
        => Negative<UmadP5ForsakenScenario>(CasterDps).Seed(1)
            .TeleportAt(17f, to: new(0f, 0f))
            .TeleportAt(17.3f, to: new(0f, 9.5f))
            .ShouldKill(ActionId.ForsakenGround, CasterDps);

    [Test]
    public void APoolStillCastingCanBeCrossed()
        => Negative<UmadP5ForsakenScenario>(CasterDps).Seed(1)
            .TeleportAt(13f, to: new(0f, 0f))
            .TeleportAt(15f, to: new(-6f, -7f))
            .At(18.5f, p => Assert.That(p.Member(CasterDps)!.IsAlive()))
            .Play();

    [Test]
    public void FiveInTheStackIsTooFew()
        => Negative<UmadP5ForsakenScenario>(MainTank).Seed(1)
            .Overrides<UmadP5ForsakenStateOverrides>(o => o.StackTarget = OffTank)
            .MoveBotAt(15.9f, RegenHealer, to: new(6f, 6.5f))
            .MoveBotAt(15.9f, ShieldHealer, to: new(6f, 6.5f))
            .TeleportAt(15.9f, to: new(6f, 6.5f))
            .ShouldKill(ActionId.ForsakenBonds, AllBut(MainTank, RegenHealer, ShieldHealer));

    [Test]
    public void SixInTheStackIsEnough()
        => Negative<UmadP5ForsakenScenario>(MainTank).Seed(1)
            .Overrides<UmadP5ForsakenStateOverrides>(o => o.StackTarget = OffTank)
            .MoveBotAt(15.9f, RegenHealer, to: new(6f, 6.5f))
            .TeleportAt(15.9f, to: new(6f, 6.5f))
            .At(18f, p => Assert.That(PerRole.All.All(r => p.Member(r)!.IsAlive())))
            .Play();
}
