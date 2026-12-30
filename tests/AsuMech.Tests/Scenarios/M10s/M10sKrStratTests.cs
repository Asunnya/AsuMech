using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M10s;
using AsuMech.Scenarios.M10s.AlleyOopTwo;
using AsuMech.Scenarios.M10s.DeepVarial;
using AsuMech.Scenarios.M10s.InsaneAir;
using AsuMech.Scenarios.M10s.Opener;
using AsuMech.Scenarios.M10s.SickestTakeoff;
using AsuMech.Scenarios.M10s.Snaking;
using AsuMech.Scenarios.M10s.XtremeSnaking;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.M10s.M10sConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class M10sKrStratTests
{
    private static IEnumerable<IScenario> Parts()
        => ScenarioCatalog.Create().Scenarios.Where(s => s.GetType().Namespace!.Contains(".M10s"));

    // Saved picks are indexes, so a new strat may only come after the others.
    [Test]
    public void EveryPartListsItLastAndKeepsTheOthersSelectable()
    {
        Assert.That(Parts().Count(), Is.EqualTo(9));
        foreach (var part in Parts())
        {
            Assert.That(UmadKr.Index(part), Is.EqualTo(part.AiStrats.Count - 1), part.GetType().Name);
            Assert.That(part.AiStrats.Select(s => s.Group), Is.EqualTo(new[] { "NA", "KR" }), part.GetType().Name);
        }
    }

    [Test]
    public void ItPutsDownItsOwnMarksAndTheOtherStratKeepsToxics()
    {
        Assert.That(new M10sZone().WaymarkPresets.Select(p => p.Name), Is.EqualTo(new[] { "Toxic Friends", "KR" }));
        foreach (var part in Parts())
        {
            Assert.That(WaymarksOf(part.AiStrats, 0), Is.EqualTo(ToxicWaymarks), part.GetType().Name);
            Assert.That(WaymarksOf(part.AiStrats, UmadKr.Index(part)), Is.EqualTo(KrWaymarks), part.GetType().Name);
            Assert.That(WaymarksOf(part.AiStrats, null), Is.EqualTo(ToxicWaymarks), part.GetType().Name);
        }
        var numbers = KrWaymarks.Where(w => w.Slot is WaymarkSlot.One or WaymarkSlot.Two or WaymarkSlot.Three or WaymarkSlot.Four);
        Assert.That(numbers.Max(w => UmadKr.Flat(w.Offset).Length()), Is.LessThan(8f));
    }

    [Test]
    public void EverySeatSurvivesAnyRoll([Range(1, 16)] int seed)
    {
        foreach (var part in Parts())
        {
            var run = ScenarioRun.Execute(part.GetType(), UmadKr.Index(part), seed, new ScenarioRunOptions { WriteArtifactsOnFailure = false });
            Assert.That(run.Passed, run.ToString());
        }
    }

    // ---- Opener ----

    [Test]
    public void AllFourChargesAreBaitedOnRedHotsOwnWall([Values(0, 1, 2, 3)] int wall)
    {
        PartyRole[] order = [CasterDps, MeleeDpsA, RegenHealer, OffTank];
        Vector2[] drawn = [new(-19.2f, -19.4f), new(1.3f, -19.4f), new(-19.4f, -14.7f), new(1.5f, -14.8f)];
        var times = M10sOpenerScenario.FloaterHitAt.Select(t => t - 0.1f).ToArray();
        void Pin(object o) { ((M10sOpenerStateOverrides)o).Wall = wall; ((M10sOpenerStateOverrides)o).FloaterOrder = order; }
        var spots = BotSpots.At<M10sOpenerScenario>(4, times, UmadKr.Index<M10sOpenerScenario>(), Pin);
        for (var i = 0; i < times.Length; i++)
            Assert.That(Vector2.Distance(spots[times[i]][order[i]], Turned(drawn[i], wall)), Is.LessThan(0.5f), $"#{i + 1} at {spots[times[i]][order[i]]}");
    }

    [Test]
    public void ThePyrotationsAreTakenInTheSliceOppositeTheBait([Range(1, 8)] int seed)
    {
        var spots = new List<Vector2>();
        Vector2 boss = default, bunch = default;
        var run = UmadKr.Watch<M10sOpenerScenario>(seed, [M10sOpenerScenario.CutbackCastAt, .. M10sOpenerScenario.PyrotationHitAt], (p, _, time) =>
        {
            var middle = PerRole.All.Select(r => UmadKr.Flat(p.Member(r)!.Position)).Aggregate(Vector2.Zero, (a, b) => a + b / 8f);
            if (time == M10sOpenerScenario.CutbackCastAt)
            {
                bunch = middle;
                boss = UmadKr.Flat(p.World.Children.OfType<SimEnemy>().Single(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.RedHot).Position);
            }
            else spots.Add(middle);
        });
        Assert.That(run.Passed, run.ToString());
        var away = Vector2.Normalize(boss - bunch);
        foreach (var spot in spots)
            Assert.That(Vector2.Dot(Vector2.Normalize(spot - boss), away), Is.GreaterThan(0.95f), $"boss {boss} bait {bunch} stack {spot}");
        Assert.That(spots.Select(s => Vector2.Distance(s, boss)), Is.Ordered);
    }

    [Test]
    public void StandingInTheSweptFireAfterCutbackKills()
        => Negative<M10sOpenerScenario>(PhysRangedDps, UmadKr.Index<M10sOpenerScenario>())
            .FreezeAt(M10sOpenerScenario.CutbackHitAt - 0.5f)
            .ShouldKill(ActionId.CutbackBlaze, PhysRangedDps);

    // ---- Sickest Take-off ----

    // The wave rises north and Deep Blue surfs the west lane, as the sheet draws it.
    private static void WestLaneHit(object overrides)
    {
        var o = (M10sSickestTakeoffStateOverrides)overrides;
        (o.WaveFrom, o.Lane, o.EightOrbs, o.DoubleDip, o.Facing) = (0, 1, true, true, 0);
    }

    [Test]
    public void EightOrbsAreSpreadTankMeleeHealerRangedFromTheWaveOutward()
    {
        var at = UmadKr.At<M10sSickestTakeoffScenario>(2, M10sSickestTakeoffScenario.OrbsResolveAt - 0.05f, WestLaneHit);
        foreach (var group in new[] { new[] { MainTank, MeleeDpsA, RegenHealer, PhysRangedDps }, [OffTank, MeleeDpsB, ShieldHealer, CasterDps] })
        {
            Assert.That(group.Select(r => at[r].Y), Is.Ordered);
            Assert.That(at[group[0]].Y, Is.LessThan(-15f));
            Assert.That(at[group[3]].Y, Is.GreaterThan(8f));
        }
        Assert.That(new[] { MainTank, MeleeDpsA, RegenHealer, PhysRangedDps }.Max(r => at[r].X), Is.LessThan(new[] { OffTank, MeleeDpsB, ShieldHealer, CasterDps }.Min(r => at[r].X)));
    }

    [Test]
    public void DoubleDipIsDodgedClockwise()
    {
        float[] times = [M10sSickestTakeoffScenario.FirstConesAt - 0.1f, M10sSickestTakeoffScenario.SecondConesAt - 0.1f];
        var spots = BotSpots.At<M10sSickestTakeoffScenario>(2, times, UmadKr.Index<M10sSickestTakeoffScenario>(), WestLaneHit);
        foreach (var role in PerRole.All)
            Assert.That(MathF.IEEERemainder(Bearing(spots[times[1]][role]) - Bearing(spots[times[0]][role]), 360f), Is.EqualTo(22.5f).Within(3f), role.ToString());
    }

    [Test]
    public void OnlyTheOffTankIsFarFromDeepBlueForDeepImpactAndStandsBehindHim()
    {
        var at = UmadKr.At<M10sSickestTakeoffScenario>(2, M10sSickestTakeoffScenario.DeepImpactHitAt - 0.1f, WestLaneHit);
        Assert.That(at[OffTank].Y, Is.GreaterThan(6f));
        foreach (var role in AllBut(OffTank)) Assert.That(at[role].Y, Is.LessThan(-2.5f), role.ToString());
    }

    [Test]
    public void ANonTankFurthestFromDeepBlueDiesToDeepImpact()
        => Negative<M10sSickestTakeoffScenario>(CasterDps, UmadKr.Index<M10sSickestTakeoffScenario>())
            .Overrides<M10sSickestTakeoffStateOverrides>(o => WestLaneHit(o))
            .TeleportAt(M10sSickestTakeoffScenario.DeepImpactHitAt - 1f, to: new Vector2(15f, -10f))
            .ShouldKill(ActionId.DeepImpactHit, CasterDps);

    // ---- Insane Air ----

    [Test]
    public void TheFanRunsMeleeTankHealerRangedFromTheBosssSide()
    {
        var at = UmadKr.At<M10sInsaneAirScenario>(1, M10sInsaneAirScenario.StopAt[0], o => ((M10sInsaneAirStateOverrides)o).Variant = 3);
        Assert.That(new[] { MeleeDpsA, MainTank, RegenHealer, PhysRangedDps }.Select(r => at[r].X), Is.Ordered);
        Assert.That(new[] { MeleeDpsB, OffTank, ShieldHealer, CasterDps }.Select(r => at[r].X), Is.Ordered.Descending);
    }

    [Test]
    public void ForTheBusterTheOthersWaitBetweenTheBossAndTheBoard()
    {
        var at = UmadKr.At<M10sInsaneAirScenario>(1, M10sInsaneAirScenario.StopAt[0], o => ((M10sInsaneAirStateOverrides)o).Variant = 2);
        Assert.That(Vector2.Distance(at[OffTank], InsaneAirVariant.RedHotPath[0]), Is.LessThan(1f));
        foreach (var role in new[] { ShieldHealer, MeleeDpsB, CasterDps })
        {
            Assert.That(at[role].X, Is.InRange(6f, 9f), role.ToString());
            Assert.That(at[role].Y, Is.InRange(10f, 16f), role.ToString());
        }
    }

    [Test]
    public void WaitingOnTheBusterKills()
        => Negative<M10sInsaneAirScenario>(MeleeDpsB, UmadKr.Index<M10sInsaneAirScenario>())
            .Overrides<M10sInsaneAirStateOverrides>(o => o.Variant = 2)
            .TeleportAt(M10sInsaneAirScenario.StopAt[0], to: new Vector2(2f, 13f))
            .ShouldKill(ActionId.VerticalBlastHit, MeleeDpsB);

    // ---- Snaking ----

    private static void LightPartyTwoIsFire(object overrides)
    {
        var o = (M10sSnakingStateOverrides)overrides;
        (o.FireOnTheNearest, o.DeepBlueSouth, o.DoubleDip, o.WaveFromNorth) = (true, false, false, true);
    }

    [Test]
    public void TankAndMeleeTakeTheNarrowSideOfDeepBlueWithTheDpsOnTheWall()
    {
        var at = UmadKr.At<M10sSnakingScenario>(1, M10sSnakingScenario.FirstConesAt - 0.1f, LightPartyTwoIsFire);
        Assert.That(new[] { MainTank, MeleeDpsA }.Max(r => at[r].Y), Is.LessThan(-12f));
        Assert.That(new[] { RegenHealer, PhysRangedDps }.Min(r => at[r].Y), Is.GreaterThan(-8f));
        Assert.That(at[MeleeDpsA].X, Is.LessThan(at[MainTank].X));
        Assert.That(at[PhysRangedDps].X, Is.LessThan(at[RegenHealer].X));
    }

    [Test]
    public void TheWaterGroupMeetsEastOfDeepBlueWhicheverCastItWas([Values] bool doubleDip)
    {
        var at = UmadKr.At<M10sSnakingScenario>(1, M10sSnakingScenario.SecondConesAt - 0.1f, o => { LightPartyTwoIsFire(o); ((M10sSnakingStateOverrides)o).DoubleDip = doubleDip; });
        foreach (var role in new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps })
            Assert.That(Vector2.Distance(at[role], new Vector2(-13f, -10f)), Is.LessThan(1.5f), role.ToString());
    }

    [Test]
    public void TheFireTankTakesHotImpactAloneOnAnInvuln()
    {
        var run = UmadKr.Watch<M10sSnakingScenario>(1, [M10sSnakingScenario.HotImpactHitAt - 0.1f], (p, _, _) =>
        {
            var tank = UmadKr.Flat(p.Member(OffTank)!.Position);
            foreach (var role in AllBut(OffTank)) Assert.That(Vector2.Distance(UmadKr.Flat(p.Member(role)!.Position), tank), Is.GreaterThan(7f), role.ToString());
        }, LightPartyTwoIsFire);
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void AFireTankWithoutAnInvulnDiesToHotImpact()
        => Negative<M10sSnakingScenario>(OffTank, UmadKr.Index<M10sSnakingScenario>())
            .Overrides<M10sSnakingStateOverrides>(o => LightPartyTwoIsFire(o))
            .WithMitigationChecks()
            .TeleportAt(32f, to: new Vector2(8f, 1f))
            .ShouldKill(ActionId.HotImpactOnFire, OffTank);

    // ---- Deep Varial ----

    // Deep Blue stands at the north wall, as the sheet draws it; light party two is fire.
    private static void DeepBlueNorth(object overrides, int lane, bool spread)
    {
        var o = (M10sDeepVarialStateOverrides)overrides;
        (o.PlayerFire, o.WaveFromNorth, o.VarialSpread, o.Lane, o.TakeoffSpread) = (null, false, true, lane, spread);
    }

    [Test]
    public void FireTakesTheClearSideAndWaterThePuddles([Values(1, 2, 3, 4)] int seed)
    {
        var run = UmadKr.Watch<M10sDeepVarialScenario>(seed, [M10sDeepVarialScenario.DeepVarialHitAt], (p, _, _) =>
        {
            foreach (var role in PerRole.All)
            {
                var member = p.Member(role)!;
                Assert.That(member.Position.X, member.HasStatus(StatusId.Firesnaking) ? Is.LessThan(-3f) : Is.GreaterThan(3f), role.ToString());
                Assert.That(member.Position.Z, Is.LessThan(-11f), role.ToString());
            }
        }, o => DeepBlueNorth(o, 0, true));
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void BothColoursSpreadTankMeleeHealerFromTheMiddleOfTheWallWithTheRangedBelowTheCorner([Values(1, 2)] int seed)
    {
        var run = UmadKr.Watch<M10sDeepVarialScenario>(seed, [M10sDeepVarialScenario.DeepVarialHitAt], (p, _, _) =>
        {
            foreach (var group in new[] { new[] { MainTank, MeleeDpsA, RegenHealer, PhysRangedDps }, [OffTank, MeleeDpsB, ShieldHealer, CasterDps] })
            {
                var at = group.Select(r => UmadKr.Flat(p.Member(r)!.Position)).ToArray();
                Assert.That(at[..3].Select(s => MathF.Abs(s.X)), Is.Ordered);
                Assert.That(at[..3].Max(s => s.Y), Is.LessThan(at[3].Y - 4f));
            }
        }, o => DeepBlueNorth(o, 0, true));
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void EveryRollOfTheSecondHalfIsSurvived([Values(-1, 0, 1)] int lane, [Values] bool spread, [Values] bool north, [Values(3, 7)] int seed)
    {
        var tankIsFurthest = false;
        var run = UmadKr.Watch<M10sDeepVarialScenario>(seed, [M10sDeepVarialScenario.DeepImpactHitAt - 0.1f, 55.5f], (p, _, time) =>
        {
            if (time > 50f) return;
            var furthest = p.World.Party.ActiveMembers().OrderByDescending(m => Vector3.Distance(m.Position, M10sDeepVarialScenario.DeepBlueLands)).First();
            tankIsFurthest = new[] { MainTank, OffTank }.Any(r => p.Member(r) == furthest && furthest.HasStatus(StatusId.Watersnaking));
        }, o => { DeepBlueNorth(o, lane, spread); ((M10sDeepVarialStateOverrides)o).WaveFromNorth = north; });
        Assert.That(run.Passed, run.ToString());
        Assert.That(tankIsFurthest, Is.True);
    }

    [Test]
    public void FireOnThePuddleSideDiesToTheSteam()
    {
        Negative<M10sDeepVarialScenario>(OffTank, UmadKr.Index<M10sDeepVarialScenario>())
            .Overrides<M10sDeepVarialStateOverrides>(o => { DeepBlueNorth(o, 0, true); o.PlayerFire = true; })
            .TeleportAt(M10sDeepVarialScenario.FirstSteamAt, to: new Vector2(17f, 6f))
            .ShouldKill(ActionId.SteamBurst, OffTank);
    }

    // ---- Xtreme Snaking ----

    [Test]
    public void TheMeleeOpensTheFanOnTheBosssSideInXtremeSnakingToo([Values(1, 2, 3)] int seed)
    {
        var run = UmadKr.Watch<M10sXtremeSnakingScenario>(seed, [M10sXtremeSnakingScenario.StopAt[0]], (p, _, _) =>
        {
            var north = PerRole.All.Where(r => p.Member(r)!.Position.Z < 0f).ToList();
            Assert.That(north.MinBy(r => p.Member(r)!.Position.X), Is.AnyOf(MeleeDpsA, MeleeDpsB));
        }, o => ((M10sXtremeSnakingStateOverrides)o).Pattern = 0);
        Assert.That(run.Passed, run.ToString());
    }

    // ---- Alley-oop 2 ----

    [Test]
    public void TheConesAreTakenOnTheWallsAndTheStacksWalkRoundToMarkThree([Values] bool doubleDip)
    {
        float[] times = [M10sAlleyOopTwoScenario.FirstConesAt - 0.1f, M10sAlleyOopTwoScenario.InfernoHitAt - 0.1f, .. M10sAlleyOopTwoScenario.PyrotationHitAt.Select(t => t - 0.1f), 31.5f];
        var spots = BotSpots.At<M10sAlleyOopTwoScenario>(5, times, UmadKr.Index<M10sAlleyOopTwoScenario>(), o => ((M10sAlleyOopTwoStateOverrides)o).DoubleDip = doubleDip);
        foreach (var time in times[..2])
        foreach (var role in PerRole.All)
            Assert.That(MathF.Max(MathF.Abs(spots[time][role].X), MathF.Abs(spots[time][role].Y)), Is.EqualTo(18.5f).Within(0.6f), $"{role} at {time}");
        Vector2[] stacks = [new(-0.5f, 0f), new(0f, -8f), new(7.5f, -3.5f), new(7f, 4f)];
        for (var i = 0; i < stacks.Length; i++)
            Assert.That(Vector2.Distance(spots[times[i + 2]][RegenHealer], stacks[i]), Is.LessThan(1f), $"stack {i + 1}");
        Assert.That(Vector2.Distance(spots[times[2]][OffTank], new Vector2(-6.5f, 5.2f)), Is.LessThan(1f));
    }

    [Test]
    public void SharingAConeKills()
        => Negative<M10sAlleyOopTwoScenario>(CasterDps, UmadKr.Index<M10sAlleyOopTwoScenario>())
            .Overrides<M10sAlleyOopTwoStateOverrides>(o => o.DoubleDip = true)
            .TeleportAt(M10sAlleyOopTwoScenario.FirstConesAt - 0.5f, to: new Vector2(0f, -14f))
            .ShouldKillSomeone(ActionId.DoubleDipFirst);

    private static float Bearing(Vector2 at) => MathF.Atan2(at.X, -at.Y) * 180f / MathF.PI;

    // Spots drawn with Red Hot on the north wall, turned onto the rolled one.
    private static Vector2 Turned(Vector2 at, int wall) => wall switch
    {
        0 => at,
        1 => new Vector2(-at.Y, at.X),
        2 => -at,
        _ => new Vector2(at.Y, -at.X),
    };
}
