using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

// The phase's opening on its own clock: the Usurper bound at the centre with Gaia beside her until
// both leave, Hell's Judgment at 26.77 leaving everyone on 1 HP, and Ultimate Relativity at 35.03.
public class FruP3OpeningScenarioTests
{
    private const byte UsurperBoundModelState = 0x1F;
    private const byte GaiaModelState = 0x21;
    private const string UsurperBoundTimeline = "0xCA7";
    private const string UsurperLeavingTimeline = "0x11E5";
    private const string UsurperJunctionTimeline = "0xCA8";
    private const string GaiaJunctionTimeline = "0x11DE";
    private const string OracleJunctionTimeline = "0x11D3";
    private const string PlayActionTimeline = "0x197";

    private sealed record Seen(bool There, bool Targetable, byte ModelState);

    private static readonly float[] Moments = [5f, 12.38f, 24.8f, 25f, 25.9f, 26.15f, 30.6f, 31f, 34.8f, 35.1f];
    private static Dictionary<float, Seen>? usurper;
    private static Dictionary<float, Seen>? gaia;
    private static Dictionary<float, Seen>? oracle;
    private static Dictionary<float, (uint Lowest, uint Highest, bool Full)>? health;
    private static List<Dictionary<string, string>> rows = [];
    private static ScenarioRun? run;

    private static void Play()
    {
        if (run is not null) return;
        usurper = [];
        gaia = [];
        oracle = [];
        health = [];
        run = ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MeleeDpsA,
            WriteArtifactsOnFailure = false,
            StopAt = 40f,
            Probe = p =>
            {
                foreach (var at in Moments)
                {
                    if (!p.Crossed(at)) continue;
                    usurper[at] = Look(p, BNpcBaseId.UsurperP2);
                    gaia[at] = Look(p, BNpcBaseId.GaiaIntermission);
                    oracle[at] = Look(p, BNpcBaseId.OracleP3);
                    var party = Enum.GetValues<PartyRole>().Select(p.Member).OfType<SimCharacter>().ToList();
                    health[at] = (party.Min(m => m.Health), party.Max(m => m.Health), party.All(m => m.Health == m.MaxHealth));
                }
            },
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
    }

    private static Seen Look(ScenarioProbe p, uint bNpcBaseId)
        => p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == bNpcBaseId && e.IsActive) is { } enemy
            ? new Seen(true, enemy.Targetable, enemy.ModelState)
            : new Seen(false, false, 0);

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], System.Globalization.CultureInfo.InvariantCulture);

    private static string SpawnedWith(uint bNpcBaseId)
        => rows.FirstOrDefault(r => r["kind"] == "spawn" && r["id"] == bNpcBaseId.ToString())?["detail"] ?? "";

    private static List<float> ModelStatesSet() => rows.Where(r => r["kind"] == "ac" && r["id"] == "0x3F" && r["p"] == "" && Time(r) < 20f).Select(Time).ToList();

    private static List<float> TimelinePlayed(string timeline)
        => rows.Where(r => r["kind"] == "ac" && r["id"] == PlayActionTimeline && r["p"].Split(',')[0] == timeline).Select(Time).ToList();

    [Test]
    public void TheOpeningPlaysWithoutAFailure()
    {
        Play();
        Assert.That(run!.Passed, run.ToString());
    }

    [Test]
    public void TheBoundUsurperCannotBeTargeted()
    {
        Play();
        Assert.Multiple(() =>
        {
            Assert.That(usurper![5f].There, Is.True);
            Assert.That(usurper[5f].Targetable, Is.False);
            Assert.That(usurper[24.8f].Targetable, Is.False);
        });
    }

    [Test]
    public void TheUsurperStandsBoundAndGaiaInHerPoseAsThePhaseOpens()
    {
        Play();
        Assert.Multiple(() =>
        {
            Assert.That(usurper![5f].ModelState, Is.EqualTo(UsurperBoundModelState));
            Assert.That(SpawnedWith(BNpcBaseId.UsurperP2), Does.Not.Contain("model_state"), "a pose in the spawn does not show");
            Assert.That(gaia![5f].There, Is.True);
            Assert.That(gaia[5f].ModelState, Is.EqualTo(GaiaModelState));
            Assert.That(SpawnedWith(BNpcBaseId.GaiaIntermission), Does.Not.Contain("model_state"));
            Assert.That(TimelinePlayed(UsurperBoundTimeline), Is.EqualTo(new[] { 0.59f }).Within(0.1f), "once she is drawn");
        });
    }

    [Test]
    public void TheUsurperIsFreedJustBeforeJunction()
    {
        Play();
        Assert.Multiple(() =>
        {
            Assert.That(ModelStatesSet(), Is.EqualTo(new[] { 12.32f }).Within(0.1f));
            Assert.That(rows.Where(r => r["kind"] is "cast" or "ability" && r["id"] == ActionId.Junction.ToString()).Select(Time), Has.Some.EqualTo(12.42f).Within(0.1f));
        });
    }

    [Test]
    public void JunctionsBurstLandsOnTheWholeParty()
    {
        Play();
        var junction = rows.Where(r => r["kind"] == "ability" && r["id"] == ActionId.Junction.ToString()).ToList();
        Assert.That(junction.Select(r => r["detail"]), Is.EqualTo(new[] { "hits=8" }).Using<string, string>((seen, wanted) => seen.StartsWith(wanted)), string.Join(" | ", junction.Select(r => $"{r["t"]} {r["actor_name"]} {r["detail"]}")));
    }

    [Test]
    public void TheUsurperPlaysHerLeavingAnimationBeforeSheIsGone()
    {
        Play();
        Assert.Multiple(() =>
        {
            Assert.That(TimelinePlayed(UsurperLeavingTimeline), Has.Some.EqualTo(24.45f).Within(0.1f));
            Assert.That(usurper![25.9f].There, Is.True);
            Assert.That(usurper[26.15f].There, Is.False);
        });
    }

    [Test]
    public void GaiaLeavesWithTheUsurper()
    {
        Play();
        Assert.Multiple(() =>
        {
            Assert.That(gaia![25.9f].There, Is.True);
            Assert.That(gaia[26.15f].There, Is.False);
        });
    }

    [Test]
    public void TheJunctionScenePlaysOnAllThreeAtOnce()
    {
        Play();
        Assert.Multiple(() =>
        {
            foreach (var timeline in new[] { UsurperJunctionTimeline, GaiaJunctionTimeline, OracleJunctionTimeline })
                Assert.That(TimelinePlayed(timeline), Is.EqualTo(new[] { 10.33f }).Within(0.1f), timeline);
            Assert.That(oracle![25.9f].There, Is.True);
            Assert.That(oracle[25.9f].Targetable, Is.False);
            Assert.That(oracle[30.6f].Targetable, Is.True);
        });
    }

    [Test]
    public void HellsJudgmentLeavesEveryoneOnOneHp()
    {
        Play();
        Assert.Multiple(() =>
        {
            Assert.That(rows.Where(r => r["kind"] == "cast" && r["id"] == ActionId.HellsJudgment.ToString()).Select(Time), Has.Some.EqualTo(26.77f).Within(0.1f));
            Assert.That(health![30.6f].Lowest, Is.GreaterThan(1u));
            Assert.That(health[31f].Highest, Is.EqualTo(1u));
            Assert.That(health[34.8f].Highest, Is.EqualTo(1u));
            Assert.That(run!.Deaths, Is.Empty);
        });
    }

    [Test]
    public void ThePartyIsBackToFullAsUltimateRelativityStarts()
    {
        Play();
        Assert.Multiple(() =>
        {
            Assert.That(health![35.1f].Full, Is.True);
            Assert.That(rows.Where(r => r["kind"] == "cast" && r["id"] == ActionId.UltimateRelativity.ToString()).Select(Time), Has.Some.EqualTo(35.03f).Within(0.1f));
        });
    }
}
