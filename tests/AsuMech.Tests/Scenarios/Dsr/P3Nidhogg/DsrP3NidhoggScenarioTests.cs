using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.SimObjects;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Dsr.P3Nidhogg;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
public class DsrP3NidhoggScenarioTests
{
    private static readonly PartyRole[] Everyone =
        [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // Line 1: MT, OT, H1 (all circles); line 2: H2, M1; line 3: M2, R, C.
    private static void PinnedDives(DsrP3NidhoggStateOverrides o)
    {
        o.Lines = new Dictionary<PartyRole, int>
        {
            [MainTank] = 1, [OffTank] = 1, [RegenHealer] = 1,
            [ShieldHealer] = 2, [MeleeDpsA] = 2,
            [MeleeDpsB] = 3, [PhysRangedDps] = 3, [CasterDps] = 3,
        };
        o.Arrows = Everyone.ToDictionary(r => r, _ => DiveArrow.Circle);
        o.LashFirst = [true, true];
    }

    [Test]
    public void LeavingADiveTowerUnsoakedWipes()
        => Negative<DsrP3NidhoggScenario>(MeleeDpsB)
            .Overrides<DsrP3NidhoggStateOverrides>(PinnedDives)
            .TeleportAt(41.5f, to: new Vector2(0f, -15f))
            .ShouldKill(ActionId.DarkdragonDiveFailed, Everyone);

    [Test]
    public void SoakingATowerRightAfterYourDiveIsLethal()
        => Negative<DsrP3NidhoggScenario>(MainTank)
            .Overrides<DsrP3NidhoggStateOverrides>(PinnedDives)
            .TeleportAt(42.5f, to: new Vector2(8f, 0f))
            .ShouldKill(ActionId.DarkdragonDive, MainTank);

    [Test]
    public void StandingOutsideTheDonutDiesToLashingWheel()
        => Negative<DsrP3NidhoggScenario>(ShieldHealer)
            .Overrides<DsrP3NidhoggStateOverrides>(PinnedDives)
            .TeleportAt(39.5f, to: new Vector2(-12f, -12f))
            .ShouldKill(ActionId.LashingWheel, ShieldHealer);

    // The divers only come out once their towers land, then warp away after their Geirskogul.
    [Test]
    public void DiversStayHiddenUntilTheirTowersLand()
        => Negative<DsrP3NidhoggScenario>(ShieldHealer)
            .Overrides<DsrP3NidhoggStateOverrides>(PinnedDives)
            .At(42.5f, p => Assert.That(VisibleDivers(p), Is.Zero))
            .At(44.5f, p => Assert.That(VisibleDivers(p), Is.EqualTo(3)))
            .At(54.5f, p => Assert.That(VisibleDivers(p), Is.EqualTo(2)))
            .At(82.0f, p => Assert.That(VisibleDivers(p), Is.Zero))
            .At(85.0f, p => Assert.That(VisibleDivers(p), Is.EqualTo(4)))
            .At(94.5f, p => Assert.That(VisibleDivers(p), Is.Zero))
            .TeleportAt(113f, to: new Vector2(0f, 6f))
            .ShouldKill(ActionId.Drachenlance, ShieldHealer);

    // Only the down arrow's clone turns its back to where its player faces.
    [Test]
    public void DiveCloneFacesAsItsPlayerExceptOnTheDownArrow()
    {
        var turned = new Dictionary<PartyRole, float>();
        var run = ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            StopAt = 45f,
            Overrides = o =>
            {
                var overrides = (DsrP3NidhoggStateOverrides)o;
                PinnedDives(overrides);
                overrides.Arrows = Everyone.ToDictionary(r => r, r => r switch
                {
                    MainTank => DiveArrow.Up,
                    OffTank => DiveArrow.Down,
                    _ => DiveArrow.Circle,
                });
            },
            Probe = p =>
            {
                if (turned.Count > 0 || VisibleDivers(p) == 0) return;
                foreach (var role in new[] { MainTank, OffTank, RegenHealer })
                {
                    var player = p.Member(role)!;
                    var clone = p.World.Children.OfType<SimEnemy>()
                        .Where(e => e.IsActive && e.Visible && e.SpawnConfig.BNpcBaseId == BNpcBaseId.NidhoggDiver)
                        .MinBy(e => Vector3.Distance(e.Position, player.Position))!;
                    turned[role] = MathF.Abs(MathF.IEEERemainder(clone.Rotation - player.Rotation, MathF.Tau));
                }
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(turned[MainTank], Is.EqualTo(0f).Within(0.05f), "up arrow");
        Assert.That(turned[OffTank], Is.EqualTo(MathF.PI).Within(0.05f), "down arrow");
        Assert.That(turned[RegenHealer], Is.EqualTo(0f).Within(0.05f), "circle");
    }

    private static int VisibleDivers(ScenarioProbe p) =>
        p.World.Children.OfType<SimEnemy>().Count(e => e.IsActive && e.Visible && e.SpawnConfig.BNpcBaseId == BNpcBaseId.NidhoggDiver);

    [Test]
    public void StandingBesideATankHoldingSoulTetherIsLethal()
        => Negative<DsrP3NidhoggScenario>(RegenHealer)
            .Overrides<DsrP3NidhoggStateOverrides>(o =>
            {
                PinnedDives(o);
                o.TowerSoakers = [2, 2, 2, 2];
                o.SoulTetherTargets = [CasterDps, PhysRangedDps];
            })
            .TeleportAt(90.5f, to: Vector2.Zero)
            .ShouldKill(ActionId.SoulTether, RegenHealer);

    private static void PinnedSoulTethers(DsrP3NidhoggStateOverrides o)
    {
        PinnedDives(o);
        o.TowerSoakers = [2, 2, 2, 2];
        o.QuietTower = 0;
        o.SoulTetherTargets = [CasterDps, PhysRangedDps];
    }

    [Test]
    public void TanksStandingTogetherBothTakeTheOtherSoulTetherAndDie()
        => Negative<DsrP3NidhoggScenario>(MainTank)
            .Overrides<DsrP3NidhoggStateOverrides>(PinnedSoulTethers)
            .FreezeAt(90.8f)
            .At(90.9f, p => p.Member(MainTank)!.SetPosition(new Placement(p.Member(OffTank)!.Position, 0f)))
            .ShouldKill(ActionId.SoulTether, MainTank, OffTank);

    [Test]
    public void ATankCrossingBothSoulTethersDies()
        => Negative<DsrP3NidhoggScenario>(MainTank)
            .Overrides<DsrP3NidhoggStateOverrides>(PinnedSoulTethers)
            .FreezeAt(85.4f)
            .At(85.5f, p => StepIntoSoulTether(p, CasterDps))
            .At(86.0f, p => StepIntoSoulTether(p, PhysRangedDps))
            .TeleportAt(86.4f, to: new Vector2(0f, 15f))
            .ShouldKill(ActionId.SoulTether, MainTank);

    private static void StepIntoSoulTether(ScenarioProbe p, PartyRole holder)
    {
        var tether = p.World.Children.OfType<SimTether>().Single(t => t.IsActive && t.TetherId == TetherId.SoulTether && t.B == p.Member(holder));
        var from = tether.B!.Position;
        var toSource = Vector3.Normalize(tether.A!.Position - from);
        p.Member(MainTank)!.SetPosition(new Placement(from + toSource * 1.5f, 0f));
    }

    // First in line: MT up, OT down, H1 circle.
    private static void FirstsWithArrows(DsrP3NidhoggStateOverrides o)
    {
        PinnedDives(o);
        o.Arrows = Everyone.ToDictionary(r => r, r => r switch { MainTank => DiveArrow.Up, OffTank => DiveArrow.Down, _ => DiveArrow.Circle });
    }

    // Westhogg puts the up arrow east facing west, Easthogg mirrors it; both drop the towers on the same spots.
    [TestCase(0, 1f)]
    [TestCase(1, -1f)]
    [TestCase(2, -1f)]
    public void ArrowDiversStandAndFaceByTheStratsSide(int strat, float upSide)
    {
        var checkedAt = new List<string>();
        var run = ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), strat, 1, new ScenarioRunOptions
        {
            PlayerRole = CasterDps, WriteArtifactsOnFailure = false,
            Overrides = o => FirstsWithArrows((DsrP3NidhoggStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(37.2f)) return;
                var up = p.Member(MainTank)!;
                var down = p.Member(OffTank)!;
                Assert.That(MathF.Sign(up.Position.X), Is.EqualTo(upSide));
                Assert.That(MathF.Sign(down.Position.X), Is.EqualTo(-upSide));
                Assert.That(MathF.Sin(up.Rotation), Is.EqualTo(-upSide).Within(0.01f));
                checkedAt.Add("dives");
            },
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(checkedAt, Is.Not.Empty);
    }

    private static IEnumerable<int> FourTowerSeeds() => Enumerable.Range(0, 20);

    // Ranged and healers plant in the tower clockwise from their P2 meteor cardinal: R1 NE, H2 SE, R2 SW, H1 NW.
    [TestCaseSource(nameof(FourTowerSeeds))]
    public void RangedAndHealersPlantInTheirOwnFourTower(int seed)
        => AnchorsPlantInTheirFourTower(0, seed, new Dictionary<PartyRole, int> { [PhysRangedDps] = 0, [ShieldHealer] = 1, [CasterDps] = 2, [RegenHealer] = 3 });

    // OCE: R2 NE, H2 SE, H1 SW, R1 NW.
    [TestCaseSource(nameof(FourTowerSeeds))]
    public void OceRangedAndHealersPlantInTheirOwnFourTower(int seed)
        => AnchorsPlantInTheirFourTower(2, seed, new Dictionary<PartyRole, int> { [CasterDps] = 0, [ShieldHealer] = 1, [RegenHealer] = 2, [PhysRangedDps] = 3 });

    private static void AnchorsPlantInTheirFourTower(int strat, int seed, Dictionary<PartyRole, int> planted)
    {
        var missed = new List<string>();
        var run = ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), strat, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (!p.Crossed(84f)) return;
                foreach (var (role, tower) in planted)
                {
                    var spot = DsrP3NidhoggState.FourTowerSpot(tower);
                    var at = p.Member(role)!.Position;
                    if (Vector2.Distance(new Vector2(at.X, at.Z), new Vector2(spot.X, spot.Z)) > 3f) missed.Add($"{role} not in tower {tower}");
                }
            },
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(missed, Is.Empty);
    }

    // NAUR: he is held north-east for both autos, and the pairs wait beside their towers out of the lance.
    [TestCaseSource(nameof(FourTowerSeeds))]
    public void NaurHoldsNidhoggNorthEastAndPairsWaitBesideTheirTowers(int seed)
    {
        var beside = new Dictionary<PartyRole, float>
        {
            [ShieldHealer] = 135f, [MeleeDpsB] = 135f, [CasterDps] = 225f, [OffTank] = 225f, [RegenHealer] = 315f, [MeleeDpsA] = 315f,
        };
        var wrong = new List<string>();
        var run = ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Crossed(69.6f) || p.Crossed(72.7f))
                {
                    var tank = p.Member(MainTank)!.Position;
                    if (tank.X < 1.5f || tank.Z > -1.5f) wrong.Add($"MainTank at {tank}");
                }
                if (!p.Crossed(77.5f)) return;
                foreach (var (role, bearing) in beside)
                    if (Vector3.Distance(p.Member(role)!.Position, AtBearing(bearing, 8f)) > 1.5f) wrong.Add($"{role} not beside its tower");
            },
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(wrong, Is.Empty);
    }
}
