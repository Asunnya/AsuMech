using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr.P6DoubleDragons;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
public class DsrP6DoubleDragonsScenarioTests
{
    private const int NaPf = 0;
    private const int NaPfAutomarkers = 1;
    private const int LpduAutomarkers = 4;
    private const int Lpdu = 2;
    private const int Oce = 3;

    // Fire on M1, H1 and the caster: pairs front M1+M2, west H1+R, east H2+C, no swap. Nidhogg glows,
    // so Hraesvelgr's Staggering Breath lands on the OT. North wing, tanks close, Nidhogg dives the
    // east half. Spreads M2 R H1 MT line up west to east; stacks C (near) + M1 and OT (wall) + H2.
    internal static void Pinned(DsrP6DoubleDragonsStateOverrides o)
    {
        o.NidhoggTethers = [MeleeDpsA, RegenHealer, CasterDps];
        o.Glow = BreathGlow.Nidhogg;
        o.VowTarget = PhysRangedDps;
        o.HraesvelgrStackOnRegen = true;
        o.WingsNorth = true;
        o.PlumesNear = true;
        o.NidhoggDivesEast = true;
        o.NidhoggFromSouth = true;
        o.Spreads = [MainTank, RegenHealer, MeleeDpsB, PhysRangedDps];
        o.Stacks = [OffTank, CasterDps];
        o.AkhMornTarget = MeleeDpsA;
        o.HraesvelgrLane = 0;
        o.HraesvelgrFromSouth = true;
        o.SecondSetCorner = (-1, 1);
        o.HotWing = true;
        o.SecondNidhoggTethers = [RegenHealer, ShieldHealer, CasterDps];
        o.SecondGlow = BreathGlow.Nidhogg;
        o.SecondHraesvelgrStackOnRegen = true;
        o.SecondWingsNorth = true;
        o.SecondPlumesNear = false;
        o.SecondHotWing = true;
        o.NidhoggCauterizesWest = true;
    }

    [Test]
    public void SlackBreathTetherKills()
        => Negative<DsrP6DoubleDragonsScenario>(CasterDps)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(18f, to: new Vector2(-8f, 2f))
            .ShouldKill(ActionId.FlameBreath, CasterDps);

    [Test]
    public void JoiningAnotherFirePairKillsTheWholePair()
        => Negative<DsrP6DoubleDragonsScenario>(RegenHealer)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(20f, to: new Vector2(0.2f, 7.7f))
            .ShouldKill(ActionId.FlameBreath, RegenHealer, MeleeDpsA, MeleeDpsB);

    [Test]
    public void TakingOnlyYourOwnBreathLeavesALethalDebuff()
        => Negative<DsrP6DoubleDragonsScenario>(CasterDps)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(20f, to: new Vector2(-4f, -13.5f))
            .At(22.5f, p => Assert.That(p.Member(CasterDps)!.HasStatus(StatusId.Boiling)))
            .ShouldKill(ActionId.FlameBreath, CasterDps)
            .ShouldKill(ActionId.IceBreath, ShieldHealer);

    [Test]
    public void PairsTakeBothElementsAndKeepNoDebuff()
        => Negative<DsrP6DoubleDragonsScenario>(OffTank)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .At(22.5f, p =>
            {
                foreach (var role in new[] { RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps })
                {
                    var member = p.Member(role)!;
                    Assert.That(member.HasStatus(StatusId.FireResistanceDownII) && member.HasStatus(StatusId.IceResistanceDownII), role.ToString());
                    Assert.That(member.HasStatus(StatusId.Boiling) || member.HasStatus(StatusId.Freezing), Is.False, role.ToString());
                }
            })
            .TeleportAt(52f, to: new Vector2(-10f, -10f))
            .ShouldKill(ActionId.HallowedWingsNorth, OffTank);

    [Test]
    public void StandingInTheMiddleDiesToTheGlowingBreath()
        => Negative<DsrP6DoubleDragonsScenario>(MeleeDpsA)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(20f, to: new Vector2(1f, -1f))
            .ShouldKill(ActionId.DarkBreath, MeleeDpsA);

    [Test]
    public void StandingNearTheBustedTankKills()
        => Negative<DsrP6DoubleDragonsScenario>(MeleeDpsB)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(20f, to: new Vector2(2f, -14f))
            .ShouldKill(ActionId.StaggeringBreath, MeleeDpsB);

    [Test]
    public void TakingTheSharedOrbAloneKills()
        => Negative<DsrP6DoubleDragonsScenario>(OffTank)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(o => { Pinned(o); o.Glow = BreathGlow.Both; })
            .TeleportAt(20f, to: new Vector2(10f, -9f))
            .ShouldKill(ActionId.HolyOrb, OffTank);

    [Test]
    public void LeavingTheDonutHoleKills()
        => Negative<DsrP6DoubleDragonsScenario>(PhysRangedDps)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(20f, to: new Vector2(-15f, -15f))
            .ShouldKill(ActionId.SwirlingBlizzard, PhysRangedDps);

    [Test]
    public void StandingNextToTheVowTargetKills()
        => Negative<DsrP6DoubleDragonsScenario>(MeleeDpsA)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(28f, to: new Vector2(-6f, 9.5f))
            .ShouldKill(ActionId.MortalVow, MeleeDpsA);

    // LPDU pairs by role: healers south-west, ranged south-east, melee in front; G1 anchors, G2 adjusts.
    [Test]
    public void LpduPairsHealersSouthWestAndRangedSouthEast()
    {
        var checkedIt = false;
        var run = ScenarioRun.Execute(typeof(DsrP6DoubleDragonsScenario), Lpdu, 3, new ScenarioRunOptions
        {
            Overrides = o => Pinned((DsrP6DoubleDragonsStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(DsrP6DoubleDragonsScenario.BreathsLand - 0.05f)) return;
                foreach (var role in new[] { RegenHealer, ShieldHealer })
                    Assert.That(p.Member(role)!.Position.X, Is.LessThan(-3f), role.ToString());
                foreach (var role in new[] { PhysRangedDps, CasterDps })
                    Assert.That(p.Member(role)!.Position.X, Is.GreaterThan(3f), role.ToString());
                foreach (var role in new[] { MeleeDpsA, MeleeDpsB })
                    Assert.That(p.Member(role)!.Position.Z, Is.LessThan(12f), role.ToString());
                checkedIt = true;
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(checkedIt, Is.True);
    }

    [Test]
    public void EveryDpsIsClearOfTheRestBeforeTheVow()
    {
        var checkedIt = false;
        var run = ScenarioRun.Execute(typeof(DsrP6DoubleDragonsScenario), 0, 3, new ScenarioRunOptions
        {
            Overrides = o => Pinned((DsrP6DoubleDragonsStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(DsrP6DoubleDragonsScenario.VowApplied - 0.05f)) return;
                var members = p.World.Party.ActiveMembers().ToList();
                foreach (var a in members.Where(m => ((ISimPartyMember)m).Role.IsDps()))
                foreach (var b in members.Where(b => b != a))
                    Assert.That(DsrP6DoubleDragonsScenario.FlatDistance(a.Position, b.Position), Is.GreaterThan(5f));
                checkedIt = true;
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(checkedIt, Is.True);
    }

    // Facing Nidhogg, the party goes the other way from the second set, on his side unless Hraesvelgr
    // dives through him.
    [TestCase(-1, 1, 0, -1, -1)]
    [TestCase(1, 1, 0, -1, -1)]
    [TestCase(-1, -1, 1, -1, 1)]
    [TestCase(-1, 1, -1, 1, -1)]
    [TestCase(1, -1, -1, 1, 1)]
    public void AkhMornStartsInTheCornerAwayFromTheSecondSet(int secondX, int secondZ, int lane, int startX, int startZ)
    {
        var checkedIt = false;
        var run = ScenarioRun.Execute(typeof(DsrP6DoubleDragonsScenario), 0, 5, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (DsrP6DoubleDragonsStateOverrides)o;
                Pinned(overrides);
                overrides.SecondSetCorner = (secondX, secondZ);
                overrides.HraesvelgrLane = lane;
            },
            Probe = p =>
            {
                if (!p.Crossed(DsrP6DoubleDragonsScenario.AkhMornHits[0] - 0.05f)) return;
                foreach (var member in p.World.Party.ActiveMembers())
                {
                    Assert.That(MathF.Sign(member.Position.X), Is.EqualTo(startX));
                    Assert.That(MathF.Sign(member.Position.Z), Is.EqualTo(startZ));
                    Assert.That(MathF.Abs(member.Position.X), Is.GreaterThan(15f));
                }
                checkedIt = true;
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(checkedIt, Is.True);
    }

    // The party reads its stack and spread spots off both dragons as Wroth Flames resolves.
    [Test]
    public void BothDragonsAreBackInSightAsWrothFlamesResolves()
    {
        var checkedIt = false;
        var run = ScenarioRun.Execute(typeof(DsrP6DoubleDragonsScenario), 0, 7, new ScenarioRunOptions
        {
            Overrides = o => Pinned((DsrP6DoubleDragonsStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(DsrP6DoubleDragonsScenario.FlamesResolve)) return;
                foreach (var baseId in new[] { BNpcBaseId.NidhoggP6, BNpcBaseId.Hraesvelgr })
                    Assert.That(p.World.Children.OfType<SimEnemy>().Single(e => e.SpawnConfig.BNpcBaseId == baseId).Visible, Is.True, baseId.ToString());
                checkedIt = true;
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(checkedIt, Is.True);
    }

    [Test]
    public void NidhoggIsInSightForWrothFlames()
    {
        var checkedIt = false;
        var run = ScenarioRun.Execute(typeof(DsrP6DoubleDragonsScenario), 0, 7, new ScenarioRunOptions
        {
            Overrides = o => Pinned((DsrP6DoubleDragonsStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(DsrP6DoubleDragonsScenario.WrothFlames)) return;
                var nidhogg = p.World.Children.OfType<SimEnemy>().Single(e => e.SpawnConfig.BNpcBaseId == BNpcBaseId.NidhoggP6);
                Assert.That(nidhogg.Visible, Is.True);
                checkedIt = true;
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(checkedIt, Is.True);
    }

    [Test]
    public void TakingAkhAfahAloneKills()
        => Negative<DsrP6DoubleDragonsScenario>(RegenHealer)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(39.5f, to: new Vector2(10f, -5f))
            .ShouldKill(ActionId.AkhAfahHraesvelgrStack, RegenHealer);

    [Test]
    public void StandingUnderTheGlowingWingKills()
        => Negative<DsrP6DoubleDragonsScenario>(MeleeDpsA)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(53f, to: new Vector2(-10f, -10f))
            .ShouldKill(ActionId.HallowedWingsNorth, MeleeDpsA);

    [Test]
    public void StandingCloserThanTheTankWhenTheHeadIsDownKills()
        => Negative<DsrP6DoubleDragonsScenario>(MeleeDpsB)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(53.5f, to: new Vector2(-3f, 8f))
            .ShouldKill(ActionId.HallowedPlume, MeleeDpsB, MainTank);

    [Test]
    public void StandingInNidhoggsLaneKills()
        => Negative<DsrP6DoubleDragonsScenario>(MeleeDpsB)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(o => { Pinned(o); o.PlumesNear = false; })
            .TeleportAt(53f, to: new Vector2(10f, 15f))
            .ShouldKill(ActionId.CauterizeNidhogg, MeleeDpsB);

    [Test]
    public void TankWalkingOffTheVowPassWipes()
        => Negative<DsrP6DoubleDragonsScenario>(MainTank)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(60f, to: new Vector2(10f, -10f))
            .ShouldKill(ActionId.MortalVowPass, AllBut());

    [Test]
    public void ASecondPlayerInTheVowPassKillsBoth()
        => Negative<DsrP6DoubleDragonsScenario>(MeleeDpsA)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(60f, to: new Vector2(0f, 0.5f))
            .ShouldKill(ActionId.MortalVowPass, MeleeDpsA, MainTank);

    [Test]
    public void MissingAkhMornWipes()
        => Negative<DsrP6DoubleDragonsScenario>(CasterDps)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(78f, to: new Vector2(10f, -12f))
            .ShouldKill(ActionId.AkhMorn, AllBut());

    [Test]
    public void StandingInHraesvelgrsLaneKills()
        => Negative<DsrP6DoubleDragonsScenario>(CasterDps)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(79.4f, to: new Vector2(0f, -10f))
            .ShouldKill(ActionId.CauterizeHraesvelgr, CasterDps);

    [Test]
    public void WaitingInTheThirdCornerDiesToItsCross()
        => Negative<DsrP6DoubleDragonsScenario>(CasterDps)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(84.2f, to: new Vector2(10f, -10f))
            .ShouldKill(ActionId.FlameBlast, CasterDps);

    // An orb dies on its own Flame Blast and fades out; the later sets stay until their own.
    [Test]
    public void EachOrbGoesAwayAfterItsFlameBlast()
    {
        var firstBlast = DsrP6DoubleDragonsScenario.FlameBlastCasts[0] + DsrP6DoubleDragonsScenario.FlameBlastDelay;
        int Orbs(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>().Count(e => e.BNpcBaseId == BNpcBaseId.ScarletPrice && !e.Dead);
        Negative<DsrP6DoubleDragonsScenario>(CasterDps)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .At(firstBlast - 0.1f, p => Assert.That(Orbs(p), Is.EqualTo(9)))
            .At(firstBlast + 0.1f, p => Assert.That(Orbs(p), Is.EqualTo(6)))
            .At(firstBlast + 2.5f, p => Assert.That(p.World.Children.OfType<SimEnemy>().Count(e => e.BNpcBaseId == BNpcBaseId.ScarletPrice), Is.EqualTo(6)))
            .TeleportAt(84.2f, to: new Vector2(10f, -10f))
            .ShouldKill(ActionId.FlameBlast, CasterDps);
    }

    [Test]
    public void StandingOnTheSidesDuringHotWingKills()
        => Negative<DsrP6DoubleDragonsScenario>(MeleeDpsB)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(91f, to: new Vector2(-13f, 10f))
            .ShouldKill(ActionId.HotWingSides, MeleeDpsB);

    [Test]
    public void OverlappingSpreadsKillBoth()
        => Negative<DsrP6DoubleDragonsScenario>(MeleeDpsB)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(92.5f, to: new Vector2(-14.5f, 0f))
            .ShouldKill(ActionId.SpreadingFlames, MeleeDpsB, PhysRangedDps);

    [Test]
    public void TakingEntangledFlamesAloneKills()
        => Negative<DsrP6DoubleDragonsScenario>(CasterDps)
            .Overrides<DsrP6DoubleDragonsStateOverrides>(Pinned)
            .TeleportAt(92.5f, to: new Vector2(4f, -2.5f))
            .ShouldKill(ActionId.EntangledFlames, CasterDps);

    // OCE anchors H1, M1 and the caster; M2, R and H2 adjust. Fire on M1, H1 and the caster, so R joins H1
    // west and H2 the caster east. At the Vow the DPS go to the edges and the supports hold the middle.
    [Test]
    public void OceAnchorsHealerOneMeleeOneAndCasterThenDpsTakeTheEdgesForTheVow()
    {
        var checkedPairs = false;
        var checkedVow = false;
        var run = ScenarioRun.Execute(typeof(DsrP6DoubleDragonsScenario), Oce, 3, new ScenarioRunOptions
        {
            Overrides = o => Pinned((DsrP6DoubleDragonsStateOverrides)o),
            Probe = p =>
            {
                if (p.Crossed(DsrP6DoubleDragonsScenario.BreathsLand - 0.05f))
                {
                    Assert.That(p.Member(RegenHealer)!.Position.X, Is.LessThan(-3f));
                    Assert.That(p.Member(PhysRangedDps)!.Position.X, Is.LessThan(-3f));
                    Assert.That(p.Member(CasterDps)!.Position.X, Is.GreaterThan(3f));
                    Assert.That(p.Member(ShieldHealer)!.Position.X, Is.GreaterThan(3f));
                    checkedPairs = true;
                }
                if (p.Crossed(DsrP6DoubleDragonsScenario.VowApplied - 0.05f))
                {
                    foreach (var dps in new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps })
                        Assert.That(new Vector2(p.Member(dps)!.Position.X, p.Member(dps)!.Position.Z).Length(), Is.GreaterThan(14f), dps.ToString());
                    foreach (var support in new[] { MainTank, OffTank, RegenHealer, ShieldHealer })
                        Assert.That(MathF.Abs(p.Member(support)!.Position.X), Is.LessThan(3f), support.ToString());
                    checkedVow = true;
                }
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(checkedPairs && checkedVow, Is.True);
    }

    private static readonly Dictionary<Sign, float> LineupX = new()
    {
        [Sign.Attack1] = -20f, [Sign.Attack2] = -13.5f, [Sign.Attack3] = -7f, [Sign.Attack4] = -0.5f,
        [Sign.Ignore1] = 7.5f, [Sign.Ignore2] = 8f, [Sign.Bind1] = 17f, [Sign.Bind2] = 17.5f,
    };

    private static readonly Dictionary<Sign, ushort> DebuffUnder = new()
    {
        [Sign.Attack1] = StatusId.SpreadingFlames, [Sign.Attack2] = StatusId.SpreadingFlames,
        [Sign.Attack3] = StatusId.SpreadingFlames, [Sign.Attack4] = StatusId.SpreadingFlames,
        [Sign.Ignore1] = StatusId.EntangledFlames, [Sign.Ignore2] = 0,
        [Sign.Bind1] = StatusId.EntangledFlames, [Sign.Bind2] = 0,
    };

    // Every seat is the player's once in each eight seeds.
    [Test]
    public void AutomarkersFollowTheDebuffsAndEveryoneTakesTheSpotOfTheirMark([Range(0, 23)] int seed, [Values(NaPfAutomarkers, LpduAutomarkers)] int strat)
    {
        var debuffs = new Dictionary<PartyRole, ushort>();
        var atResolve = new Dictionary<PartyRole, float>();
        var (run, marks) = RunReadingMarks(strat, seed, (PartyRole)(seed % 8), p =>
        {
            if (p.Crossed(72f))
                foreach (var role in PerRole.All)
                    debuffs[role] = p.Member(role)!.HasStatus(StatusId.SpreadingFlames) ? StatusId.SpreadingFlames
                        : p.Member(role)!.HasStatus(StatusId.EntangledFlames) ? StatusId.EntangledFlames : (ushort)0;
            if (p.Crossed(DsrP6DoubleDragonsScenario.FlamesResolve - 0.05f))
                foreach (var role in PerRole.All) atResolve[role] = p.Member(role)!.Position.X;
        });
        Assert.That(run.Passed, run.ToString());
        var placed = marks.Where(m => m.Role != null).ToList();
        Assert.That(placed.Select(m => m.Sign), Is.EquivalentTo(LineupX.Keys));
        Assert.That(placed.Select(m => m.Role!.Value), Is.EquivalentTo(PerRole.All));
        Assert.That(placed.Select(m => m.Time), Is.All.InRange(70.09f, 73f));
        foreach (var (_, role, sign) in placed)
        {
            Assert.That(debuffs[role!.Value], Is.EqualTo(DebuffUnder[sign]), $"{role} under {sign}");
            Assert.That(atResolve[role.Value], Is.EqualTo(LineupX[sign]).Within(0.6f), $"{role} at {sign}");
        }
        Assert.That(marks.Where(m => m.Role == null && m.Time > DsrP6DoubleDragonsScenario.FlamesResolve).Select(m => m.Sign), Is.SupersetOf(LineupX.Keys));
    }

    [TestCase(NaPf)]
    [TestCase(Lpdu)]
    [TestCase(Oce)]
    public void WithoutAutomarkersNobodyIsMarked(int strat)
    {
        var (run, marks) = RunReadingMarks(strat, 3, MainTank, _ => { });
        Assert.That(run.Passed, run.ToString());
        Assert.That(marks.Where(m => m.Role != null), Is.Empty);
    }

    // Nothing is marked in the second half, so it goes on with the plain strat.
    [TestCase(NaPfAutomarkers, NaPf)]
    [TestCase(LpduAutomarkers, Lpdu)]
    public void TheSecondHalfCarriesOnWithThePlainStrat(int automarkers, int plain)
    {
        var firstHalf = new DsrP6DoubleDragonsScenario();
        var next = new DsrP6CauterizeScenario();
        Assert.That(firstHalf.AiStrats[automarkers].Name, Is.EqualTo(firstHalf.AiStrats[plain].Name + " (automarkers)"));
        var strat = FightChain.StratFor(next, firstHalf.AiStrats[automarkers]);
        Assert.That(next.AiStrats[strat!.Value].Name, Is.EqualTo(firstHalf.AiStrats[plain].Name));
    }

    [Test]
    public void AutomarkersPlayTheWholePhase()
    {
        var started = new List<string>();
        var run = ScenarioRun.Execute(typeof(DsrP6DoubleDragonsScenario), NaPfAutomarkers, 4,
            new ScenarioRunOptions { WholePhase = true, Started = s => started.Add(s.Name) });
        Assert.That(run.Passed, run.ToString());
        Assert.That(started, Has.Count.EqualTo(2));
    }

    private static (ScenarioRun Run, List<(float Time, PartyRole? Role, Sign Sign)> Marks) RunReadingMarks(int strat, int seed, PartyRole player, Action<ScenarioProbe> probe)
    {
        var ids = new Dictionary<uint, PartyRole>();
        var marks = new List<(float, PartyRole?, Sign)>();
        var run = ScenarioRun.Execute(typeof(DsrP6DoubleDragonsScenario), strat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            Probe = p =>
            {
                if (p.Crossed(1f))
                    foreach (var role in PerRole.All) ids[p.Member(role)!.GameObjectId.ObjectId] = role;
                probe(p);
            },
            Finished = fake =>
            {
                foreach (var row in fake.Timeline.Rows.Where(r => r["kind"] == "ac_target" && r["id"] == "0x1F6"))
                {
                    PartyRole? role = row["target"] == "" ? null : ids[uint.Parse(row["target"], System.Globalization.NumberStyles.HexNumber)];
                    marks.Add((SimTimeline.Time(row), role, (Sign)Convert.ToUInt32(row["p"].Split(',')[0], 16)));
                }
            },
        });
        return (run, marks);
    }
}
