using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Ucob;
using AsuMech.Scenarios.Ucob.P1Twintania;
using AsuMech.Scenarios.Ucob.P3Blackfire;
using AsuMech.Scenarios.Ucob.P3Fellruin;
using AsuMech.Scenarios.Ucob.P3GrandOctet;
using AsuMech.Scenarios.Ucob.P3Heavensfall;
using AsuMech.Scenarios.Ucob.P3Quickmarch;
using AsuMech.Scenarios.Ucob.P3SeventhUmbralEra;
using AsuMech.Scenarios.Ucob.P3Tenstrike;
using AsuMech.Scenarios.Ucob.P5Exaflares;
using AsuMech.Scenarios.Ucob.P5PhoenixTransition;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Ucob.UcobConstants;
using static AsuMech.Tests.NegativeRun;
using static AsuMech.Tests.UcobKr;

namespace AsuMech.Tests;

// The Korean strat in P1, P3 and across the fight; Nael, the adds and Golden Bahamut have their own files.
public class UcobKrStratTests
{
    private static readonly Vector2 NorthwestNeurolink = UcobMarkers.Korean.Place(Geometry.Neurolinks[0]);
    private static readonly Vector2 NortheastNeurolink = UcobMarkers.Korean.Place(Geometry.Neurolinks[1]);
    private static readonly Vector2 SouthNeurolink = UcobMarkers.Korean.Place(Geometry.Neurolinks[2]);

    [Test]
    public void ItIsTheLastStratOfEveryScenarioThatHasOne()
    {
        var scenarios = ScenarioCatalog.Create().Scenarios.Where(s => s.GetType().Namespace!.Contains(".Ucob.") && s.AiStrats.Count > 0).ToList();
        Assert.That(scenarios, Has.Count.EqualTo(12));
        Assert.Multiple(() =>
        {
            foreach (var scenario in scenarios)
            {
                Assert.That(scenario.AiStrats[^1].Name, Does.StartWith("KR"), scenario.Name);
                if (scenario is not UcobP5ExaflaresScenario)
                    Assert.That(UcobMarkers.Of(scenario.AiStrats, scenario.AiStrats.Count - 1), Is.SameAs(UcobMarkers.Korean), scenario.Name);
            }
        });
    }

    [Test]
    public void TheKoreanPresetIsLastWithLettersOnTheCardinalsAndFourOnTheSouthNeurolink()
    {
        var preset = new UcobP1TwintaniaScenario().Phase.Zone.WaymarkPresets[^1];
        Assert.That(preset.Name, Is.EqualTo("KR"));
        Vector2 Of(WaymarkSlot slot) => UcobMarkers.Korean.Of(slot);
        Assert.Multiple(() =>
        {
            Assert.That(new[] { WaymarkSlot.D, WaymarkSlot.A, WaymarkSlot.B, WaymarkSlot.C }.Select(s => Bearing(Of(s))), Is.EqualTo(new[] { 0f, 90f, 180f, 270f }).Within(0.1f));
            Assert.That(Of(WaymarkSlot.Three), Is.EqualTo(Vector2.Zero));
            Assert.That(Vector2.Distance(Of(WaymarkSlot.One), NorthwestNeurolink), Is.LessThan(2.1f));
            Assert.That(Vector2.Distance(Of(WaymarkSlot.Two), NortheastNeurolink), Is.LessThan(2.1f));
            Assert.That(Vector2.Distance(Of(WaymarkSlot.Four), SouthNeurolink), Is.LessThan(2.1f));
        });
    }

    [Test]
    public void ItClearsEachPhasePlayedWhole([Values(1, 2)] int seed)
    {
        var p3 = ScenarioRun.Execute(typeof(UcobP3GrandOctetScenario), Index<UcobP3GrandOctetScenario>(), seed, new ScenarioRunOptions { WholePhase = true });
        Assert.That(p3.Passed, p3.ToString());
        var p5 = ScenarioRun.Execute(typeof(UcobP5PhoenixTransitionScenario), 0, seed, new ScenarioRunOptions { WholePhase = true });
        Assert.That(p5.Passed, p5.ToString());
    }

    // ---- P1 ----

    private static readonly PartyRole[][] NoRangedInTheFirstSets = [[MeleeDpsA], [MeleeDpsB], [MeleeDpsA, MeleeDpsB], [MeleeDpsA, MeleeDpsB], [MeleeDpsA, MeleeDpsB]];

    private static NegativeRun<UcobP1TwintaniaScenario> Twintania(PartyRole player, PartyRole[][] hatches, PartyRole liquidHell = RegenHealer)
        => Negative<UcobP1TwintaniaScenario>(player, Index<UcobP1TwintaniaScenario>())
            .Overrides<UcobP1TwintaniaStateOverrides>(o =>
            {
                o.HatchTargets = hatches;
                o.LiquidHellTarget = liquidHell;
            });

    [Test]
    public void TheSecondCampsBaitsRunCounterClockwiseFromTenOClockPastTheSouth()
    {
        var bearings = new List<float>();
        var run = Twintania(MainTank, NoRangedInTheFirstSets);
        foreach (var drop in UcobP1TwintaniaScenario.LiquidHellDrops.Take(2).SelectMany(d => d))
            run = run.At(drop - 0.02f, p => bearings.Add(Bearing(At(p, PhysRangedDps))));
        run.ShouldKillNoOneElse();
        Assert.That(bearings, Has.Count.EqualTo(10).And.Ordered.Descending);
        Assert.That(bearings[0], Is.EqualTo(300f).Within(6f));
        Assert.That(bearings[^1], Is.EqualTo(183f).Within(6f));
    }

    [Test]
    public void TheCasterBaitsWhenThePhysicalRangedHasTheHatch()
        => Twintania(MainTank, [[PhysRangedDps], [MeleeDpsB], [MeleeDpsA, MeleeDpsB], [MeleeDpsA, MeleeDpsB], [MeleeDpsA, MeleeDpsB]])
            .At(UcobP1TwintaniaScenario.LiquidHellDrops[1][0], p => Assert.That(At(p, CasterDps).Length(), Is.GreaterThan(17f)))
            .ShouldKillNoOneElse();

    [TestCase(MeleeDpsA, MeleeDpsB, MeleeDpsB, MeleeDpsA)]
    [TestCase(MeleeDpsA, CasterDps, CasterDps, MeleeDpsA)]
    [TestCase(MeleeDpsB, PhysRangedDps, MeleeDpsB, PhysRangedDps)]
    public void EachMeleeKeepsTheirOwnNeurolink(PartyRole first, PartyRole second, PartyRole northwest, PartyRole northeast)
        => Twintania(MainTank, [[MeleeDpsA], [MeleeDpsB], [first, second], [first, second], [first, second]])
            .At(93.5f, p =>
            {
                Assert.That(Vector2.Distance(At(p, northwest), NorthwestNeurolink), Is.LessThan(Geometry.NeurolinkRadius), $"{northwest}");
                Assert.That(Vector2.Distance(At(p, northeast), NortheastNeurolink), Is.LessThan(Geometry.NeurolinkRadius), $"{northeast}");
            })
            .ShouldKillNoOneElse();

    [Test]
    public void TheFreeTankTakesTheLiquidHellTargetsPlaceInTheSecondFireball()
        => Twintania(PhysRangedDps, NoRangedInTheFirstSets, liquidHell: RegenHealer)
            .At(UcobP1TwintaniaScenario.FireballHits[1] - 0.1f, p => Assert.That(Vector2.Distance(At(p, OffTank), At(p, CasterDps)), Is.LessThan(UcobP1TwintaniaState.FireballRadius)))
            .ShouldKillNoOneElse();

    [Test]
    public void ABaiterWhoStopsRunningBurns()
        => Twintania(PhysRangedDps, NoRangedInTheFirstSets)
            .FreezeAt(UcobP1TwintaniaScenario.LiquidHellDrops[0][0] + 0.1f)
            .ShouldKill(ActionId.LiquidHell, PhysRangedDps);

    // ---- Seventh Umbral Era ----

    [Test]
    public void EveryoneStacksOnMarkerFourForTheKnockback()
    {
        var at = UcobKr.At<UcobP3SeventhUmbralEraScenario>(1, UcobP3SeventhUmbralEraScenario.SeventhUmbralEra - 0.1f);
        Assert.That(at.Values.Select(spot => Vector2.Distance(spot, UcobMarkers.Korean.Of(WaymarkSlot.Four))), Is.All.LessThan(1.5f));
    }

    // ---- Quickmarch ----

    private static readonly Action<object> QuickmarchFromTheNorth = o =>
    {
        var overrides = (UcobP3QuickmarchStateOverrides)o;
        overrides.DiveFrom = Direction.N;
        overrides.EarthShakerDps = PhysRangedDps;
    };

    [Test]
    public void SupportsLineUpLeftOfTheDivesAndDamageDealersRight()
    {
        var at = UcobKr.At<UcobP3QuickmarchScenario>(1, UcobP3QuickmarchScenario.DivesResolve - 0.1f, QuickmarchFromTheNorth);
        PartyRole[] supports = [RegenHealer, MainTank, OffTank, ShieldHealer];
        PartyRole[] damageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        Assert.Multiple(() =>
        {
            Assert.That(supports.Select(r => at[r].X), Is.All.LessThan(-15f));
            Assert.That(damageDealers.Select(r => at[r].X), Is.All.GreaterThan(15f));
            Assert.That(supports.Select(r => at[r].Y), Is.Ordered.Ascending);
            Assert.That(damageDealers.Select(r => at[r].Y), Is.Ordered.Ascending);
        });
    }

    [Test]
    public void EarthShakersGoToTenSevenAndTwoAndTheMarkedDamageDealersStackAtFour()
    {
        var at = UcobKr.At<UcobP3QuickmarchScenario>(1, UcobP3QuickmarchScenario.EarthShakers - 0.1f, QuickmarchFromTheNorth);
        Assert.Multiple(() =>
        {
            Assert.That(AngleBetween(Bearing(at[RegenHealer]), 315f), Is.LessThan(8f));
            Assert.That(AngleBetween(Bearing(at[ShieldHealer]), 210f), Is.LessThan(8f));
            Assert.That(AngleBetween(Bearing(at[PhysRangedDps]), 42f), Is.LessThan(8f));
            foreach (var marked in new[] { MeleeDpsA, MeleeDpsB, CasterDps }) Assert.That(AngleBetween(Bearing(at[marked]), 116f), Is.LessThan(15f), $"{marked}");
            Assert.That(new[] { MainTank, OffTank }.Select(r => at[r].Length()), Is.All.LessThan(7f), "the tanks hold the tethers");
        });
    }

    [Test]
    public void AnEarthShakerTakenToAHealersSpotKills()
        => Negative<UcobP3QuickmarchScenario>(PhysRangedDps, Index<UcobP3QuickmarchScenario>())
            .Overrides<UcobP3QuickmarchStateOverrides>(o => QuickmarchFromTheNorth(o))
            .TeleportAt(UcobP3QuickmarchScenario.EarthShakers - 0.2f, to: new(-10f, -10f))
            .ShouldKillSomeone(ActionId.EarthShakerCone);

    // ---- Blackfire ----

    [Test]
    public void ItPlaysBlackfireAsTheElementalStratDoes([Values(1, 2, 3)] int seed)
    {
        const int elemental = 1;
        float[] times = [15f, 21f, 25f];
        var own = BotSpots.At<UcobP3BlackfireScenario>(seed, times, Index<UcobP3BlackfireScenario>());
        var other = BotSpots.At<UcobP3BlackfireScenario>(seed, times, elemental);
        foreach (var time in times)
            foreach (var role in PerRole.All)
                Assert.That(Vector2.Distance(own[time][role], other[time][role]), Is.LessThan(0.01f), $"{role} at {time}");
    }

    // ---- Fellruin ----

    [Test]
    public void TheMainTankTakesTwintaniasNeurolinkAndTheOffTankBahamuts([Range(0, 2)] int slot, [Values] bool naelClockwise, [Values(0, 1)] int quote)
    {
        Action<object> overrides = o =>
        {
            var fellruin = (UcobP3FellruinStateOverrides)o;
            fellruin.BahamutSlot = slot;
            fellruin.NaelClockwiseOfBahamut = naelClockwise;
            fellruin.Quote = quote;
        };
        var rolls = new UcobP3FellruinStateOverrides();
        overrides(rolls);
        var state = new UcobP3FellruinState(new Rng(0), rolls);
        var at = UcobKr.At<UcobP3FellruinScenario>(1, UcobP3FellruinScenario.AethericProfusionResolves - 0.1f, overrides);
        Vector2 Under(float bearing) => UcobP3FellruinState.NeurolinkNearest(bearing, UcobMarkers.Korean);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(at[MainTank], Under(state.TwintaniaBearing)), Is.LessThan(Geometry.NeurolinkRadius), "MT");
            Assert.That(Vector2.Distance(at[OffTank], Under(state.BahamutBearing)), Is.LessThan(Geometry.NeurolinkRadius), "ST");
            foreach (var role in PerRole.All.Where(r => !r.IsTank()))
                Assert.That(Vector2.Distance(at[role], Under(state.NaelBearing)), Is.LessThan(Geometry.NeurolinkRadius), $"{role}");
        });
    }

    [Test]
    public void AfterDynamoTheTanksSkipTheRavenSpreadAndGoStraightToTheirNeurolinks([Range(0, 2)] int slot)
    {
        var dynamoFirst = Array.FindIndex(UcobP3FellruinState.QuoteChoices, q => q.First == NaelMove.LunarDynamo && q.Second != NaelMove.LunarDynamo);
        Action<object> overrides = o =>
        {
            ((UcobP3FellruinStateOverrides)o).BahamutSlot = slot;
            ((UcobP3FellruinStateOverrides)o).NaelClockwiseOfBahamut = true;
            ((UcobP3FellruinStateOverrides)o).Quote = dynamoFirst;
        };
        var rolls = new UcobP3FellruinStateOverrides();
        overrides(rolls);
        var state = new UcobP3FellruinState(new Rng(0), rolls);
        var at = UcobKr.At<UcobP3FellruinScenario>(1, UcobP3FellruinScenario.QuoteMoves[1] - 0.05f, overrides);
        Assert.That(Vector2.Distance(at[OffTank], UcobP3FellruinState.NeurolinkNearest(state.BahamutBearing, UcobMarkers.Korean)), Is.LessThan(Geometry.NeurolinkRadius));
        Assert.That(Vector2.Distance(at[MainTank], UcobP3FellruinState.NeurolinkNearest(state.TwintaniaBearing, UcobMarkers.Korean)), Is.LessThan(Geometry.NeurolinkRadius));
    }

    [Test]
    public void ATankOffTheirNeurolinkDiesToAethericProfusion()
        => Negative<UcobP3FellruinScenario>(OffTank, Index<UcobP3FellruinScenario>())
            .TeleportAt(UcobP3FellruinScenario.AethericProfusionResolves - 0.4f, to: Vector2.Zero)
            .ShouldKill(ActionId.AethericProfusion, OffTank)
            .ShouldKillNoOneElse();

    // ---- Heavensfall ----

    private static void NaelNorthTowersEveryOtherSlot(UcobP3HeavensfallStateOverrides o)
    {
        o.NaelStep = 0;
        o.Formation = HeavensfallFormation.NaelBetween;
        o.TowerSlots = [0, 2, 4, 6, 8, 10, 12, 14];
    }

    [Test]
    public void DamageDealersTakeTheTowersClockwiseFromNaelAndSupportsCounterClockwise()
    {
        var expected = new Dictionary<PartyRole, float>
        {
            [MeleeDpsA] = 0f, [MeleeDpsB] = 45f, [PhysRangedDps] = 90f, [CasterDps] = 135f,
            [MainTank] = 315f, [OffTank] = 270f, [RegenHealer] = 225f, [ShieldHealer] = 180f,
        };
        var at = UcobKr.At<UcobP3HeavensfallScenario>(1, UcobP3HeavensfallScenario.TowersResolve - 0.3f, o => NaelNorthTowersEveryOtherSlot((UcobP3HeavensfallStateOverrides)o));
        Assert.Multiple(() =>
        {
            foreach (var (role, bearing) in expected) Assert.That(AngleBetween(Bearing(at[role]), bearing), Is.LessThan(10f), $"{role}");
        });
    }

    [Test]
    public void ATowerLeftToNobodyKills()
        => Negative<UcobP3HeavensfallScenario>(MeleeDpsA, Index<UcobP3HeavensfallScenario>())
            .Overrides<UcobP3HeavensfallStateOverrides>(NaelNorthTowersEveryOtherSlot)
            .TeleportAt(UcobP3HeavensfallScenario.TowersResolve - 0.3f, to: Vector2.Zero)
            .ShouldKill(ActionId.MegaflareStrike, AllBut());

    // ---- Tenstrike ----

    private static readonly Vector2[] TenstrikeNeurolinks = [NorthwestNeurolink, NortheastNeurolink, SouthNeurolink];

    private static Dictionary<PartyRole, Vector2> Tenstrike(float time, PartyRole[] hatches)
        => UcobKr.At<UcobP3TenstrikeScenario>(1, time, o =>
        {
            ((UcobP3TenstrikeStateOverrides)o).HatchTargets = hatches;
            ((UcobP3TenstrikeStateOverrides)o).FirstEarthShakers = [MainTank, RegenHealer, MeleeDpsA, MeleeDpsB];
        });

    [Test]
    public void TheVRunsDownFromMarkerOneAndMarkerTwo()
    {
        var at = Tenstrike(UcobP3TenstrikeScenario.GenerateCasts[0] - 0.2f, [RegenHealer, MeleeDpsB, CasterDps]);
        PartyRole[] west = [CasterDps, ShieldHealer, MeleeDpsB, OffTank];
        PartyRole[] east = [PhysRangedDps, RegenHealer, MeleeDpsA, MainTank];
        Assert.Multiple(() =>
        {
            Assert.That(west.Select(r => at[r].X), Is.Ordered.Ascending);
            Assert.That(west.Select(r => at[r].X), Is.All.LessThan(-2f));
            Assert.That(west.Select(r => at[r].Y), Is.Ordered.Ascending);
            Assert.That(east.Select(r => at[r].X), Is.Ordered.Descending);
            Assert.That(east.Select(r => at[r].X), Is.All.GreaterThan(2f));
            Assert.That(east.Select(r => at[r].Y), Is.Ordered.Ascending);
        });
    }

    // Northwest, northeast, south: who is marked, who takes the first Hatch there, who covers the second.
    private static IEnumerable<TestCaseData> Rolls()
    {
        yield return new TestCaseData(new[] { ShieldHealer, PhysRangedDps, MeleeDpsA }, new[] { ShieldHealer, PhysRangedDps, MeleeDpsA }, new[] { CasterDps, RegenHealer, MainTank });
        yield return new TestCaseData(new[] { CasterDps, MeleeDpsB, RegenHealer }, new[] { CasterDps, RegenHealer, MeleeDpsB }, new[] { ShieldHealer, PhysRangedDps, OffTank });
        yield return new TestCaseData(new[] { PhysRangedDps, RegenHealer, MeleeDpsA }, new[] { RegenHealer, PhysRangedDps, MeleeDpsA }, new[] { CasterDps, MainTank, OffTank });
        yield return new TestCaseData(new[] { CasterDps, ShieldHealer, MeleeDpsB }, new[] { CasterDps, ShieldHealer, MeleeDpsB }, new[] { OffTank, PhysRangedDps, MainTank });
    }

    [TestCaseSource(nameof(Rolls))]
    public void EachArmSharesOutTheHatchesAndCoversItsOwn(PartyRole[] marked, PartyRole[] takers, PartyRole[] covers)
    {
        var first = Tenstrike(UcobP3TenstrikeScenario.GenerateCasts[1] - 0.2f, marked);
        var second = Tenstrike(UcobP3TenstrikeScenario.GenerateCasts[1] + 5f, marked);
        Assert.Multiple(() =>
        {
            for (var i = 0; i < TenstrikeNeurolinks.Length; i++)
            {
                Assert.That(Vector2.Distance(first[takers[i]], TenstrikeNeurolinks[i]), Is.LessThan(Geometry.NeurolinkRadius), $"{takers[i]} takes {i}");
                Assert.That(Vector2.Distance(second[covers[i]], TenstrikeNeurolinks[i]), Is.LessThan(Geometry.NeurolinkRadius), $"{covers[i]} covers {i}");
            }
        });
    }

    [Test]
    public void TheFirstEarthShakersGoNorthAndTheSecondSouth()
    {
        PartyRole[] marked = [RegenHealer, MeleeDpsB, CasterDps];
        PartyRole[] first = [MainTank, RegenHealer, MeleeDpsA, MeleeDpsB];
        var north = Tenstrike(UcobP3TenstrikeScenario.EarthShakers[0] - 0.1f, marked);
        var south = Tenstrike(UcobP3TenstrikeScenario.EarthShakers[1] - 0.1f, marked);
        Assert.Multiple(() =>
        {
            foreach (var role in first) Assert.That(AngleBetween(Bearing(north[role]), 0f), Is.LessThan(110f), $"{role} first");
            foreach (var role in PerRole.All.Except(first))
            {
                Assert.That(Vector2.Distance(north[role], SouthNeurolink), Is.LessThan(Geometry.NeurolinkRadius), $"{role} waits on 4");
                Assert.That(AngleBetween(Bearing(south[role]), 180f), Is.LessThan(110f), $"{role} second");
            }
            foreach (var role in first) Assert.That(Vector2.Distance(south[role], new Vector2(0f, -7f)), Is.LessThan(1.5f), $"{role} waits between 1 and 2");
        });
    }

    [Test]
    public void ACoverWhoStaysOutLeavesTheSecondHatchToItsTarget()
        => Negative<UcobP3TenstrikeScenario>(MainTank, Index<UcobP3TenstrikeScenario>())
            .Overrides<UcobP3TenstrikeStateOverrides>(o => o.HatchTargets = [ShieldHealer, PhysRangedDps, MeleeDpsA])
            .FreezeAt(UcobP3TenstrikeScenario.GenerateCasts[1])
            .ShouldKill(ActionId.DeepHatch, AllBut());

    [Test]
    public void ASecondEarthShakerTakenThroughThoseWaitingKills()
        => Negative<UcobP3TenstrikeScenario>(OffTank, Index<UcobP3TenstrikeScenario>())
            .Overrides<UcobP3TenstrikeStateOverrides>(o =>
            {
                o.HatchTargets = [RegenHealer, MeleeDpsB, CasterDps];
                o.FirstEarthShakers = [MainTank, RegenHealer, MeleeDpsA, MeleeDpsB];
            })
            .TeleportAt(UcobP3TenstrikeScenario.EarthShakers[1] - 0.2f, to: new(0f, -12f))
            .ShouldKill(ActionId.EarthShakerCone, MainTank, RegenHealer, MeleeDpsA, MeleeDpsB);

    // ---- Grand Octet ----

    [Test]
    public void TheVersionWithoutTheLimitBreakComesFirst()
    {
        var names = new UcobP3GrandOctetScenario().AiStrats.Select(s => s.Name).TakeLast(2);
        Assert.That(names, Is.EqualTo(new[] { "KR", "KR (tank LB3)" }));
    }

    [TestCase("KR", false)]
    [TestCase("KR (tank LB3)", true)]
    public void OnlyTheLimitBreakVersionTakesTheStacksUnderOne(string name, bool expected)
    {
        var under = !expected;
        Negative<UcobP3GrandOctetScenario>(PhysRangedDps, Index<UcobP3GrandOctetScenario>(name))
            .WithMitigationChecks()
            .At(UcobP3GrandOctetScenario.Stacks - 0.1f, p => under = IsUnderTankLimitBreak(p, ShieldHealer))
            .ShouldKillNoOneElse();
        Assert.That(under, Is.EqualTo(expected));
    }

    [Test]
    public void TakingAStackAloneWithoutTheLimitBreakKills()
        => Negative<UcobP3GrandOctetScenario>(MainTank, Index<UcobP3GrandOctetScenario>())
            .Overrides<UcobP3GrandOctetStateOverrides>(o =>
            {
                o.Slots = [2, 7, 4, 1, 0, 6, 5, 3];
                o.StackTargets = [MainTank, OffTank, RegenHealer, ShieldHealer];
                o.TwintaniaTarget = MeleeDpsA;
            })
            .TeleportAt(44f, to: new(4f, -4f))
            .ShouldKill(ActionId.MegaflareStack, MainTank);
}
