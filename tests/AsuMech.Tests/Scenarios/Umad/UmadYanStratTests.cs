using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Umad.P1Opening;
using AsuMech.Scenarios.Umad.P1TeleTrouncing;
using AsuMech.Scenarios.Umad.P2Trines;
using AsuMech.Scenarios.Umad.P3BlackHole;
using AsuMech.Scenarios.Umad.P3DecisiveBattle;
using AsuMech.Scenarios.Umad.P5Exaflares;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Umad.UmadConstants;

namespace AsuMech.Tests;

public class UmadYanStratTests
{
    private static int Yan<T>() where T : IScenario, new() => new T().AiStrats.Select(a => a.Name).ToList().IndexOf("Yan");

    private static Dictionary<PartyRole, Vector2> Spots<T>(int seed, float time, Action<object>? overrides = null) where T : IScenario, new()
        => BotSpots.At<T>(seed, [time], Yan<T>(), overrides)[time];

    [Test]
    public void TheFirstPuddlesDropSouthAndTheSecondNorth([Values(1, 2, 3, 4)] int seed)
    {
        float[] times = [UmadP1OpeningScenario.GravitasAt[0] - 0.1f, UmadP1OpeningScenario.GravitasAt[1] - 0.1f];
        var spots = BotSpots.At<UmadP1OpeningScenario>(seed, times, Yan<UmadP1OpeningScenario>());
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                Assert.That(spots[times[0]][role].Y, Is.EqualTo(9.7f).Within(1.5f), $"{role}, first puddles");
                Assert.That(spots[times[1]][role].Y, Is.EqualTo(-9.7f).Within(1.5f), $"{role}, second puddles");
            }
        });
    }

    [Test]
    public void TheSecondConfettiEndsWithSupportsNorthAndDpsSouth([Values(1, 2, 3, 4)] int seed)
    {
        var at = Spots<UmadP1OpeningScenario>(seed, UmadP1OpeningScenario.UnpoppedPuddlesAt - 0.1f);
        foreach (var role in PerRole.All)
            Assert.That(at[role].Y * (role.IsDps() ? 1f : -1f), Is.GreaterThan(6f), $"{role} at {at[role]}");
    }

    // Each confused player's nearest is the partner on the same diagonal.
    [Test]
    public void TheTetherSpotsPairEveryoneOnTheirDiagonal()
    {
        var at = Spots<UmadP1TeleTrouncingScenario>(1, 27.4f);
        foreach (var (inside, outside) in new[] { (MainTank, PhysRangedDps), (OffTank, CasterDps), (MeleeDpsA, RegenHealer), (MeleeDpsB, ShieldHealer) })
        {
            var nearest = PerRole.All.Where(r => r != inside).MinBy(r => Vector2.Distance(at[r], at[inside]));
            Assert.That(nearest, Is.EqualTo(outside), $"nearest to {inside}");
        }
    }

    [Test]
    public void BothTanksTakeTheSameTrineAwayFromTheParty([Range(1, 10)] int seed)
    {
        var at = Spots<UmadP2TrinesScenario>(seed, UmadP2TrinesScenario.NearFarSnapshotAt - 0.05f);
        var party = PerRole.All.Where(r => !r.IsTank()).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(at[MainTank], at[OffTank]), Is.GreaterThan(7.5f));
            Assert.That(PerRole.All.MinBy(r => at[r].Length()), Is.EqualTo(MainTank), "nearest to Kefka");
            Assert.That(PerRole.All.MaxBy(r => at[r].Length()), Is.EqualTo(OffTank), "farthest from Kefka");
            foreach (var role in party) Assert.That(Vector2.Distance(at[role], at[MainTank]), Is.GreaterThan(6f), role.ToString());
        });
    }

    [TestCase(0, "Epic")]
    [TestCase(1, "Fated")]
    public void TheOffTankGetsChaosAndTheMainTankExdeath(int bossIndex, string hero)
    {
        ushort status = hero == "Epic" ? StatusId.EpicHero : StatusId.FatedHero;
        PartyRole[] wanted = bossIndex == 0 ? [OffTank, ShieldHealer, MeleeDpsA, MeleeDpsB] : [MainTank, RegenHealer, PhysRangedDps, CasterDps];
        foreach (var scenario in new[] { typeof(UmadP3DecisiveBattleScenario), typeof(UmadP3BlackHoleScenario) })
        {
            List<PartyRole>? heroes = null;
            var strat = scenario == typeof(UmadP3BlackHoleScenario) ? Yan<UmadP3BlackHoleScenario>() : Yan<UmadP3DecisiveBattleScenario>();
            ScenarioRun.Execute(scenario, strat, 2, new ScenarioRunOptions
            {
                StopAt = 16f,
                WriteArtifactsOnFailure = false,
                Probe = p =>
                {
                    if (p.Crossed(15f)) heroes = PerRole.All.Where(r => p.Member(r)!.HasStatus(status)).ToList();
                },
            });
            Assert.That(heroes, Is.EquivalentTo(wanted), scenario.Name);
        }
    }

    // Thunder III reaches 11m past his hitbox, and he stops wherever his walk after the tank ended.
    [Test]
    public void ExdeathIsHeldWellAwayFromTheWindGroupForThunder([Values(1, 2, 3, 4, 5, 6)] int seed)
    {
        const float reach = 11f, spare = 1.5f;
        var gaps = new Dictionary<PartyRole, float>();
        ScenarioRun.Execute(typeof(UmadP3DecisiveBattleScenario), Yan<UmadP3DecisiveBattleScenario>(), seed, new ScenarioRunOptions
        {
            StopAt = UmadP3DecisiveBattleScenario.PbaoeAt + 0.5f,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (!p.Crossed(UmadP3DecisiveBattleScenario.PbaoeAt - 0.05f)) return;
                var exdeath = p.World.Children.OfType<SimEnemy>().Single(e => e.IsActive && e.SpawnConfig.BNpcBaseId == BNpcBaseId.Exdeath);
                foreach (var role in PerRole.All)
                    gaps[role] = Vector3.Distance(p.Member(role)!.Position, exdeath.Position) - exdeath.HitboxRadius;
            },
        });
        Assert.That(gaps, Has.Count.EqualTo(8));
        foreach (var (role, gap) in gaps) Assert.That(gap, Is.GreaterThan(reach + spare), role.ToString());
    }

    [Test]
    public void NobodyChangesPlaceBetweenTheTwoElements([Values(1, 2, 3, 4)] int seed)
    {
        float[] times = [UmadP3DecisiveBattleScenario.ShortDebuffsAt - 0.1f, UmadP3DecisiveBattleScenario.LongDebuffsAt - 0.1f];
        var spots = BotSpots.At<UmadP3DecisiveBattleScenario>(seed, times, Yan<UmadP3DecisiveBattleScenario>());
        foreach (var role in PerRole.All)
            Assert.That(Vector2.Distance(spots[times[0]][role], spots[times[1]][role]), Is.LessThan(1.5f), role.ToString());
    }

    [Test]
    public void TheMarksGiveTheTetherOrderAndComeOffAtTheEnd([Values(1, 2, 3)] int seed)
    {
        var placed = new Dictionary<string, int>();
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), Yan<UmadP3BlackHoleScenario>(), seed, new ScenarioRunOptions
        {
            Finished = fake =>
            {
                foreach (var row in fake.Timeline.Rows.Where(r => r["kind"] == "ac_target" && r["id"] == "0x1F6"))
                {
                    var key = row["target"] == "" ? "cleared" : "placed";
                    placed[key] = placed.GetValueOrDefault(key) + 1;
                }
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(placed.GetValueOrDefault("placed"), Is.EqualTo(8));
        Assert.That(placed.GetValueOrDefault("cleared"), Is.GreaterThanOrEqualTo(8));
    }

    [Test]
    public void EveryoneEndsTheExaflaresOnTheirFixedSpot([Values(1, 2, 3)] int seed)
    {
        var at = Spots<UmadP5ExaflaresScenario>(seed, 25f);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(at[MeleeDpsA], new Vector2(-5.3f, 0.9f)), Is.LessThan(0.5f));
            Assert.That(Vector2.Distance(at[MeleeDpsB], new Vector2(6.2f, -1.2f)), Is.LessThan(0.5f));
            foreach (var role in PerRole.All)
                foreach (var other in PerRole.All.Where(o => o > role))
                    Assert.That(Vector2.Distance(at[role], at[other]), Is.GreaterThan(8f), $"{role} and {other}");
        });
    }
}
