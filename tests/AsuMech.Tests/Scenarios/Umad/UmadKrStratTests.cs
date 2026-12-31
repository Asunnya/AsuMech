using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Umad;
using AsuMech.Scenarios.Umad.P1Opening;
using AsuMech.Scenarios.Umad.P1TeleTrouncing;
using AsuMech.Scenarios.Umad.P2Forsaken;
using AsuMech.Scenarios.Umad.P2Trines;
using AsuMech.Scenarios.Umad.P3BlackHole;
using AsuMech.Scenarios.Umad.P3DecisiveBattle;
using AsuMech.Scenarios.Umad.P3LimitCut;
using AsuMech.Scenarios.Umad.P5Exaflares;
using AsuMech.Scenarios.Umad.P5Flood;
using NUnit.Framework;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Umad.UmadConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class UmadKrStratTests
{
    private static IEnumerable<IScenario> UmadScenarios()
        => ScenarioCatalog.Create().Scenarios.Where(s => s.GetType().Namespace!.Contains(".Umad") && s.AiStrats.Count > 0);

    // Saved picks are indexes, so a new strat may only come after the others.
    [Test]
    public void EveryPartListsItLast()
    {
        Assert.That(UmadScenarios().Count(), Is.EqualTo(14));
        foreach (var scenario in UmadScenarios())
        {
            Assert.That(UmadKr.Index(scenario), Is.EqualTo(scenario.AiStrats.Count - 1), scenario.GetType().Name);
            Assert.That(scenario.AiStrats[^1].Group, Is.EqualTo("KR"), scenario.GetType().Name);
        }
    }

    [Test]
    public void ItsMarkersPutLettersOutsideAndNumbersOnTheDiagonals()
    {
        var presets = new UmadZone().WaymarkPresets;
        var kr = presets.Single(p => p.Name == "KR");
        Assert.That(presets[^1], Is.SameAs(kr));
        var at = kr.Markers.ToDictionary(w => w.Slot.ToString(), w => UmadKr.Flat(w.Offset));
        Assert.Multiple(() =>
        {
            Assert.That(at["A"], Is.EqualTo(new Vector2(0f, -13.2f)));
            Assert.That(at["C"], Is.EqualTo(new Vector2(0f, 13.2f)));
            Assert.That(at["One"], Is.EqualTo(new Vector2(-9.4f, -9.4f)));
            Assert.That(at["Three"], Is.EqualTo(new Vector2(9.4f, 9.4f)));
        });
    }

    [Test]
    public void ItClearsEveryPhasePlayedWhole([Values(1, 2)] int seed)
    {
        Clears<UmadP1OpeningScenario>();
        Clears<UmadP2ForsakenScenario>();
        Clears<UmadP3DecisiveBattleScenario>();
        Clears<UmadP5FloodScenario>();

        void Clears<T>() where T : IScenario, new()
        {
            var run = ScenarioRun.Execute(typeof(T), UmadKr.Index<T>(), seed, new ScenarioRunOptions { WholePhase = true });
            Assert.That(run.Passed, run.ToString());
        }
    }

    // ---- P1 ----

    [Test]
    public void TheLaserLineRunsThroughTheMiddleOfTheArena([Values(1, 2, 3)] int seed)
    {
        var at = UmadKr.At<UmadP1OpeningScenario>(seed, UmadP1OpeningScenario.LaserAt - 0.1f);
        foreach (var role in PerRole.All) Assert.That(MathF.Abs(at[role].Y), Is.LessThan(1f), $"{role} at {at[role]}");
    }

    [Test]
    public void ConfettiThreeIsTakenSupportsNorthAndDpsSouthWithTheHoldersOutside([Values(1, 2, 3, 4)] int seed)
    {
        const float before = 22.6f;
        var run = UmadKr.Watch<UmadP1TeleTrouncingScenario>(seed, [before], (p, scenario, _) => Assert.Multiple(() =>
        {
            var state = scenario.LastState!;
            foreach (var role in PerRole.All)
            {
                var at = UmadKr.Flat(p.Member(role)!.Position);
                var outward = role == state.ConfettiStackDps || role == state.ConfettiStackSupport ? 9.1f : 6.6f;
                Assert.That(at.Y, Is.EqualTo(role.IsDps() ? outward : -outward).Within(0.4f), role.ToString());
                Assert.That(at.X, Is.EqualTo(0f).Within(0.4f), role.ToString());
            }
        }));
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void TheLastMysteryMagicSplitsSupportsWestAndDpsEast([Range(1, 12)] int seed, [Values] bool stack)
    {
        var at = UmadKr.At<UmadP1TeleTrouncingScenario>(seed, 41.2f, o => ((UmadP1TeleTrouncingStateOverrides)o).FireIsStack = stack);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
                Assert.That(at[role].X * (role.IsDps() ? 1f : -1f), Is.GreaterThan(2f), $"{role} at {at[role]}");
            if (stack) return;
            foreach (var role in PerRole.All)
                foreach (var other in PerRole.All.Where(o => o > role))
                    Assert.That(Vector2.Distance(at[role], at[other]), Is.GreaterThan(5f), $"{role} and {other}");
        });
    }

    [Test]
    public void TheFixedVersionStacksDpsInTheMiddleAndSupportsSouth([Range(1, 8)] int seed)
    {
        var at = UmadKr.At<UmadP1TeleTrouncingScenario>(seed, 41.2f, o =>
        {
            var tele = (UmadP1TeleTrouncingStateOverrides)o;
            tele.FireIsStack = true;
            tele.LastMysteryMagic = KrLastMysteryMagic.FixedSpots;
        });
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                Assert.That(MathF.Abs(at[role].X), Is.LessThan(1f), $"{role} at {at[role]}");
                Assert.That(at[role].Y, role.IsDps() ? Is.InRange(-7f, 7f) : Is.InRange(6f, 19.5f), $"{role} at {at[role]}");
            }
            Assert.That(at[MainTank].Y - at[MeleeDpsA].Y, Is.GreaterThan(6f));
        });
    }

    [Test]
    public void SharingYourSpreadSpotInTheLastMysteryMagicKills()
    {
        Vector2 partner = default;
        Negative<UmadP1TeleTrouncingScenario>(RegenHealer, UmadKr.Index<UmadP1TeleTrouncingScenario>())
            .Seed(3)
            .Overrides<UmadP1TeleTrouncingStateOverrides>(o => o.FireIsStack = false)
            .At(41.4f, p =>
            {
                partner = UmadKr.Flat(p.Member(MainTank)!.Position);
                p.Member(RegenHealer)!.SetPosition(p.Member(MainTank)!.Position);
            })
            .ShouldKill(ActionId.FlagrantFireSpread, MainTank, RegenHealer);
        Assert.That(partner.X, Is.LessThan(0f));
    }

    // ---- P2 ----

    [Test]
    public void TheForsakenConeBaitsStandWellOutsideTheTowers([Values(1, 2, 3, 4)] int seed)
    {
        const float secondTowers = 32.6f;
        var at = UmadKr.At<UmadP2ForsakenScenario>(seed, secondTowers);
        var outside = PerRole.All.Where(r => MathF.Abs(at[r].Length() - 12.2f) < 0.4f && PerRole.All.Any(o => o != r && Vector2.Distance(at[o], -at[r]) < 1f)).ToList();
        Assert.That(outside, Has.Count.EqualTo(2), string.Join(", ", at));
    }

    [Test]
    public void MissingFromAForsakenStackKillsTheOthers()
        => Negative<UmadP2ForsakenScenario>(MainTank, UmadKr.Index<UmadP2ForsakenScenario>())
            .Seed(1)
            .TeleportAt(22f, to: new Vector2(0f, 0f))
            .ShouldKillSomeone(ActionId.Spelldriver);

    // Left of the middle one looking out is the next one counter-clockwise.
    [TestCase(new[] { 1, 4, 2 }, 1, 4, 2)]
    [TestCase(new[] { 5, 1, 3 }, 3, 5, 1)]
    [TestCase(new[] { 1, 4, 6 }, 1, 4, 6)]
    [TestCase(new[] { 2, 6, 5 }, 2, 6, 5)]
    [TestCase(new[] { 1, 2, 3 }, 3, 1, 2)]
    [TestCase(new[] { 4, 5, 6 }, 5, 6, 4)]
    public void EachTankTakesHisOwnTrineOfTheFirstSet(int[] firstSet, int mainTank, int offTank, int party)
    {
        foreach (var seed in Enumerable.Range(1, 4))
        {
            var at = UmadKr.At<UmadP2TrinesScenario>(seed, UmadP2TrinesScenario.NearFarSnapshotAt - 0.05f, o => ((UmadP2TrinesStateOverrides)o).FirstSet = firstSet);
            int TrineOf(PartyRole role) => Enumerable.Range(1, 6).MinBy(t => Vector2.Distance(UmadP2TrinesScenario.Trines[t].Centre, at[role]));
            Assert.Multiple(() =>
            {
                Assert.That(TrineOf(MainTank), Is.EqualTo(mainTank), $"seed {seed}: main tank at {at[MainTank]}");
                Assert.That(TrineOf(OffTank), Is.EqualTo(offTank), $"seed {seed}: off tank at {at[OffTank]}");
                foreach (var role in PerRole.All.Where(r => !r.IsTank())) Assert.That(TrineOf(role), Is.EqualTo(party), $"seed {seed}: {role} at {at[role]}");
                Assert.That(PerRole.All.MaxBy(r => at[r].Length()), Is.EqualTo(MainTank), "far");
                Assert.That(PerRole.All.MinBy(r => at[r].Length()), Is.EqualTo(OffTank), "near");
            });
        }
    }

    [Test]
    public void ARangedFurtherOutThanTheMainTankTakesTheBuster()
        => Negative<UmadP2TrinesScenario>(PhysRangedDps, UmadKr.Index<UmadP2TrinesScenario>())
            .Seed(1)
            .Overrides<UmadP2TrinesStateOverrides>(o => o.FirstSet = [1, 2, 3])
            .TeleportAt(UmadP2TrinesScenario.NearFarSnapshotAt - 0.3f, to: new Vector2(19.9f, 0f))
            .ShouldKill(ActionId.WingsOfDestruction_Buster, PhysRangedDps);

    // ---- P3 ----

    [Test]
    public void TheMainTankSideGoesToChaosWithTheShieldHealer([Values] bool epic)
    {
        var status = epic ? StatusId.EpicHero : StatusId.FatedHero;
        PartyRole[] wanted = epic ? [MainTank, ShieldHealer, MeleeDpsA, MeleeDpsB] : [OffTank, RegenHealer, PhysRangedDps, CasterDps];
        Assert.Multiple(() =>
        {
            Assert.That(Heroes<UmadP3DecisiveBattleScenario>(), Is.EquivalentTo(wanted), "Decisive Battle");
            Assert.That(Heroes<UmadP3LimitCutScenario>(47.0f), Is.EquivalentTo(wanted), "Limit Cut");
            Assert.That(Heroes<UmadP3BlackHoleScenario>(), Is.EquivalentTo(wanted), "Black Hole");
        });

        List<PartyRole>? Heroes<T>(float time = 15f) where T : class, IScenario, new()
        {
            List<PartyRole>? heroes = null;
            UmadKr.Watch<T>(2, [time], (p, _, _) => heroes = PerRole.All.Where(r => p.Member(r)!.HasStatus(status)).ToList());
            return heroes;
        }
    }

    [Test]
    public void TheOffTankHoldsExdeathAcrossFromTheWindCrystal([Values(1, 2, 3, 4)] int seed)
    {
        var run = UmadKr.Watch<UmadP3DecisiveBattleScenario>(seed, [UmadP3DecisiveBattleScenario.PbaoeCastAt - 0.1f], (p, scenario, _) =>
        {
            var wind = UmadP3DecisiveBattleState.Intercardinal(scenario.LastState!.WindSpot);
            Assert.That(Vector2.Dot(UmadKr.Flat(p.Member(OffTank)!.Position), wind), Is.LessThan(-16f), "off tank");
            Assert.That(Vector2.Dot(UmadKr.Flat(p.Member(MainTank)!.Position), wind), Is.GreaterThan(4f), "main tank");
        });
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void TheOffTankPressesTheLimitBreak()
    {
        string[] tankLimitBreaks = ["199", "4240", "4241", "17105"];
        string? offTank = null;
        List<string> pressers = [];
        ScenarioRun.Execute(typeof(UmadP3LimitCutScenario), UmadKr.Index<UmadP3LimitCutScenario>(), 1, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            UserActionsEnabled = true,
            StopAt = 18f,
            Probe = p => offTank ??= p.Member(OffTank)!.EntityId.ToString("X8"),
            Finished = fake => pressers = fake.Timeline.Rows.Where(r => r["kind"] == "ability" && tankLimitBreaks.Contains(r["id"])).Select(r => r["actor"]).ToList(),
        });
        Assert.That(pressers, Is.EqualTo(new[] { offTank }));
    }

    // Seats 4 and 0 of the roll are the first and second mark; an off tank there trades with the third.
    [Test]
    public void TheSecondMarkTakesTheFirstHoleAndTheFirstMarkTheNextTwo()
    {
        var offTankInTheFirstLine = 0;
        for (var seed = 1; seed <= 24; seed++)
        {
            var run = UmadKr.Watch<UmadP3BlackHoleScenario>(seed, [32.1f, 39.2f], (p, scenario, time) =>
            {
                var state = scenario.LastState!;
                var swapped = state.Roles[0] == OffTank;
                if (swapped && time < 35f) offTankInTheFirstLine++;
                var holders = state.ScenarioObjects.Tethers.Select(t => PerRole.All.Single(r => ReferenceEquals(p.Member(r), t.B))).ToList();
                var second = state.Roles[swapped ? 3 : 0];
                var first = state.Roles[4];
                Assert.That(holders, Is.EqualTo(time < 35f ? new[] { second } : [first, first]), $"seed {seed} at {time}");
            });
            Assert.That(run.Passed, run.ToString());
        }
        Assert.That(offTankInTheFirstLine, Is.GreaterThan(0), "some of the seeds put him there");
    }

    // The beams only mark whoever they cross; the Earthquake after them kills the marked.
    [Test]
    public void BothTethersPulledThroughTheStackKill()
        => Negative<UmadP3BlackHoleScenario>(MeleeDpsA, UmadKr.Index<UmadP3BlackHoleScenario>())
            .Seed(1)
            .Overrides<UmadP3BlackHoleStateOverrides>(o => o.SeatLinesInRoleOrder = true)
            .TeleportAt(39f, to: Vector2.Zero)
            .ShouldKillSomeone(ActionId.Earthquake_Cleanse);

    [Test]
    public void TheLastTwoTethersAreLeftForTheFirstStopMarkAndRightForTheSecond([Range(1, 8)] int seed)
    {
        var run = UmadKr.Watch<UmadP3BlackHoleScenario>(seed, [130.4f], (p, scenario, _) =>
        {
            var state = scenario.LastState!;
            SimCharacter HoleOf(int seat) => state.ScenarioObjects.Tethers.Single(t => ReferenceEquals(t.B, p.Member(state.Roles[seat]))).A!;
            var (left, right) = (UmadKr.Flat(HoleOf(6).Position), UmadKr.Flat(HoleOf(2).Position));
            Assert.That(left.X * right.Y - left.Y * right.X, Is.GreaterThan(0f), $"left {left}, right {right}");
        });
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void EveryoneDodgesTheLastLookUponToTheLeftOfKefka([Range(1, 12)] int seed)
    {
        const float halfWidth = 8f;
        var run = UmadKr.Watch<UmadP3BlackHoleScenario>(seed, [137.2f], (p, scenario, _) => Assert.Multiple(() =>
        {
            var theta = scenario.LastState!.KefkaPosition[4].RadiansFromNorth;
            var left = new Vector2(-MathF.Cos(theta), -MathF.Sin(theta));
            foreach (var role in PerRole.All)
                Assert.That(Vector2.Dot(UmadKr.Flat(p.Member(role)!.Position), left), Is.GreaterThan(halfWidth + 0.5f), role.ToString());
        }));
        Assert.That(run.Passed, run.ToString());
    }

    [Test]
    public void StayingOnKefkasLineInTheLastLookUponKills()
        => Negative<UmadP3BlackHoleScenario>(MeleeDpsA, UmadKr.Index<UmadP3BlackHoleScenario>())
            .Seed(1)
            .Overrides<UmadP3BlackHoleStateOverrides>(o => o.SeatLinesInRoleOrder = true)
            .TeleportAt(136f, to: Vector2.Zero)
            .ShouldKill(ActionId.LookUponMeAndDespair_Omen, MeleeDpsA);

    // The Thunder settings keep their defaults; the Korean order is off tank first.
    [Test]
    public void SharingThunderOffTankFirstClearsToo([Values(1, 2, 3, 4)] int seed)
    {
        Clears<UmadP3LimitCutScenario>(o => ((UmadP3LimitCutStateOverrides)o).ThunderPlan = ThunderIIIAssignment.ShareOtFirst);
        Clears<UmadP3BlackHoleScenario>(o => ((UmadP3BlackHoleStateOverrides)o).ThunderSet2 = ThunderIIIAssignment.ShareOtFirst);

        void Clears<T>(Action<object> overrides) where T : IScenario, new()
        {
            var run = ScenarioRun.Execute(typeof(T), UmadKr.Index<T>(), seed, new ScenarioRunOptions { Overrides = overrides });
            Assert.That(run.Passed, run.ToString());
        }
    }

    // ---- P5 ----

    private static readonly Dictionary<PartyRole, Vector2> ExaflareSpots = new()
    {
        [MainTank] = new(0f, -9.2f), [OffTank] = new(0f, 0f), [RegenHealer] = new(-3.3f, 8.6f), [ShieldHealer] = new(-10.5f, 14.4f),
        [MeleeDpsA] = new(-10.3f, 0f), [MeleeDpsB] = new(10.2f, 0f), [PhysRangedDps] = new(8f, -15f), [CasterDps] = new(16.3f, -6.2f),
    };

    [Test]
    public void EveryoneEndsTheExaflaresOnTheirFixedSpot([Values(1, 2, 3, 4)] int seed)
    {
        var at = UmadKr.At<UmadP5ExaflaresScenario>(seed, 25f);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All) Assert.That(Vector2.Distance(at[role], ExaflareSpots[role]), Is.LessThan(0.7f), $"{role} at {at[role]}");
        });
    }

    [Test]
    public void ARangedOnTheMeleesExaflareSpotKillsBoth()
        => Negative<UmadP5ExaflaresScenario>(PhysRangedDps, UmadKr.Index<UmadP5ExaflaresScenario>())
            .Seed(1)
            .TeleportAt(24.9f, to: ExaflareSpots[MeleeDpsB])
            .ShouldKill(ActionId.ExaflareSpread, PhysRangedDps, MeleeDpsB);

    // ---- Peers ----

    // The peers never touch the setting; the host's choice reaches them with the rolls.
    [Test]
    public void BotPeersFollowTheHostsLastMysteryMagic([Values] KrLastMysteryMagic version, [Values(1, 2)] int seed)
    {
        var host = new PlayerSeat(MeleeDpsA);
        var peers = Enum.GetValues<PartyRole>().Where(r => r != host.Role).Select(r => new PlayerSeat(r)).ToList();
        var run = MultiplayerRun.Play(typeof(UmadP1TeleTrouncingScenario), UmadKr.Index<UmadP1TeleTrouncingScenario>(), seed, host, peers, configure: client =>
        {
            if (client.Name == "Host")
                client.Do(() => ((UmadP1TeleTrouncingStateOverrides)client.Game.Catalog.Scenarios.Single(s => s is UmadP1TeleTrouncingScenario).SettingsOverrides!).LastMysteryMagic = version);
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Failure, Is.Null);
            Assert.That(run.Deaths, Is.Empty);
            Assert.That(run.HostOutcome, Is.EqualTo(AsuMech.Core.Game.SessionStatus.Succeeded));
        });
    }

    [Test]
    public void AReplayWithAnUnknownLastMysteryMagicIsRefused()
    {
        Assert.That(Replayed(KrLastMysteryMagic.FixedSpots)?.ChosenLastMysteryMagic, Is.EqualTo(KrLastMysteryMagic.FixedSpots));
        Assert.That(Replayed((KrLastMysteryMagic)9), Is.Null);

        static UmadP1TeleTrouncingState? Replayed(KrLastMysteryMagic version) => UmadP1TeleTrouncingState.FromNetworkReplay(
            false, false, PerRole.All, new TelePortentDirection[8], new TelePortentDirection[8], new bool[8],
            MainTank, MeleeDpsA, false, false, false, MainTank, MeleeDpsA, 0, false, false, version);
    }
}
