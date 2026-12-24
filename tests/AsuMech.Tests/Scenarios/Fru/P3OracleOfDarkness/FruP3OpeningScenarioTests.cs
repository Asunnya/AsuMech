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
    private const string PlayActionTimeline = "0x197";

    private sealed record Seen(bool There, bool Targetable, byte ModelState);

    private static readonly float[] Moments = [5f, 12.38f, 24.8f, 25f, 25.9f, 26.15f, 30.6f, 31f, 34.8f, 35.1f];
    private static Dictionary<float, Seen>? usurper;
    private static Dictionary<float, Seen>? gaia;
    private static Dictionary<float, (uint Lowest, uint Highest, bool Full)>? health;
    private static List<Dictionary<string, string>> rows = [];
    private static ScenarioRun? run;

    private static void Play()
    {
        if (run is not null) return;
        usurper = [];
        gaia = [];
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
            Assert.That(SpawnedWith(BNpcBaseId.UsurperP2), Does.Contain($"model_state=0x{UsurperBoundModelState:X}"));
            Assert.That(gaia![5f].There, Is.True);
            Assert.That(SpawnedWith(BNpcBaseId.GaiaIntermission), Does.Contain($"model_state=0x{GaiaModelState:X}"));
            Assert.That(TimelinePlayed(UsurperBoundTimeline), Has.Some.EqualTo(0f).Within(0.1f));
        });
    }

    [Test]
    public void TheUsurperIsFreedJustBeforeJunction()
    {
        Play();
        Assert.Multiple(() =>
        {
            Assert.That(usurper![12.38f].ModelState, Is.EqualTo(0));
            Assert.That(rows.Where(r => r["kind"] is "cast" or "ability" && r["id"] == ActionId.Junction.ToString()).Select(Time), Has.Some.EqualTo(12.42f).Within(0.1f));
        });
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
    public void GaiaLeavesBeforeTheUsurper()
    {
        Play();
        Assert.Multiple(() =>
        {
            Assert.That(gaia![24.8f].There, Is.True);
            Assert.That(gaia[25f].There, Is.False);
            Assert.That(usurper![25f].There, Is.True);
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
