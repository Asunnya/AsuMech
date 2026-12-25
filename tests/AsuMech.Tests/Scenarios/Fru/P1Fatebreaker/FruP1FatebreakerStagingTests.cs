using System.Globalization;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Fru.P1Fatebreaker;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

// What the phase shows around its mechanics: who Fatebreaker turns on, where he stands, what his
// images play and which of them the fog lets through.
public class FruP1FatebreakerStagingTests
{
    private const string ActionTimeline = "0x197";
    private const float FogSightRange = 12f;

    private sealed record Staged(ScenarioRun Run, List<Dictionary<string, string>> Rows, uint MainTank, uint OffTank);

    private static Staged Play(P1Practice practice, Action<ScenarioProbe>? probe = null)
    {
        var rows = new List<Dictionary<string, string>>();
        uint mainTank = 0, offTank = 0;
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), FruP1Tab.Na, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.CasterDps,
            Overrides = o => ((FruP1FatebreakerStateOverrides)o).Practice = practice,
            Probe = p =>
            {
                mainTank = p.Member(PartyRole.MainTank)?.EntityId ?? mainTank;
                offTank = p.Member(PartyRole.OffTank)?.EntityId ?? offTank;
                probe?.Invoke(p);
            },
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
        return new Staged(run, rows, mainTank, offTank);
    }

    private static Staged? wholePhase;
    private static Staged WholePhase => wholePhase ??= Play(P1Practice.WholePhase);

    private static float At(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);
    private static float Cell(Dictionary<string, string> row, string column) => float.Parse(row[column], CultureInfo.InvariantCulture);
    private static bool Row(Dictionary<string, string> row, string kind, uint id) => row["kind"] == kind && row["id"] == id.ToString();

    private static List<string> ImageActors(List<Dictionary<string, string>> rows)
        => rows.Where(r => Row(r, "spawn", BNpcBaseId.FatebreakerImage)).Select(r => r["actor"]).ToList();

    [Test]
    public void ThePhasePlaysFatebreakersTrack()
        => Assert.That(WholePhase.Rows.Any(r => Row(r, "bgm", BgmId.Fatebreaker)), Is.True);

    [Test]
    public void HeHoldsTheCentreUntilTheConesAreBaited()
    {
        var boss = WholePhase.Rows.First(r => Row(r, "spawn", BNpcBaseId.Fatebreaker))["actor"];
        var walked = WholePhase.Rows
            .Where(r => r["kind"] == "move" && r["actor"] == boss && At(r) < FruP1FatebreakerState.CyclonicBaitAt)
            .Where(r => Vector2.Distance(new(Cell(r, "x"), Cell(r, "z")), new(100f, 100f)) > 0.5f)
            .Select(At).ToList();
        Assert.That(walked, Is.Empty, "he left the centre before the bait");
    }

    [Test]
    public void TheOffTankHoldsHimAfterTheFirstPowderMarkTrail()
    {
        var swings = WholePhase.Rows.Where(r => Row(r, "ability", ActionId.FatebreakerAttack)).ToList();
        var before = swings.Where(r => At(r) < 14.9f).Select(r => r["target"]).ToList();
        var after = swings.Where(r => At(r) is > 21f and < 26.7f).Select(r => r["target"]).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Not.Empty.And.All.EqualTo(WholePhase.MainTank.ToString("X8")), "the main tank opens");
            Assert.That(after, Is.Not.Empty.And.All.EqualTo(WholePhase.OffTank.ToString("X8")), "the off tank provoked");
        });
    }

    [Test]
    public void TheMainTankTakesHimBackAfterTheSecondPowderMarkTrail()
    {
        var after = WholePhase.Rows.Where(r => Row(r, "ability", ActionId.FatebreakerAttack) && At(r) is > 127f and < 131f).Select(r => r["target"]).ToList();
        Assert.That(after, Is.Not.Empty.And.All.EqualTo(WholePhase.MainTank.ToString("X8")));
    }

    [Test]
    public void TheVisibleImagesSwingBlastingZoneThemselves()
    {
        var images = ImageActors(WholePhase.Rows);
        var swings = WholePhase.Rows.Where(r => Row(r, "ability", ActionId.BlastingZone)).ToList();
        Assert.That(swings, Has.Count.EqualTo(3));
        Assert.That(swings.Select(r => r["actor"]), Is.SubsetOf(images));
    }

    [Test]
    public void EveryImageWarpsInAsItAppears()
    {
        var warpIn = $"0x{TimelineId.ImageWarpIn:X}";
        var missing = new List<string>();
        foreach (var spawn in WholePhase.Rows.Where(r => Row(r, "spawn", BNpcBaseId.FatebreakerImage)))
            if (!WholePhase.Rows.Any(r => r["kind"] == "ac" && r["id"] == ActionTimeline && r["actor"] == spawn["actor"]
                                          && r["p"].Split(',')[0] == warpIn && At(r) - At(spawn) is >= 0f and < 0.5f))
                missing.Add($"{spawn["actor"]} spawned at {At(spawn):F2}");
        Assert.That(missing, Is.Empty);
    }

    [Test]
    public void EveryImageThatStaysToStrikeWarpsOut()
    {
        var warpOut = $"0x{TimelineId.ImageWarpOut:X}";
        var left = WholePhase.Rows.Where(r => r["kind"] == "ac" && r["id"] == ActionTimeline && r["p"].Split(',')[0] == warpOut).Select(r => r["actor"]).ToList();
        Assert.That(left, Is.SubsetOf(ImageActors(WholePhase.Rows)));
        Assert.That(left, Has.Count.GreaterThanOrEqualTo(10), "three in Utopian Sky, the four of Turn of the Heavens and its bound images, three in Fall of Faith");
    }

    [Test]
    public void TheFogShowsOnlyTheImagesNearThePlayer()
    {
        var seen = new List<(float Distance, bool Visible)>();
        var staged = Play(P1Practice.UtopianSky, p =>
        {
            if (!p.Crossed(37f) || p.Member(PartyRole.CasterDps) is not { } player) return;
            foreach (var image in p.World.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId == BNpcBaseId.FatebreakerImage))
                seen.Add((Vector3.Distance(image.Position, player.Position), image.Visible));
        });
        Assert.That(staged.Run.Passed, staged.Run.ToString());
        Assert.That(seen, Has.Count.EqualTo(8));
        Assert.That(seen.Where(s => s.Distance > FogSightRange + 0.5f).Select(s => s.Visible), Is.Not.Empty.And.All.False);
        Assert.That(seen.Where(s => s.Distance < FogSightRange - 0.5f).Select(s => s.Visible), Is.All.True);
    }
}
