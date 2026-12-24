using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top.P5Delta;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Every roll is pinned: eye north, Swivel Cannon and both monitors Left, so the AI's coordinates
// below are its own. Tether slots in order are MT OT (close inner, blue), RH SH (close outer, blue),
// M1 M2 (far inner, green), R C (far outer, green); the fist colours need no swaps.
//
//   28.1  RH-SH's blue tether is already stretched and breaks; MT-OT's breaks on the way out at 31.2.
//   30.1  fists land on MT+RH (-10,-3), OT+SH (-10,3), M1+R (8.5/9.5,-10), M2+C (8.5/9.5,10).
//   31.2  MT (0,-6), OT (0,6); RH SH M1 M2 R C bait the arms NW SW N S NE SE.
//   35.3  Beyond Defense on MT, who leaves for (-11,-1); OT RH stack at (0,-1), SH (the monitor) at (1.2,-3).
//   40.5  Omega's monitor takes M2 (-10,12) and C (10,12); SH, facing east, takes M1 (-10,-12) and R (10,-12).
//   41.0  Pile Pitch on OT RH SH.
//   50    M1 rescued from the cone to (-9.5,3.5), breaking M1-M2's green tether.
//   53.2  Hello World: near OT (0,6) -> M1 and M2 in either order, far MT (0,19) -> R (-19,1) -> C (16,10).
//   61    R and C meet to break the last green tether, once the jump targets' vulns are gone.
public class TopP5DeltaScenarioTests
{
    private static readonly PartyRole[] Order =
        [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private const uint Yellow = BNpcBaseId.RocketPunchYellow;
    private const uint Blue = BNpcBaseId.RocketPunchBlue;

    private const float FacingNorth = MathF.PI;
    private const float FacingWest = -MathF.PI / 2;

    private static readonly Vector2 OutsideArena = new(0, 20.5f);

    private const int LpduStrat = 2;


    private static NegativeRun<TopP5DeltaScenario> Delta(PartyRole player, Action<TopP5DeltaStateOverrides>? tweak = null, int strat = 0)
        => Negative<TopP5DeltaScenario>(player, strat)
            .Overrides<TopP5DeltaStateOverrides>(o =>
            {
                o.EyeSpawn = NorthSouth.North;
                o.SwivelCannonSide = Side.Left;
                o.OmegaMonitorSide = Side.Left;
                o.PlayerMonitorSide = Side.Left;
                o.TetherOrder = Order;
                o.FistColors = [Yellow, Blue, Blue, Yellow, Yellow, Blue, Blue, Yellow];
                o.ArmRotations = [ArmRotation.CounterClockwise, ArmRotation.CounterClockwise, ArmRotation.CounterClockwise, ArmRotation.Clockwise, ArmRotation.Clockwise, ArmRotation.Clockwise];
                o.HelloWorld[MainTank] = HelloWorldOption.Far;
                o.HelloWorld[OffTank] = HelloWorldOption.Near;
                o.Monitor[ShieldHealer] = true;
                o.BeyondDefence[MainTank] = true;
                tweak?.Invoke(o);
            });

    // Beetle is west with the eye north: the raidplan side, or Final Omega's when asked for.
    [TestCase(0, false, true, -11f)]
    [TestCase(0, false, false, -11f)]
    [TestCase(1, false, true, -11f)]
    [TestCase(1, false, false, -11f)]
    [TestCase(LpduStrat, false, false, -11f)]
    [TestCase(0, true, true, 13f)]
    [TestCase(0, true, false, 13f)]
    [TestCase(1, true, false, 13f)]
    [TestCase(LpduStrat, true, false, 13f)]
    public void WhoeverTookBeyondDefenseLeavesTheStackAsAsked(int strat, bool towardFinalOmega, bool holdsTheMonitor, float x)
    {
        foreach (var eye in new[] { NorthSouth.North, NorthSouth.South })
            for (var seed = 1; seed <= 6; seed++)
            {
                var looked = false;
                var run = ScenarioRun.Execute(typeof(TopP5DeltaScenario), strat, seed, new ScenarioRunOptions
                {
                    Overrides = o =>
                    {
                        var delta = (TopP5DeltaStateOverrides)o;
                        delta.EyeSpawn = eye;
                        delta.BeyondDefenseTowardFinalOmega = towardFinalOmega;
                        delta.BeyondDefence[MainTank] = true;
                        delta.Monitor[MainTank] = holdsTheMonitor;
                    },
                    Probe = p =>
                    {
                        if (!p.Crossed(40.4f)) return;
                        looked = true;
                        Assert.That(p.Member(MainTank)!.Position.X * eye.Mul, Is.EqualTo(x).Within(2f));
                    },
                });
                Assert.That(run.Passed, Is.True, run.ToString);
                Assert.That(looked, Is.True);
            }
    }

    [Test]
    public void DiesWalkingIntoWall()
        => Delta(RegenHealer)
            .TeleportAt(5f, to: OutsideArena)
            .ShouldKill(TheEnvironment, RegenHealer);

    [Test]
    public void DyingWithNearWorldWipes()
        => Delta(OffTank)
            .TeleportAt(12f, to: OutsideArena)
            .ShouldKill(TheEnvironment, OffTank)
            .ShouldKill(ActionId.HelloWorldFail, AllBut(OffTank));

    [Test]
    public void DyingWithDistantWorldWipes()
        => Delta(MainTank)
            .TeleportAt(12f, to: OutsideArena)
            .ShouldKill(TheEnvironment, MainTank)
            .ShouldKill(ActionId.HelloWorldFail, AllBut(MainTank));

    // The second break's first hit lands on the Trice Come Ruin and vuln stacks the first one left.
    [Test]
    public void BreakingBothBlueTethersAtOnceWipes()
        => Delta(MainTank)
            .TeleportAt(28.3f, to: new(0, -6))
            .ShouldKill(ActionId.HwTetherBreak, PerRole.All);

    [Test]
    public void LpduPopsTheInnerBluePairFirstAndStandardTheOuter()
    {
        var breaks = Geometry.HwTetherBreakDistance;
        var lpdu = TopP5DeltaAi.Lpdu;
        Assert.That(Vector2.Distance(lpdu.FistSpots[0]!.Value, lpdu.FistSpots[1]!.Value), Is.GreaterThan(breaks));
        Assert.That(Vector2.Distance(lpdu.Lineup[2], lpdu.Lineup[3]), Is.LessThan(breaks));
        var standard = TopP5DeltaAi.Standard;
        Assert.That(Vector2.Distance(standard.FistSpots[0]!.Value, standard.FistSpots[1]!.Value), Is.LessThan(breaks));
        Assert.That(Vector2.Distance(standard.Lineup[2], standard.Lineup[3]), Is.GreaterThan(breaks));
    }

    // LPDU: RH, the outer blue, steps out with the inner pair instead of holding its tether.
    [Test]
    public void LpduOuterBlueSteppingOutWithTheInnerPairWipes()
        => Delta(RegenHealer, strat: LpduStrat)
            .TeleportAt(27.5f, to: new(-12.2f, -9f))
            .ShouldKill(ActionId.HwTetherBreak, PerRole.All);

    [Test]
    public void DiesToOpticalLaser()
        => Delta(RegenHealer)
            .TeleportAt(29.2f, to: new(0, -3))
            .ShouldKill(ActionId.OpticalLaser, RegenHealer);

    // Leaves MT's fist and its own with nothing to pair with, then steps off its own fist.
    [Test]
    public void UnpairedFistsWipe()
        => Delta(RegenHealer)
            .TeleportAt(29.8f, to: new(-10, -10))
            .TeleportAt(31f, to: new(-14, -10))
            .ShouldKill(ActionId.DeltaUnmitigatedExplosion, PerRole.All);

    // MT and RH share a colour, so MT should have swapped with OT; neither does.
    [Test]
    public void SameColourFistPairsWipe()
        => Delta(MainTank, o => o.FistColors = [Yellow, Blue, Yellow, Blue, Yellow, Blue, Blue, Yellow])
            .TeleportAt(29.8f, to: new(-10, -3))
            .MoveBotAt(29.8f, OffTank, to: new(-10, 3))
            .TeleportAt(31f, to: new(0, -6))
            .ShouldKill(ActionId.DeltaUnmitigatedExplosion, PerRole.All);

    // RH joins OT and SH, leaving MT's fist with nothing to pair with.
    [Test]
    public void ThreeStackedFistsWipe()
        => Delta(RegenHealer)
            .TeleportAt(29.8f, to: new(-10, 3))
            .TeleportAt(31f, to: new(-14, 0))
            .ShouldKill(ActionId.DeltaUnmitigatedExplosion, PerRole.All);

    [Test]
    public void DiesStandingInOwnFist()
        => Delta(RegenHealer)
            .FreezeAt(31f)
            .ShouldKill(ActionId.DeltaExplosion, RegenHealer);

    [Test]
    public void DiesNextToBeyondDefenseTarget()
        => Delta(RegenHealer)
            .TeleportAt(35.2f, to: new(0, -3))
            .ShouldKill(ActionId.BeyondDefenseAOE, RegenHealer);

    // Beyond Defense moved to RH so MT can stay with OT: beside it from the fists on, then in the stack.
    [Test]
    public void UnbrokenBlueTetherWipesWhenItExpires()
        => Delta(MainTank, o =>
            {
                o.BeyondDefence[MainTank] = null;
                o.BeyondDefence[RegenHealer] = true;
            })
            .TeleportAt(31.6f, to: new(0, 1))
            .TeleportAt(36.2f, to: new(0, -1))
            .ShouldKill(ActionId.HwTetherFail, PerRole.All);

    [Test]
    public void DiesStayingInFrontOfBaitedArm()
        => Delta(RegenHealer)
            .FreezeAt(36f)
            .ShouldKill(ActionId.HyperPulseDeltaCharging, RegenHealer);

    // The NW arm turns counter-clockwise; baited from its clockwise side it sweeps into the arena
    // and catches M2 on the way to its monitor spot; MT, toward Final Omega, is out of its way.
    [Test]
    public void ArmBaitedTheWrongWaySweepsTheParty()
        => Delta(RegenHealer, o => o.BeyondDefenseTowardFinalOmega = true)
            .TeleportAt(33.6f, to: new(-18.15f, -7.1f))
            .TeleportAt(36.2f, to: new(14, -1))
            .ShouldKill(ActionId.HyperPulseDeltaShoot, MeleeDpsB);

    // OT carries Near World, so the party goes with them.
    [Test]
    public void PilePitchWithTwoKillsBoth()
        => Delta(RegenHealer)
            .TeleportAt(40.6f, to: new(14, -1))
            .ShouldKill(ActionId.PilePitch, OffTank, ShieldHealer)
            .ShouldKill(ActionId.HelloWorldFail, AllBut(OffTank, ShieldHealer));

    // Still carrying Twice Come Ruin from Beyond Defense.
    [Test]
    public void BeyondDefenseTargetDiesInPilePitch()
        => Delta(MainTank)
            .TeleportAt(36.5f, to: new(0, -1))
            .ShouldKill(ActionId.PilePitch, MainTank)
            .ShouldKill(ActionId.HelloWorldFail, AllBut(MainTank));

    [Test]
    public void OmegaMonitorTargetsOverlappingKillEachOther()
        => Delta(CasterDps)
            .TeleportAt(40.45f, to: new(-5, 12))
            .ShouldKill(ActionId.OversampledWaveCannonAoe, MeleeDpsB, CasterDps)
            .ShouldKill(ActionId.HwTetherFail, AllBut(MeleeDpsB, CasterDps));

    // C steps out of Omega's half so MT, still carrying Twice Come Ruin, is one of its only two picks.
    [Test]
    public void BeyondDefenseTargetDiesToOmegaMonitor()
        => Delta(MainTank)
            .TeleportAt(40.45f, to: new(10, 12))
            .MoveBotAt(40.45f, CasterDps, to: new(5, -1))
            .ShouldKill(ActionId.OversampledWaveCannonAoe, MainTank)
            .ShouldKill(ActionId.HelloWorldFail, AllBut(MainTank));

    // MT is out toward Final Omega. Faces north at x = -7, so only M1 and M2 are on its monitor's side; M2 is also Omega's. M2's
    // tether wipes just before Pile Pitch lands on the stack SH left.
    [Test]
    public void PlayerMonitorOnOmegaMonitorTargetKillsThem()
        => Delta(ShieldHealer, o => o.BeyondDefenseTowardFinalOmega = true)
            .TeleportAt(40.45f, to: new(-7, -1), facing: FacingNorth)
            .ShouldKill(ActionId.OversampledWaveCannonAoe, MeleeDpsB)
            .ShouldKill(ActionId.HwTetherFail, AllBut(MeleeDpsB));

    // Turned around, the monitor picks two of OT, RH, MT and Omega's targets at random. Every pick
    // kills: Omega's targets are hit twice, MT still has Twice Come Ruin, and OT and RH share a spot,
    // so each is inside the other's circle.
    [Test]
    public void PlayerMonitorFacingAwayKillsSomeone()
        => Delta(ShieldHealer)
            .TeleportAt(40.45f, to: new(1.2f, -3), facing: FacingWest)
            .ShouldKillSomeone(ActionId.OversampledWaveCannonAoe);

    // Monitor targets still have Magic Vulnerability Up, the Pile Pitch stack Twice Come Ruin; MT's
    // from Beyond Defense has run out, but the Hello World holder among the dead wipes them anyway.
    [Test]
    public void BreakingFirstGreenTetherEarlyKillsTheVulnerable()
        => Delta(MeleeDpsA)
            .TeleportAt(44f, to: new(-10, 4))
            .ShouldKill(ActionId.HwTetherBreak, AllBut(MainTank))
            .ShouldKill(ActionId.HelloWorldFail, MainTank);

    // The safe side's sign is eye x cannon side; mirrored by the eye east to west as well.
    [TestCase(true, true)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(false, false)]
    public void DiesToSwivelCannon(bool eyeNorth, bool cannonLeft)
    {
        var eye = eyeNorth ? NorthSouth.North : NorthSouth.South;
        var side = cannonLeft ? Side.Left : Side.Right;
        Delta(RegenHealer, o =>
            {
                o.EyeSpawn = eye;
                o.SwivelCannonSide = side;
            })
            .TeleportAt(52f, to: new(9.5f * eye.Mul, -5f * eye.Mul * side.Mul))
            .ShouldKill(side.SwivelCannonActionId, RegenHealer);
    }

    [Test]
    public void BystanderInFirstNearWorldWipes()
        => Delta(RegenHealer)
            .TeleportAt(52.5f, to: new(1, 9))
            .ShouldKill(ActionId.HelloNearWorld, OffTank, RegenHealer)
            .ShouldKill(ActionId.HelloWorldFail, AllBut(OffTank, RegenHealer));

    // M2 steps aside so M1 takes the first jump; their green tether is long broken, so only the chain fails.
    [Test]
    public void BystanderInNearWorldJumpWipes()
        => Delta(RegenHealer)
            .TeleportAt(54.8f, to: new(-9.5f, 2))
            .MoveBotAt(54.8f, MeleeDpsB, to: new(12, 12))
            .ShouldKill(ActionId.HelloNearWorldJump, MeleeDpsA, RegenHealer)
            .ShouldKill(ActionId.HelloWorldFail, AllBut(MeleeDpsA, RegenHealer));

    // With M2 gone the near jumps go OT -> M1 -> OT again, still vulnerable from the first hit. R
    // steps back from the tie it otherwise has with OT for M1's nearest; it stays the far's farthest.
    // A kill on the last jump leaves nothing to fail.
    [Test]
    public void NearWorldJumpingBackToFirstTargetKillsThem()
        => Delta(MeleeDpsB)
            .TeleportAt(53.6f, to: new(8, -5))
            .MoveBotAt(53.6f, PhysRangedDps, to: new(-19, -3))
            .ShouldKill(ActionId.HelloNearWorldJump, OffTank)
            .ShouldKillNoOneElse();

    // Every jump target (M1 M2 R C) still has Magic Vulnerability Up; OT's and MT's from the first
    // hits has run out. Which of M1 and M2 the near jumps take first is down to the AI's jitter.
    [Test]
    public void BreakingLastGreenTetherEarlyKillsHelloWorldJumpTargets()
        => Delta(PhysRangedDps)
            .TeleportAt(59.4f, to: new(2, 3))
            .ShouldKill(ActionId.HwTetherBreak, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps);

    // R stays put when it should walk in to C.
    [Test]
    public void UnbrokenLastGreenTetherWipesWhenItExpires()
        => Delta(PhysRangedDps)
            .FreezeAt(59f)
            .ShouldKill(ActionId.HwTetherFail, PerRole.All);

    // The picked signs land on whoever holds each Hello World debuff, and are cleared once the puddles drop.
    [TestCase(0)]
    [TestCase(1)]
    public void ThePickedMarksFollowTheHelloWorldDebuffs(int strat)
    {
        var ids = new Dictionary<uint, PartyRole>();
        var marks = new List<(float T, PartyRole? Role, Sign Sign)>();
        var run = ScenarioRun.Execute(typeof(TopP5DeltaScenario), strat, 3, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = MeleeDpsA,
            Overrides = o =>
            {
                var delta = (TopP5DeltaStateOverrides)o;
                delta.HelloWorld[MainTank] = HelloWorldOption.Far;
                delta.HelloWorld[OffTank] = HelloWorldOption.Near;
                delta.NearWorldMarker = Sign.Circle;
                delta.DistantWorldMarker = Sign.Cross;
            },
            Probe = p =>
            {
                if (!p.Crossed(1f)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member) ids[member.GameObjectId.ObjectId] = role;
            },
            Finished = fake =>
            {
                foreach (var row in fake.Timeline.Rows.Where(r => r["kind"] == "ac_target" && r["id"] == "0x1F6"))
                {
                    var target = row["target"] == "" ? (uint?)null : uint.Parse(row["target"], System.Globalization.NumberStyles.HexNumber);
                    var sign = (Sign)Convert.ToUInt32(row["p"].Split(',')[0], 16);
                    marks.Add((SimTimeline.Time(row), target is { } id && ids.TryGetValue(id, out var r) ? r : null, sign));
                }
            },
        });
        Assert.That(run.Failure, Is.Null);
        var placed = marks.Where(m => m.Role != null).ToList();
        Assert.That(placed.Select(m => (m.Role, m.Sign)), Is.EquivalentTo(new[] { ((PartyRole?)OffTank, Sign.Circle), ((PartyRole?)MainTank, Sign.Cross) }));
        Assert.That(placed.Select(m => m.T), Is.All.InRange(10f, 11.5f));
        Assert.That(marks.Where(m => m.T > 50f && m.Role == null).Select(m => m.Sign), Is.SupersetOf(new[] { Sign.Circle, Sign.Cross }));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void UntouchedSettingsMarkNearWorldTriangleAndDistantWorldCross(int strat)
    {
        var ids = new Dictionary<uint, PartyRole>();
        var placed = new List<(PartyRole Role, Sign Sign)>();
        var run = ScenarioRun.Execute(typeof(TopP5DeltaScenario), strat, 3, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = MeleeDpsA,
            Overrides = o =>
            {
                var delta = (TopP5DeltaStateOverrides)o;
                delta.HelloWorld[MainTank] = HelloWorldOption.Far;
                delta.HelloWorld[OffTank] = HelloWorldOption.Near;
            },
            Probe = p =>
            {
                if (!p.Crossed(1f)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member) ids[member.GameObjectId.ObjectId] = role;
            },
            Finished = fake =>
            {
                foreach (var row in fake.Timeline.Rows.Where(r => r["kind"] == "ac_target" && r["id"] == "0x1F6" && r["target"] != ""))
                    if (ids.TryGetValue(uint.Parse(row["target"], System.Globalization.NumberStyles.HexNumber), out var role))
                        placed.Add((role, (Sign)Convert.ToUInt32(row["p"].Split(',')[0], 16)));
            },
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(placed, Is.EquivalentTo(new[] { (OffTank, Sign.Triangle), (MainTank, Sign.Cross) }));
    }

    [Test]
    public void NoMarksWhenBothSetToNone()
    {
        var marks = 0;
        var run = ScenarioRun.Execute(typeof(TopP5DeltaScenario), 0, 3, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                var delta = (TopP5DeltaStateOverrides)o;
                delta.NearWorldMarker = null;
                delta.DistantWorldMarker = null;
            },
            Finished = fake => marks = fake.Timeline.Rows.Count(r => r["kind"] == "ac_target" && r["id"] == "0x1F6"),
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(marks, Is.Zero);
    }

    [Test]
    public void NoneSurvivesTheHostSettingsSync()
    {
        var host = new TopP5DeltaStateOverrides { NearWorldMarker = null, DistantWorldMarker = Sign.Circle };
        var peer = new TopP5DeltaStateOverrides();
        Assert.That(ScenarioSettingsSync.Apply(peer, ScenarioSettingsSync.Serialize(host)!), Is.True);
        Assert.That((peer.NearWorldMarker, peer.DistantWorldMarker), Is.EqualTo(((Sign?)null, (Sign?)Sign.Circle)));
    }
}
