using System.Globalization;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Tests.FruP2Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Pinned: Hallowed Ray on MT, the blue mirror W at (-20,0), the reds N and E, Banish as pairs on
// the supports.
//
//    7.75 Hallowed Ray from (0,0) at the stack on MT.
//   25.02 Scythe Kick from (7.5,0); tanks and melee around her (MT at (9.3,-1.26)), the rest around
//         the blue mirror.
//   31.76 House of Light from the blue mirror and from the Usurper, each at its four nearest.
//   41.73 the reds' House of Light: the healers and ranged at N, tanks and melee at E, each lined up
//         left to right facing out (H1 R1 R2 H2 at N, R1 at (-1.41,-18.31); T1 M1 M2 T2 at E).
//   47.27 Banish pairs, between the reds: MT+M1 (13.1,-5.3), OT+M2 (13.1,3.9), SH+C (5.3,-13.1),
//         RH+R (-3.9,-13.1).
public class FruP2MirrorMirrorScenarioTests
{
    private static NegativeRun<FruP2UsurperOfFrostScenario> MirrorMirror(PartyRole player, Action<FruP2UsurperOfFrostStateOverrides>? tweak = null)
        => Negative<FruP2UsurperOfFrostScenario>(player)
            .Overrides<FruP2UsurperOfFrostStateOverrides>(o =>
            {
                TabMirrorMirror(o);
                o.RayTarget = MainTank;
                o.BlueOctant = 6;
                o.FirstRedOctant = 0;
                o.MirrorBanishPairs = true;
                o.MirrorBanishSupportPairs = true;
                tweak?.Invoke(o);
            });

    [Test]
    public void RayTargetLeavingTheStackDies()
        => MirrorMirror(MainTank)
            .TeleportAt(MirrorMirrorStarts + 7.1f, to: new(10, 0))
            .ShouldKill(ActionId.HallowedRay, MainTank);

    [Test]
    public void HallowedRayLandsWellAfterSevenSeconds()
        => MirrorMirror(MainTank)
            .TeleportAt(MirrorMirrorStarts + 7.6f, to: new(10, 0))
            .ShouldKill(ActionId.HallowedRay, MainTank);

    [Test]
    public void StandingOutsideTheKickHoleDies()
        => MirrorMirror(OffTank)
            .TeleportAt(MirrorMirrorStarts + 30.5f, to: new(3, 5))
            .ShouldKill(ActionId.ScytheKick, OffTank);

    [Test]
    public void MissingTheRedMirrorsHoleDies()
        => MirrorMirror(RegenHealer)
            .TeleportAt(MirrorMirrorStarts + 40.5f, to: new(5, -5))
            .ShouldKill(ActionId.ReflectedScytheKickCast, RegenHealer);

    [Test]
    public void TwoBaitsOnOneSpotAtTheUsurperDie()
        => MirrorMirror(MeleeDpsA)
            .TeleportAt(MirrorMirrorStarts + 31.2f, to: new(9.302f, -1.262f))
            .ShouldKill(ActionId.HouseOfLightDiamondDust, MainTank, MeleeDpsA);

    [Test]
    public void TwoBaitsOnOneSpotAtARedMirrorDie()
        => MirrorMirror(CasterDps)
            .TeleportAt(MirrorMirrorStarts + 40.9f, to: new(-1.414f, -18.315f))
            .ShouldKill(ActionId.HouseOfLightDiamondDust, PhysRangedDps, CasterDps);


    private static IReadOnlyList<Dictionary<string, string>> Played(Action<FruP2UsurperOfFrostStateOverrides>? tweak = null)
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), 0, 1, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var picked = TabMirrorMirror(o);
                picked.BlueOctant = 6;
                picked.FirstRedOctant = 0;
                tweak?.Invoke(picked);
            },
            Finished = fake => rows = fake.Timeline.Rows.ToList(),
        });
        Assert.That(run.Passed, run.ToString);
        return rows;
    }

    private static float Number(Dictionary<string, string> row, string column) => float.Parse(row[column], CultureInfo.InvariantCulture);

    private static List<Dictionary<string, string>> Of(IReadOnlyList<Dictionary<string, string>> rows, string kind, uint id)
        => rows.Where(r => r["kind"] == kind && r["id"] == id.ToString()).ToList();

    [Test]
    public void OnlyTheTwoRedMirrorsStandInAsEnemiesAndTheyFaceTheCentre()
    {
        var mirrors = Of(Played(), "spawn", BNpcBaseId.RedMirror);
        Assert.That(mirrors.Select(m => (Number(m, "x"), Number(m, "z"))), Is.EquivalentTo(new[] { (100f, 80f), (120f, 100f) }));
        Assert.That(mirrors.Select(m => MathF.Abs(Number(m, "rot"))), Is.EquivalentTo(new[] { 0f, 1.57f }));
        Assert.That(mirrors, Has.All.Matches<Dictionary<string, string>>(m => m["detail"].Contains("targetable=0")));
    }

    [Test]
    public void EachRedMirrorIsInTheEnmityListForItsWholeCastBar()
    {
        var rows = Played();
        var mirrors = Of(rows, "spawn", BNpcBaseId.RedMirror).Select(m => m["actor"]).ToList();
        var casts = Of(rows, "cast", ActionId.ReflectedScytheKickCast);
        Assert.That(casts.Select(c => c["actor"]), Is.EquivalentTo(mirrors));
        foreach (var cast in casts)
        {
            Assert.That(Number(cast, "t"), Is.EqualTo(107.17f).Within(0.05f));
            Assert.That(cast["detail"], Does.Contain("cast=9.70s"));
            var kick = Of(rows, "ability", ActionId.ReflectedScytheKickCast).Single(r => r["actor"] == cast["actor"]);
            var listed = rows.Where(r => r["kind"] == "enemy_list" && r["actor"] == cast["actor"]).ToList();
            Assert.That(Number(listed.Last(r => r["name"] == "added" && Number(r, "t") < Number(cast, "t")), "t"), Is.LessThan(106f));
            Assert.That(listed.Where(r => r["name"] == "removed" && Number(r, "t") > 95f).Min(r => Number(r, "t")), Is.GreaterThan(Number(kick, "t")));
        }
    }

    [Test]
    public void TheRedMirrorsLeaveTheEnmityListBeforeLightRampant()
    {
        var rows = Played();
        foreach (var mirror in Of(rows, "spawn", BNpcBaseId.RedMirror))
        {
            var last = rows.Last(r => r["kind"] == "enemy_list" && r["actor"] == mirror["actor"]);
            Assert.That(last["name"], Is.EqualTo("removed"));
            Assert.That(Number(last, "t"), Is.LessThan(LightRampantStarts));
        }
    }

    [Test]
    public void TheBotsSetOffForTheRedMirrorsSoonAfterTheFirstHousesOfLight()
    {
        var rows = Played();
        var walks = rows.Where(r => r["kind"] == "move" && r["actor"].StartsWith("10") && Number(r, "t") is > 107.93f and < 116f).GroupBy(r => r["actor"]).ToList();
        Assert.That(walks, Has.Count.EqualTo(7));
        Assert.That(walks.Select(w => w.Min(r => Number(r, "t"))), Has.All.InRange(108f, 110.5f));
        Assert.That(walks.Select(w => w.Max(r => Number(r, "t"))), Has.All.LessThan(112.5f));
    }

    [Test]
    public void TheHousesOfLightAndBanishLandWhenRetailsDo()
    {
        var rows = Played(o => o.MirrorBanishPairs = true);
        var houses = Of(rows, "ability", ActionId.HouseOfLightDiamondDust).Select(r => Number(r, "t")).ToList();
        Assert.That(houses.Count(t => MathF.Abs(t - 107.93f) < 0.05f), Is.EqualTo(8));
        Assert.That(houses.Count(t => MathF.Abs(t - 117.90f) < 0.05f), Is.EqualTo(8));
        Assert.That(Of(rows, "ability", ActionId.BanishPairs).Select(r => Number(r, "t")), Has.All.EqualTo(123.44f).Within(0.05f));
    }

    [Test]
    public void BanishPairLeftAloneDies()
        => MirrorMirror(MainTank)
            .TeleportAt(MirrorMirrorStarts + 46.5f, to: new(0, 10))
            .ShouldKill(ActionId.BanishPairs, MainTank);

    [Test]
    public void BanishSpreadsOverlappingDie()
        => MirrorMirror(MainTank, o => o.MirrorBanishPairs = false)
            .TeleportAt(MirrorMirrorStarts + 46.5f, to: new(17.8f, 3.4f))
            .ShouldKill(ActionId.BanishSpread, MainTank, OffTank);
}
