using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Ucob.P2Nael;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Ucob.UcobConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
// Nael lands on the main tank at (0, 9).
public class UcobP2NaelScenarioTests
{
    // The clear's push: after Ravensbeak, Nael stops being a target and the dragons leave.
    [Test]
    public void NaelIsPushedAndTheDragonsLeaveAfterRavensbeak()
    {
        bool? targetableBefore = null, targetableAfter = null;
        int? dragonsBefore = null, dragonsAfter = null;
        var dragonIds = new[] { BNpcBaseId.Firehorn, BNpcBaseId.Iceclaw, BNpcBaseId.Thunderwing, BNpcBaseId.TailOfDarkness, BNpcBaseId.FangOfLight };
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, 1, new ScenarioRunOptions
        {
            StopAt = UcobP2NaelScenario.End - 0.1f,
            Probe = p =>
            {
                SimEnemy? Nael() => p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.NaelDeusDarnus);
                int Dragons() => p.World.Children.OfType<SimEnemy>().Count(e => e.IsActive && dragonIds.Contains(e.BNpcBaseId));
                if (p.Crossed(UcobP2NaelScenario.NaelUntargetable - 0.5f)) { targetableBefore = Nael()?.Targetable; dragonsBefore = Dragons(); }
                if (p.Crossed(UcobP2NaelScenario.DragonsLeave + 0.1f)) { targetableAfter = Nael()?.Targetable; dragonsAfter = Dragons(); }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(targetableBefore, Is.True);
            Assert.That(dragonsBefore, Is.EqualTo(5));
            Assert.That(targetableAfter, Is.False);
            Assert.That(dragonsAfter, Is.EqualTo(0));
        });
    }

    [Test]
    public void RavensbeakLeavesTheTankWithPiercingResistanceDown()
    {
        bool? vulnerable = null;
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, 1, new ScenarioRunOptions
        {
            StopAt = UcobP2NaelScenario.NaelUntargetable,
            Probe = p =>
            {
                if (p.Crossed(UcobP2NaelScenario.NaelUntargetable - 1f))
                    vulnerable = p.World.Party.Get(MainTank)?.HasStatus(StatusId.PiercingResistanceDownII);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(vulnerable, Is.True);
    }

    // Each dragon's attack lands on the players it targets, so the client plays their hits.
    [Test]
    public void TheDragonsAttacksHitTheirTargets()
    {
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, 2, new ScenarioRunOptions { StopAt = UcobP2NaelScenario.RavensbeakCast });
        Assert.That(run.Passed, run.ToString);
        var rows = ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows.Where(r => r["kind"] == "ability").ToList();
        var attacks = new (uint Action, string Dragon, int Count)[]
        {
            (ActionId.Iceball, "Iceclaw", UcobP2NaelScenario.IceHits.Count(t => t < UcobP2NaelScenario.RavensbeakCast)),
            (ActionId.ChainLightning, "Thunderwing", UcobP2NaelScenario.ThunderMarks.Length),
            (ActionId.Deathstorm, "tail of darkness", UcobP2NaelScenario.Deathstorms.Length),
            (ActionId.DragonFireball, "Firehorn", UcobP2NaelScenario.FireTethers.Length),
        };
        Assert.Multiple(() =>
        {
            foreach (var (action, dragon, count) in attacks)
            {
                var hits = rows.Where(r => r["id"] == action.ToString()).ToList();
                Assert.That(hits, Has.Count.EqualTo(count), dragon);
                Assert.That(hits.Select(r => r["actor_name"]), Is.All.EqualTo(dragon), dragon);
                Assert.That(hits.Select(r => r["targets"]), Is.All.Not.Empty, dragon);
            }
        });
    }

    // Fang of Light casts each puddle itself; a cleanse circle stays up a while even once it is taken.
    [Test]
    public void FangOfLightCastsThePuddlesAndTheCleansesStayVisible([Values(1, 2, 3)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, seed, new ScenarioRunOptions { StopAt = UcobP2NaelScenario.RavensbeakCast });
        Assert.That(run.Passed, run.ToString);
        var rows = ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows;
        var casts = rows.Where(r => r["kind"] == "cast" && r["id"] == ActionId.WingsOfSalvation.ToString()).ToList();
        var circles = rows.Where(r => r["kind"] == "eobj_spawn" && r["id"] == EObjId.WingsOfSalvationCleanse.ToString()).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(casts, Has.Count.EqualTo(UcobP2NaelScenario.WingsCasts.Sum(set => set.Length)));
            Assert.That(casts.Select(r => r["actor_name"]), Is.All.EqualTo("fang of light"));
            Assert.That(circles, Has.Count.EqualTo(casts.Count));
            foreach (var circle in circles)
            {
                var gone = rows.FirstOrDefault(r => r["kind"] == "despawn" && r["actor"] == circle["actor"] && Number(r["t"]) >= Number(circle["t"]));
                if (gone != null) Assert.That(Number(gone["t"]) - Number(circle["t"]), Is.GreaterThan(1.5f));
            }
        });
    }

    // The sword of Dalamud in the centre steps down through the opener, all on one arena EObj.
    [Test]
    public void TheCentreSwordSinksThroughTheOpener()
    {
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, 1, new ScenarioRunOptions { StopAt = UcobP2NaelScenario.DalamudDive + 1f });
        Assert.That(run.Passed, run.ToString);
        var beats = ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows
            .Where(r => r["kind"] == "ac" && r["id"] == "0x19D" && Number(r["t"]) > 5f).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(beats, Has.Count.EqualTo(UcobP2NaelScenario.SwordSinks.Length));
            Assert.That(beats.Select(r => r["actor"]).Distinct().Count(), Is.EqualTo(1));
        });
    }

    // The stack turns a quarter clockwise round Nael for each puddle, so each lands a quarter on from the last.
    [Test]
    public void TheStackTurnsAQuarterClockwisePerPuddle([Range(0, 9)] int seed)
    {
        var casts = UcobP2NaelScenario.WingsCasts.SelectMany((set, s) => set.Select(at => (Set: s, At: at))).ToList();
        var naels = new List<Vector3>();
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, seed, new ScenarioRunOptions
        {
            StopAt = UcobP2NaelScenario.RavensbeakCast,
            Probe = p =>
            {
                if (casts.Any(c => p.Crossed(c.At)))
                    naels.Add(p.World.Children.OfType<SimEnemy>().First(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.NaelDeusDarnus).Position);
            },
        });
        Assert.That(run.Passed, run.ToString);
        var puddles = ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows
            .Where(r => r["kind"] == "cast" && r["id"] == ActionId.WingsOfSalvation.ToString())
            .Select(r => new Vector2(Number(r["x"]), Number(r["z"]))).ToList();
        Assert.That(puddles, Has.Count.EqualTo(casts.Count));
        var bearings = puddles.Select((at, i) => MathF.Atan2(at.X - naels[i].X, -(at.Y - naels[i].Z)) * 180f / MathF.PI).ToList();
        Assert.Multiple(() =>
        {
            for (var k = 1; k < casts.Count; k++)
            {
                if (casts[k].Set != casts[k - 1].Set) continue;
                var turn = float.Ieee754Remainder(bearings[k] - bearings[k - 1], 360f);
                // The last dance starts on the step nearest the fourth fire's stack, which can sit between two.
                var slack = casts[k].Set == 2 && k == casts.FindIndex(c => c.Set == 2) + 1 ? 45f : 25f;
                Assert.That(turn, Is.EqualTo(90f).Within(slack), $"puddle {k}");
            }
        });
    }

    // Each cleanse goes to whoever's Doom is closest to running out.
    [Test]
    public void TheLowestDoomTakesEachCleanse([Range(0, 9)] int seed)
    {
        var wrong = new List<string>();
        var remaining = new Dictionary<PartyRole, float>();
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, seed, new ScenarioRunOptions
        {
            StopAt = UcobP2NaelScenario.RavensbeakCast,
            Overrides = seed % 2 == 0 ? null : o => ((UcobP2NaelStateOverrides)o).DoomTargets =
                [[MeleeDpsB, CasterDps], [ShieldHealer, PhysRangedDps, MeleeDpsA], [RegenHealer, OffTank, CasterDps]],
            Probe = p =>
            {
                var now = new Dictionary<PartyRole, float>();
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } m && m.IsAlive() && m.FindStatus(StatusId.Doom) is { } doom) now[role] = doom.Remaining;
                foreach (var (role, left) in remaining)
                    if (!now.ContainsKey(role) && left > 0.2f && remaining.Values.Min() < left - 0.01f)
                        wrong.Add($"{role} took a cleanse at {p.Time:F2} with {left:F2}s left while another had {remaining.Values.Min():F2}s");
                remaining.Clear();
                foreach (var (role, left) in now) remaining[role] = left;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(wrong, Is.Empty);
    }

    private static float Number(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    [Test]
    public void StandingInAThermionicBurstSliceKills()
        => Negative<UcobP2NaelScenario>(CasterDps)
            .TeleportAt(15f, to: new Vector2(0f, 12f))
            .ShouldKill(ActionId.ThermionicBurst, CasterDps);

    [Test]
    public void TwoMeteorStreamsOnOneSpotKillBoth()
        => Negative<UcobP2NaelScenario>(MeleeDpsA)
            .Overrides<UcobP2NaelStateOverrides>(o => o.MeteorOrder = [MainTank, MeleeDpsA, RegenHealer, ShieldHealer, OffTank, MeleeDpsB, PhysRangedDps, CasterDps])
            .TeleportAt(13.4f, to: new Vector2(4.6f, 11.1f))
            .ShouldKill(ActionId.MeteorStream, MeleeDpsA, MainTank);

    [Test]
    public void StandingBesideTheTankForDalamudDiveKills()
        => Negative<UcobP2NaelScenario>(MeleeDpsA)
            .TeleportAt(19.7f, to: new Vector2(0f, 10.5f))
            .ShouldKill(ActionId.DalamudDive, MeleeDpsA);

    [Test]
    public void StandingNextToAThunderstruckPlayerKills()
        => Negative<UcobP2NaelScenario>(CasterDps)
            .Overrides<UcobP2NaelStateOverrides>(o => o.ThunderTargets = [[MeleeDpsA, MeleeDpsB], [MeleeDpsA, MeleeDpsB], [RegenHealer, ShieldHealer], [RegenHealer, ShieldHealer]])
            .TeleportAt(44f, to: new Vector2(-5.2f, 9f))
            .ShouldKill(ActionId.ChainLightningSplash, CasterDps);

    [Test]
    public void TwoThunderstruckPlayersTogetherKillEachOther()
        => Negative<UcobP2NaelScenario>(CasterDps)
            .Overrides<UcobP2NaelStateOverrides>(o => o.ThunderTargets = [[MeleeDpsA, CasterDps], [MeleeDpsB, PhysRangedDps], [RegenHealer, ShieldHealer], [MainTank, OffTank]])
            .TeleportAt(44f, to: new Vector2(-14f, 0f))
            .MoveBotAt(44f, MeleeDpsA, new Vector2(-16f, 0f))
            .Seed(2)
            .ShouldKill(ActionId.ChainLightningSplash, CasterDps, MeleeDpsA);

    [Test]
    public void StayingAwayForLunarDynamoKills()
        => Negative<UcobP2NaelScenario>(CasterDps)
            .Overrides<UcobP2NaelStateOverrides>(o => o.Quotes[0] = 0)
            .TeleportAt(43.5f, to: new Vector2(0f, -5f))
            .ShouldKill(ActionId.LunarDynamo, CasterDps);

    [Test]
    public void StayingInForIronChariotKills()
        => Negative<UcobP2NaelScenario>(CasterDps)
            .Overrides<UcobP2NaelStateOverrides>(o => o.Quotes[0] = 1)
            .TeleportAt(47f, to: new Vector2(0f, 6f))
            .ShouldKill(ActionId.IronChariot, CasterDps);

    [Test]
    public void NaelGoesAfterTheMainTankAndThePartyGoesWithHer([Values(0, 1)] int strat)
    {
        Vector2 nael = default, tank = default;
        var party = new List<Vector2>();
        Negative<UcobP2NaelScenario>(MainTank, strat)
            .TeleportAt(26f, to: new Vector2(-9f, 1f))
            .At(36.8f, p =>
            {
                nael = NaelAt(p);
                tank = Flat(p.Member(MainTank)!.Position);
                party.AddRange(AllBut(MainTank).Select(r => Flat(p.Member(r)!.Position)));
            })
            .Play();
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(nael, tank), Is.LessThan(3.3f));
            Assert.That(party.Select(at => Vector2.Distance(at, nael)), Is.All.LessThan(6f));
        });
    }

    [Test]
    public void NaelStandsStillFromAQuoteUntilAfterItsLastMove()
    {
        Vector2 atTheQuote = default, afterTheMoves = default, later = default;
        Negative<UcobP2NaelScenario>(MainTank)
            .TeleportAt(UcobP2NaelScenario.Quotes[0] + 0.3f, to: new Vector2(-14f, 9f))
            .At(UcobP2NaelScenario.Quotes[0] + 0.1f, p => atTheQuote = NaelAt(p))
            .At(UcobP2NaelScenario.QuoteMoves[0][1] + 0.2f, p => afterTheMoves = NaelAt(p))
            .At(UcobP2NaelScenario.QuoteMoves[0][1] + UcobP2NaelScenario.NaelResumesAfterLastMove + 1f, p => later = NaelAt(p))
            .Overrides<UcobP2NaelStateOverrides>(o => o.Quotes[0] = 0)
            .Play();
        Assert.That(Vector2.Distance(afterTheMoves, atTheQuote), Is.LessThan(0.1f));
        Assert.That(Vector2.Distance(later, atTheQuote), Is.GreaterThan(2f));
    }

    // The raidplan holds her on marker D; Tuufless in the middle.
    [TestCase(0, 9f)]
    [TestCase(1, 0f)]
    public void TheMainTankBotKeepsHerWhereTheStratHoldsHer(int strat, float z)
    {
        for (var seed = 0; seed < 10; seed++)
        {
            var spots = new List<Vector2>();
            var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), strat, seed, new ScenarioRunOptions
            {
                StopAt = UcobP2NaelScenario.QuoteMoves[2][0] - 1f,
                Probe = p => { if (UcobP2NaelScenario.Quotes.Any(q => p.Crossed(q))) spots.Add(NaelAt(p)); },
            });
            Assert.That(run.Passed, run.ToString);
            Assert.That(spots.Select(at => Vector2.Distance(at, new Vector2(0f, z))), Is.All.LessThan(4f), $"seed {seed}");
        }
    }

    private static Vector2 NaelAt(ScenarioProbe p)
        => Flat(p.World.Children.OfType<SimEnemy>().First(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.NaelDeusDarnus).Position);

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    [Test]
    public void AnUncleansedDoomKills()
        => Negative<UcobP2NaelScenario>(CasterDps)
            .Overrides<UcobP2NaelStateOverrides>(o => o.DoomTargets = [[CasterDps, MeleeDpsA], [RegenHealer, ShieldHealer, MeleeDpsB], [OffTank, MainTank, PhysRangedDps]])
            .TeleportAt(50f, to: new Vector2(-10f, -5f))
            .ShouldKill(ActionId.Deathstorm, CasterDps);

    [Test]
    public void TheBotsClearWhenTheSameTwoTakeEveryFire()
        => Negative<UcobP2NaelScenario>(RegenHealer)
            .Overrides<UcobP2NaelStateOverrides>(o => o.FireTargets = [MainTank, MainTank, OffTank, OffTank])
            .ShouldKillNoOneElse();

    [Test]
    public void TheBotsClearEveryQuote([Values(0, 1)] int first, [Values(0, 1)] int second, [Values(0, 1)] int third)
        => Negative<UcobP2NaelScenario>(PhysRangedDps)
            .Overrides<UcobP2NaelStateOverrides>(o =>
            {
                o.Quotes[0] = first;
                o.Quotes[1] = second;
                o.Quotes[2] = third;
            })
            .ShouldKillNoOneElse();

    private static readonly int[][] EveryDragonLayout = Combinations(Enumerable.Range(0, 8).ToArray(), 5).ToArray();

    private static IEnumerable<int[]> Combinations(int[] from, int count)
        => count == 0 ? [[]] : from.SelectMany((first, i) => Combinations(from[(i + 1)..], count - 1).Select(rest => rest.Prepend(first).ToArray()));

    [Test]
    public void WithoutThePushTheBotsClearTheDivebombs([Range(0, 19)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, seed, new ScenarioRunOptions
        {
            Overrides = o => ((UcobP2NaelStateOverrides)o).Push = NaelPush.NoPush,
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void WithoutThePushTheBotsClearEveryDragonLayout([Range(0, 55)] int layout)
        => Negative<UcobP2NaelScenario>(PhysRangedDps)
            .Overrides<UcobP2NaelStateOverrides>(o =>
            {
                o.Push = NaelPush.NoPush;
                o.DragonSlots = EveryDragonLayout[layout];
                o.DivebombQuote = layout % 2;
            })
            .Seed(layout)
            .ShouldKillNoOneElse();

    [Test]
    public void EveryStratClearsEveryDragonLayoutHoweverItBaits([Values(0, 1)] int strat, [Values(DivebombBaits.FixedMarkers, DivebombBaits.ReadTheDragons)] DivebombBaits baits,
        [Range(0, 55)] int layout)
        => Negative<UcobP2NaelScenario>(PhysRangedDps, strat)
            .Overrides<UcobP2NaelStateOverrides>(o =>
            {
                o.Push = NaelPush.DivebombsOnly;
                o.DivebombBaits = baits;
                o.DragonSlots = EveryDragonLayout[layout];
                o.DivebombQuote = layout % 2;
            })
            .Seed(layout)
            .ShouldKillNoOneElse();

    [TestCase(0, DivebombBaits.StratsOwn, true)]
    [TestCase(0, DivebombBaits.ReadTheDragons, false)]
    [TestCase(1, DivebombBaits.StratsOwn, false)]
    [TestCase(1, DivebombBaits.FixedMarkers, true)]
    public void TheFirstRaidplanStratBaitsOnMarkersABAndCWhereThatIsSafe(int strat, DivebombBaits baits, bool onTheMarkers)
    {
        var markers = new[] { AetherWaymarks[0], AetherWaymarks[1], AetherWaymarks[2] }.Select(w => Bearing(w.Offset)).ToArray();
        var allThree = 0;
        for (var layout = 0; layout < EveryDragonLayout.Length; layout++)
        {
            var off = new List<float>();
            ScenarioRun.Execute(typeof(UcobP2NaelScenario), strat, layout, new ScenarioRunOptions
            {
                PlayerRole = PhysRangedDps,
                WriteArtifactsOnFailure = false,
                StopAt = UcobP2NaelScenario.DivebombLocks[2] + 0.1f,
                Overrides = o =>
                {
                    var overrides = (UcobP2NaelStateOverrides)o;
                    overrides.Push = NaelPush.DivebombsOnly;
                    overrides.DivebombBaits = baits;
                    overrides.DragonSlots = EveryDragonLayout[layout];
                    (overrides.DivebombPicks[0], overrides.DivebombPicks[1], overrides.DivebombPicks[2]) = (MeleeDpsA, MeleeDpsB, RegenHealer);
                },
                Probe = p =>
                {
                    PartyRole[] baiters = [MeleeDpsA, MeleeDpsB, RegenHealer];
                    for (var i = 0; i < baiters.Length; i++)
                        if (p.Crossed(UcobP2NaelScenario.DivebombLocks[i] - 0.05f))
                            off.Add(MathF.Abs(MathF.IEEERemainder(Bearing(p.Member(baiters[i])!.Position) - markers[i], 360f)));
                },
            });
            if (off.Count == 3 && off.All(o => o < 3f)) allThree++;
        }
        TestContext.Out.WriteLine($"all three on their markers in {allThree} of {EveryDragonLayout.Length} layouts");
        if (onTheMarkers) Assert.That(allThree, Is.GreaterThan(5));
        else Assert.That(allThree, Is.LessThan(5));
    }

    private static float Bearing(Vector3 at) => MathF.Atan2(at.X, -at.Z) * 180f / MathF.PI;

    [Test]
    public void DivebombsOnlyStartsBeforeRavensbeakWithNaelAndHerDragonsThere([Values(0, 1)] int strat)
    {
        float? starts = null;
        var dragons = 0;
        bool? naelTargetable = null;
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), strat, 3, new ScenarioRunOptions
        {
            Overrides = o => ((UcobP2NaelStateOverrides)o).Push = NaelPush.DivebombsOnly,
            Probe = p =>
            {
                starts ??= p.Time;
                if (!p.Crossed(UcobP2NaelScenario.RavensbeakCast - 0.5f)) return;
                var enemies = p.World.Children.OfType<SimEnemy>().Where(e => e.IsActive).ToList();
                dragons = enemies.Count(e => e.BNpcBaseId is >= BNpcBaseId.Firehorn and <= BNpcBaseId.FangOfLight);
                naelTargetable = enemies.FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.NaelDeusDarnus)?.Targetable;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(starts, Is.EqualTo(UcobP2NaelScenario.DivebombsStart).Within(0.1f));
        Assert.That(dragons, Is.EqualTo(5));
        Assert.That(naelTargetable, Is.True);
        var rows = ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows;
        Assert.That(rows.Any(r => r["id"] == ActionId.Heavensfall.ToString()), Is.False);
        Assert.That(rows.Count(r => r["kind"] == "ability" && r["id"] == ActionId.Ravensbeak.ToString()), Is.EqualTo(2));
    }

    [Test]
    public void WithoutThePushTheDragonsDiveAndNaelComesBackForTheTank()
    {
        int? dragonsAfter = null;
        bool? naelTargetableAfterLeaving = null, naelTargetableAfterDive = null;
        var dragonIds = new[] { BNpcBaseId.Firehorn, BNpcBaseId.Iceclaw, BNpcBaseId.Thunderwing, BNpcBaseId.TailOfDarkness, BNpcBaseId.FangOfLight };
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, 3, new ScenarioRunOptions
        {
            Overrides = o => ((UcobP2NaelStateOverrides)o).Push = NaelPush.NoPush,
            Probe = p =>
            {
                SimEnemy? Nael() => p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.NaelDeusDarnus);
                if (p.Crossed(UcobP2NaelScenario.NaelLeavesForTheDive + 1f)) naelTargetableAfterLeaving = Nael()?.Targetable;
                if (p.Crossed(UcobP2NaelScenario.DivebombQuoteSecondMove(UcobP2NaelState.DivebombQuoteChoices[0]) + 0.5f)) naelTargetableAfterDive = Nael()?.Targetable;
                if (p.Crossed(UcobP2NaelScenario.DivebombLocks[^1] + UcobP2NaelScenario.CauterizeCastSeconds + 3.5f))
                    dragonsAfter = p.World.Children.OfType<SimEnemy>().Count(e => e.IsActive && dragonIds.Contains(e.BNpcBaseId));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(naelTargetableAfterLeaving, Is.False);
            Assert.That(naelTargetableAfterDive, Is.True);
            Assert.That(dragonsAfter, Is.EqualTo(0));
        });
    }

    [Test]
    public void WithoutThePushTheLastRavensbeakLandsOnTheOffTankNaelKept()
    {
        bool? offTankVulnerable = null;
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, 3, new ScenarioRunOptions
        {
            Overrides = o => ((UcobP2NaelStateOverrides)o).Push = NaelPush.NoPush,
            Probe = p =>
            {
                if (p.Crossed(UcobP2NaelScenario.FinalRavensbeakCast + UcobP2NaelScenario.RavensbeakLands + 0.2f))
                    offTankVulnerable = p.World.Party.Get(OffTank)?.HasStatus(StatusId.PiercingResistanceDownII);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(offTankVulnerable, Is.True);
    }

    [Test]
    public void TheLastRavensbeakOnAVulnerableOffTankKills()
        => Negative<UcobP2NaelScenario>(OffTank)
            .Overrides<UcobP2NaelStateOverrides>(o => o.Push = NaelPush.NoPush)
            .At(UcobP2NaelScenario.FinalRavensbeakCast, p => p.World.Party.Get(OffTank)?.AddStatus(StatusId.PiercingResistanceDownII, 10f))
            .ShouldKill(ActionId.Ravensbeak, OffTank)
            .ShouldKillNoOneElse();

    // Dragons north, north-east, south, west and north-west: the first bait stands north-north-east.
    private static void NorthLayout(UcobP2NaelStateOverrides o)
    {
        o.Push = NaelPush.NoPush;
        o.DragonSlots = [0, 1, 4, 6, 7];
        o.DivebombPicks[0] = MeleeDpsA;
        o.DivebombPicks[1] = MeleeDpsB;
        o.DivebombPicks[2] = RegenHealer;
    }

    [Test]
    public void StandingInADragonsPathKills()
        => Negative<UcobP2NaelScenario>(CasterDps)
            .Overrides<UcobP2NaelStateOverrides>(NorthLayout)
            .TeleportAt(149.8f, to: new Vector2(2.6f, -22.5f))
            .ShouldKill(ActionId.CauterizeFirehorn, CasterDps);

    [Test]
    public void TheLastBaitStayingInTheDragonsPathDies()
        => Negative<UcobP2NaelScenario>(RegenHealer)
            .Overrides<UcobP2NaelStateOverrides>(o =>
            {
                NorthLayout(o);
                o.DivebombStackTarget = MeleeDpsA;
            })
            .FreezeAt(155.15f)
            .ShouldKill(ActionId.CauterizeTailOfDarkness, RegenHealer);

    [Test]
    public void StandingStillWhereAHypernovaLandsKills()
        => Negative<UcobP2NaelScenario>(MeleeDpsA)
            .Overrides<UcobP2NaelStateOverrides>(NorthLayout)
            .FreezeAt(142.9f)
            .ShouldKill(ActionId.Hypernova, MeleeDpsA);

    [Test]
    public void AHypernovaPuddleBurnsOnlyThreeSecondsAfterItLands()
    {
        bool? aliveBefore = null, aliveAfter = null;
        Negative<UcobP2NaelScenario>(MeleeDpsA)
            .Overrides<UcobP2NaelStateOverrides>(NorthLayout)
            .FreezeAt(142.9f)
            .At(UcobP2NaelScenario.Hypernovas[0] + 3f, p => aliveBefore = p.World.Party.Get(MeleeDpsA)?.IsAlive())
            .At(UcobP2NaelScenario.Hypernovas[0] + 3.4f, p => aliveAfter = p.World.Party.Get(MeleeDpsA)?.IsAlive())
            .ShouldKill(ActionId.Hypernova, MeleeDpsA);
        Assert.That(aliveBefore, Is.True);
        Assert.That(aliveAfter, Is.False);
    }

    [Test]
    public void EachHypernovaLandsOnTheFirstTwoDivebombTargetsInTurn()
    {
        var marked = new Vector2?[UcobP2NaelScenario.Hypernovas.Length];
        var puddles = new List<Vector2>();
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, 4, new ScenarioRunOptions
        {
            Overrides = o => NorthLayout((UcobP2NaelStateOverrides)o),
            Probe = p =>
            {
                for (var i = 0; i < marked.Length; i++)
                {
                    if (p.Crossed(UcobP2NaelScenario.Hypernovas[i]) && p.World.Party.Get(i < 2 ? MeleeDpsA : MeleeDpsB) is { } bait)
                        marked[i] = new Vector2(bait.Position.X, bait.Position.Z);
                    if (p.Crossed(UcobP2NaelScenario.Hypernovas[i] + UcobP2NaelScenario.HypernovaPuddleAppears + 0.05f))
                        puddles.Add(p.World.Children.OfType<SimEventObject>()
                            .Where(e => e.EObjRowId == EObjId.HypernovaPuddle)
                            .Select(e => new Vector2(e.Position.X, e.Position.Z)).Last());
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(puddles, Has.Count.EqualTo(marked.Length));
        for (var i = 0; i < marked.Length; i++)
            Assert.That(Vector2.Distance(puddles[i], marked[i]!.Value), Is.LessThan(1f), $"Hypernova {i + 1}");
    }

    [Test]
    public void EitherTankCanBaitADivebomb([Values(MainTank, OffTank)] PartyRole tank, [Range(0, 2)] int dive, [Values(0, 1)] int quote)
        => Negative<UcobP2NaelScenario>(PhysRangedDps)
            .Overrides<UcobP2NaelStateOverrides>(o =>
            {
                o.Push = NaelPush.NoPush;
                o.DivebombPicks[dive] = tank;
                o.DivebombQuote = quote;
            })
            .Seed(dive * 2 + quote + (int)tank * 6)
            .ShouldKillNoOneElse();

    // It then has to be away from the party for her dive and out of that divebomb's path after it.
    [Test]
    public void TheOffTankCanBaitTheLastDivebombJustBeforeNaelDivesOnIt([Range(0, 55)] int layout)
        => Negative<UcobP2NaelScenario>(PhysRangedDps)
            .Overrides<UcobP2NaelStateOverrides>(o =>
            {
                o.Push = NaelPush.DivebombsOnly;
                o.DragonSlots = EveryDragonLayout[layout];
                o.DivebombPicks[2] = OffTank;
                o.DivebombQuote = 0;
            })
            .Seed(layout)
            .ShouldKillNoOneElse();

    // The stack comes out to meet the last bait, so everyone has to leave its dragons' path after the beam.
    [Test]
    public void TheStackOnTheLastBaitClears([Range(0, 55)] int layout, [Values] DivebombBaits baits)
        => Negative<UcobP2NaelScenario>(PhysRangedDps)
            .Overrides<UcobP2NaelStateOverrides>(o =>
            {
                o.Push = NaelPush.DivebombsOnly;
                o.DivebombBaits = baits;
                o.DragonSlots = EveryDragonLayout[layout];
                o.DivebombPicks[2] = ShieldHealer;
                o.DivebombStackTarget = ShieldHealer;
                o.DivebombQuote = 1;
            })
            .Seed(layout)
            .ShouldKillNoOneElse();

    [Test]
    public void StandingNearTheOffTankForNaelsDiveKills()
        => Negative<UcobP2NaelScenario>(OffTank)
            .Overrides<UcobP2NaelStateOverrides>(o =>
            {
                NorthLayout(o);
                o.DivebombQuote = 1;
            })
            .TeleportAt(154.1f, to: Vector2.Zero)
            .ShouldKill(ActionId.DalamudDive, AllBut(MainTank, OffTank, RegenHealer));

    // Heavensfall's knockback rides in its ActionEffect: the player's own client only slides from that entry.
    [Test]
    public void HeavensfallCarriesTheKnockbackForEveryone()
    {
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, 1, new ScenarioRunOptions { StopAt = UcobP2NaelScenario.Heavensfall + 1f });
        Assert.That(run.Passed, run.ToString);
        var rows = ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows
            .Where(r => r["kind"] == "ability" && r["id"] == ActionId.Heavensfall.ToString()).ToList();
        Assert.That(rows, Has.Count.EqualTo(1));
        Assert.That(rows[0]["knockback"], Is.EqualTo(HeavensfallKnockback.ToString()));
        Assert.That(rows[0]["targets"].Split(' '), Has.Length.EqualTo(8));
    }

    // Both sets of Thermionic Burst show all eight slices (the relay report's seed showed one on the second).
    [Test]
    public void BothThermionicBurstSetsCastEightSlices([Values(1, 1142358212)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, seed, new ScenarioRunOptions { StopAt = UcobP2NaelScenario.DalamudDive });
        Assert.That(run.Passed, run.ToString);
        var rows = ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows.Where(r => r["id"] == ActionId.ThermionicBurst.ToString()).ToList();
        Assert.Multiple(() =>
        {
            foreach (var at in UcobP2NaelScenario.ThermionicBurstCasts)
            {
                bool InSet(Dictionary<string, string> r) => float.Parse(r["t"], System.Globalization.CultureInfo.InvariantCulture) is var t && t >= at - 0.1f && t < at + 4f;
                Assert.That(rows.Where(r => r["kind"] == "cast" && InSet(r)).Select(r => r["rot"]).Distinct().Count(), Is.EqualTo(8), $"casts at {at}");
                Assert.That(rows.Where(r => r["kind"] == "ability" && InSet(r)).Select(r => r["rot"]).Distinct().Count(), Is.EqualTo(8), $"hits at {at}");
            }
        });
    }
}
