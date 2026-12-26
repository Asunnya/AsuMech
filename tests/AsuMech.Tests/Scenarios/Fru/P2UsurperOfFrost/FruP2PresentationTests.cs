using System.Globalization;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.FruP2Tab;

namespace AsuMech.Tests;

// What the client is shown beside the mechanics: voice lines, yells, poses, and who swings.
public class FruP2PresentationTests
{
    private const string BattleTalkDirector = "0x80000027";
    private const string ModelState = "0x3F";
    private const string ActionTimeline = "0x197";

    private static IReadOnlyList<Dictionary<string, string>> Play(Func<object, FruP2UsurperOfFrostStateOverrides> tab)
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), 0, 1, new ScenarioRunOptions
        {
            Overrides = o => tab(o),
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
        Assert.That(run.Passed, run.ToString);
        return rows;
    }

    private static IReadOnlyList<Dictionary<string, string>>? iceVeil;
    private static IReadOnlyList<Dictionary<string, string>> IceVeil => iceVeil ??= Play(TabIceVeil);

    private static IReadOnlyList<Dictionary<string, string>>? mirrorMirror;
    private static IReadOnlyList<Dictionary<string, string>> MirrorMirror => mirrorMirror ??= Play(TabMirrorMirror);

    private static float At(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static Dictionary<string, string> ActorControl(IEnumerable<Dictionary<string, string>> rows, string category, uint value)
        => rows.First(r => r["kind"] == "ac" && r["id"] == category && r["p"].Split(',')[0] == $"0x{value:X}");

    [TestCase(0x10u, UsurperBattleTalk, 177.64f)]
    [TestCase(0x11u, RyneBattleTalk, 185.19f)]
    [TestCase(0x12u, RyneBattleTalk, 192.1f)]
    [TestCase(0x13u, GaiaBattleTalk, 196.81f)]
    [TestCase(0x14u, GaiaBattleTalk, 200.83f)]
    [TestCase(0x15u, GaiaBattleTalk, 205.54f)]
    [TestCase(0x16u, GaiaBattleTalk, 212.93f)]
    public void EachIceVeilVoiceLineComesWhenRetailsDoes(uint line, uint speaker, float at)
    {
        var said = IceVeil.Where(r => r["kind"] == "director" && r["id"] == BattleTalkDirector
                                      && r["detail"].StartsWith($"values=0x{line:X},0x2,0x{speaker:X},")).ToList();
        Assert.That(said, Has.Count.EqualTo(1));
        Assert.That(At(said[0]), Is.EqualTo(at).Within(0.1f));
    }

    [Test]
    public void GaiaYellsAsTheVeilStopsBeingInvincible()
    {
        var yell = IceVeil.Single(r => r["kind"] == "yell");
        var vulnerable = IceVeil.First(r => r["kind"] == "status_lose" && r["id"] == StatusId.Invincibility.ToString());
        Assert.That(yell["detail"], Does.StartWith("My power surges!"));
        Assert.That(At(yell), Is.EqualTo(At(vulnerable)).Within(0.1f));
    }

    [Test]
    public void TheUsurpersEncasementPlaysAsSheChangesStance()
    {
        var stance = ActorControl(IceVeil, ModelState, 7);
        var encased = ActorControl(IceVeil, ActionTimeline, 0xCA6);
        Assert.That(encased["actor"], Is.EqualTo(stance["actor"]));
        Assert.That(At(encased), Is.EqualTo(At(stance)).Within(0.05f));
    }

    [Test]
    public void GaiaShoutsAsSheStrikesTheVeil()
    {
        var shout = IceVeil.Single(r => r["kind"] == "ac" && r["id"] == "0x46" && r["p"].Split(',')[0] == $"0x{VoiceLineId.GaiaIcecrusher:X}");
        var strike = IceVeil.Single(r => r["kind"] == "ability" && r["id"] == ActionId.Icecrusher.ToString());
        Assert.That(shout["actor"], Is.EqualTo(strike["actor"]));
        Assert.That(At(shout), Is.EqualTo(At(strike)).Within(0.05f));
    }

    [Test]
    public void GaiaPlaysHerLinkAnimationAsSheTethersTheVeil()
        => Assert.That(At(ActorControl(IceVeil, ActionTimeline, 0x1DE6)), Is.EqualTo(213.05f).Within(0.1f));

    [Test]
    public void GaiaLandsAndTheUsurperIsBoundJustBeforeTheVeilFalls()
    {
        Assert.That(At(ActorControl(IceVeil, ModelState, 0x21)), Is.EqualTo(254.24f).Within(0.1f));
        Assert.That(At(ActorControl(IceVeil, ModelState, 0x1F)), Is.EqualTo(254.28f).Within(0.1f));
        Assert.That(At(ActorControl(IceVeil, ActionTimeline, 0xCA7)), Is.EqualTo(254.37f).Within(0.1f));
    }

    [Test]
    public void TheUsurperWearsHerIceVeilAuraFromHerEncasingUntilGaiaBreaksIt()
    {
        var gained = IceVeil.Single(r => r["kind"] == "status_gain" && r["id"] == StatusId.IceVeilAura.ToString());
        var lost = IceVeil.Single(r => r["kind"] == "status_lose" && r["id"] == StatusId.IceVeilAura.ToString());
        Assert.That(At(gained), Is.EqualTo(205.41f).Within(0.1f));
        Assert.That(gained["detail"], Does.EndWith("param=171"));
        Assert.That(At(lost), Is.EqualTo(254.28f).Within(0.1f));
        Assert.That(lost["actor"], Is.EqualTo(gained["actor"]));
    }

    [Test]
    public void TheUsurperHerselfSwingsHallowedRayAtItsTarget()
    {
        var cast = MirrorMirror.First(r => r["kind"] == "cast" && r["id"] == ActionId.HallowedRayCast.ToString());
        var hit = MirrorMirror.Single(r => r["kind"] == "ability" && r["id"] == ActionId.HallowedRay.ToString());
        var marked = MirrorMirror.First(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x22" && r["p"].Split(',')[0] == $"0x{LockonId.HallowedRay:X}");
        Assert.That(hit["actor"], Is.EqualTo(cast["actor"]));
        Assert.That(hit["target"], Is.EqualTo(marked["actor"]));
    }

    [Test]
    public void SheSwingsAtATankInReachRightAfterTheLightRampantCast()
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MainTank,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(At: LightRampantStarts + 5f, TeleportTo: new(0f, -4f))],
            Overrides = o => TabLightRampant(o),
            StopAt = 133.5f,
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
        var swings = rows.Where(r => r["kind"] == "ability" && r["id"] == ActionId.UsurperAttack.ToString()).Select(At).ToList();
        Assert.That(swings, Has.Some.EqualTo(132.72f).Within(0.1f), string.Join(" ", swings));
    }
}
