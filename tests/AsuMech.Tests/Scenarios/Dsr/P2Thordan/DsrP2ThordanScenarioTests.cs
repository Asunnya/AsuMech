using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Dsr.P2Thordan;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
public class DsrP2ThordanScenarioTests
{
    private static readonly AsuMech.Core.Game.Party.PartyRole[] Everyone =
        [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    [Test]
    public void BroadSwingCutsRightLeftBackOrLeftRightBack()
    {
        Assert.That(DsrP2ThordanScenario.BroadSwingOffset(true, 0), Is.EqualTo(-MathF.PI / 3f));
        Assert.That(DsrP2ThordanScenario.BroadSwingOffset(true, 1), Is.EqualTo(MathF.PI / 3f));
        Assert.That(DsrP2ThordanScenario.BroadSwingOffset(false, 0), Is.EqualTo(MathF.PI / 3f));
        Assert.That(DsrP2ThordanScenario.BroadSwingOffset(false, 2), Is.EqualTo(MathF.PI));
    }

    [Test]
    public void TheMeteorsTabPlaysOnlyTheMeteorsAndTheBotsClearThem([Values(1, 2, 3)] int seed)
    {
        float? firstTick = null;
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => ((DsrP2ThordanStateOverrides)o).Practice = DsrP2Practice.Meteors,
            Probe = p => firstTick ??= p.Game.World.Events.Elapsed,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(firstTick, Is.GreaterThanOrEqualTo(119.67f));
        Assert.That(run.Elapsed, Is.LessThan(160f));
    }

    [Test]
    public void StandingStillInTheStackDiesToMercyConcealed()
        => Negative<DsrP2ThordanScenario>(MeleeDpsA)
            .TeleportAt(13f, to: new Vector2(0f, 6f))
            .ShouldKill(ActionId.AscalonsMercyConcealedCone, MeleeDpsA);

    [Test]
    public void SharingALightningCircleKillsBoth()
        => Negative<DsrP2ThordanScenario>(MainTank)
            .Overrides<DsrP2ThordanStateOverrides>(o =>
            {
                o.SafeLineBearing = 0f;
                o.GuerriqueBearing = 90f;
            })
            .TeleportAt(43f, to: new Vector2(0f, -11.8f))
            .ShouldKill(ActionId.LightningStormHit, MainTank, OffTank);

    [Test]
    public void StandingOnGuerriqueDiesToTheFirstHeavyImpact()
        => Negative<DsrP2ThordanScenario>(CasterDps)
            .Overrides<DsrP2ThordanStateOverrides>(o =>
            {
                o.SafeLineBearing = 90f;
                o.GuerriqueBearing = 90f;
            })
            .TeleportAt(44f, to: new Vector2(12.8f, 0f))
            .ShouldKill(ActionId.HeavyImpact, CasterDps);

    [Test]
    public void TakingTheOneSwordPlungeAloneIsLethal()
        => Negative<DsrP2ThordanScenario>(MeleeDpsA)
            .Overrides<DsrP2ThordanStateOverrides>(o =>
            {
                o.SanctityClockwise = true;
                o.DarkKnightBearing = 45f;
                o.FirstPlungeTarget = MeleeDpsA;
                o.SecondPlungeTarget = OffTank;
            })
            .TeleportAt(112f, to: Flat(AtBearing(147f, 20f)))
            .ShouldKill(ActionId.SacredSever, MeleeDpsA);

    [Test]
    public void DroppingMeteorsOnTheSameSpotSetsOffHolyImpact()
        => Negative<DsrP2ThordanScenario>(MeleeDpsA)
            .Overrides<DsrP2ThordanStateOverrides>(o => o.MeteorTargets = [MeleeDpsA, MeleeDpsB])
            .TeleportAt(137f, to: new Vector2(0f, -19f))
            .ShouldKill(ActionId.HolyImpact, Everyone);

    [Test]
    public void MissingTheKnockbackIntoTheLastTowersWipes()
        => Negative<DsrP2ThordanScenario>(RegenHealer)
            .Overrides<DsrP2ThordanStateOverrides>(o => o.MeteorTargets = [MeleeDpsA, MeleeDpsB])
            .TeleportAt(140f, to: Flat(AtBearing(22.5f, 1f)))
            .ShouldKill(ActionId.EternalConviction, Everyone);

    [Test]
    public void StandingInAnotherDefamationKillsBothDefamationTargets()
        => Negative<DsrP2ThordanScenario>(RegenHealer)
            .Overrides<DsrP2ThordanStateOverrides>(o =>
            {
                o.ThordanBearing = 0f;
                o.Defamations = [RegenHealer, ShieldHealer, MeleeDpsA];
            })
            .TeleportAt(59f, to: new Vector2(0f, 20f))
            .ShouldKill(ActionId.SkywardLeap, RegenHealer, ShieldHealer);

    [Test]
    public void WalkingIntoAFirePuddleBleedsOut()
        => Negative<DsrP2ThordanScenario>(CasterDps)
            .Overrides<DsrP2ThordanStateOverrides>(o => o.MeteorTargets = [MainTank, OffTank])
            .TeleportAt(140f, to: Flat(AtBearing(45f, 12f)))
            .ShouldKill(ActionId.HeavensStakeCircle, CasterDps);

    [Test]
    public void StayingInTheIcePuddleAsItSettlesBleedsOut()
        => Negative<DsrP2ThordanScenario>(CasterDps)
            .Overrides<DsrP2ThordanStateOverrides>(o => o.MeteorTargets = [MainTank, OffTank])
            .TeleportAt(136.77f, to: Flat(AtBearing(180f, 10f)))
            .ShouldKill(ActionId.HiemalStormHit, CasterDps);

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);

    // Who stands within 10y of the centre is pushed unless knockback immunity covers them.
    [Test]
    public void FaithUnmovingSparesWhoeverCarriesKnockbackImmunity()
    {
        const float faithUnmoving = 146.97f;
        var moves = new ForcedMoves();
        var near = new List<AsuMech.Core.Game.Party.PartyRole>();
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = faithUnmoving + 1f,
            Probe = p =>
            {
                if (!p.Crossed(faithUnmoving - 0.05f)) return;
                moves.Watch(p);
                near.AddRange(Everyone.Where(r => p.Member(r) is { } m && new Vector2(m.Position.X, m.Position.Z).Length() < 9.5f));
                foreach (var role in near.Skip(1)) p.Member(role)!.AddStatus(AsuMech.Core.UserActions.KnockbackImmunity.InnerStrength, 6f);
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(near, Has.Count.GreaterThanOrEqualTo(2), "members in the knockback's reach");
        Assert.Multiple(() =>
        {
            Assert.That(moves.Moved(near[0], faithUnmoving - 0.1f, faithUnmoving + 0.5f), Is.True, $"{near[0]} has no immunity");
            foreach (var role in near.Skip(1))
                Assert.That(moves.Moved(role, faithUnmoving - 0.1f, faithUnmoving + 0.5f), Is.False, $"{role} is immune");
        });
    }

    private const int Oce = 1;
    private const int Lpdu = 2;

    // LPDU spread: tanks on the wall with their healer inside; the other strats have it the other way round.
    [TestCase(Lpdu, MainTank, RegenHealer)]
    [TestCase(Lpdu, OffTank, ShieldHealer)]
    [TestCase(0, RegenHealer, MainTank)]
    public void OneSupportOfEachLightPartyTakesTheWallInTheLightningSpread(int strat, AsuMech.Core.Game.Party.PartyRole wall, AsuMech.Core.Game.Party.PartyRole inside)
    {
        var seen = false;
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), strat, 5, new ScenarioRunOptions
        {
            StopAt = 46f,
            Probe = p =>
            {
                if (!p.Crossed(44.5f)) return;
                seen = true;
                Assert.That(Flat(p.Member(wall)!.Position).Length(), Is.GreaterThan(18.5f));
                Assert.That(Flat(p.Member(inside)!.Position).Length(), Is.LessThan(14.5f));
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(seen, Is.True);
    }

    // Facing Thordan the LPDU main tank grabs the left knight and crosses to his right, the off tank mirrors him.
    [Test]
    public void LpduMainTankCrossesFromTheKnightLeftOfThordanToHisRight([Values(1, 2, 3)] int seed)
    {
        var seen = 0;
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), Lpdu, seed, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => ((DsrP2ThordanStateOverrides)o).ThordanBearing = 0f,
            Probe = p =>
            {
                if (p.Crossed(56.9f))
                {
                    Assert.That(p.Member(MainTank)!.Position.X, Is.LessThan(-5f));
                    Assert.That(p.Member(OffTank)!.Position.X, Is.GreaterThan(5f));
                    seen++;
                }
                if (p.Crossed(61.8f))
                {
                    Assert.That(p.Member(MainTank)!.Position.X, Is.GreaterThan(3f));
                    Assert.That(p.Member(MainTank)!.Position.Z, Is.LessThan(-15f));
                    Assert.That(p.Member(OffTank)!.Position.X, Is.LessThan(-3f));
                    seen++;
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.EqualTo(2));
    }

    // The tanks pick by side, facing Thordan, whichever knight stands there: NAUR's main tank the right one, the others' the left, unless the setting picks.
    [Test]
    public void TanksTakeTheKnightOnTheirSideAndCrossWhereverThordanLands(
        [Values(0, Oce, Lpdu)] int strat, [Values(null, KnightSide.Left, KnightSide.Right)] KnightSide? choice, [Values(0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f)] float thordan)
    {
        var mainTankRight = choice is { } side ? side == KnightSide.Right : strat == 0;
        var (rightTank, leftTank) = mainTankRight ? (MainTank, OffTank) : (OffTank, MainTank);
        var seen = 0;
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), strat, 11, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => (((DsrP2ThordanStateOverrides)o).ThordanBearing, ((DsrP2ThordanStateOverrides)o).MainTankKnight) = (thordan, choice),
            Probe = p =>
            {
                float RightOfThordan(System.Numerics.Vector3 at) => Vector2.Dot(Flat(at), Flat(AtBearing(thordan + 90f, 1f)));
                if (p.Crossed(56.7f))
                {
                    var adelphel = p.World.Children.OfType<SimEnemy>().Single(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.Adelphel);
                    Assert.That(RightOfThordan(adelphel.Position), thordan is 90f or 180f ? Is.LessThan(-5f) : Is.GreaterThan(5f));
                    Assert.That(RightOfThordan(p.Member(rightTank)!.Position), Is.GreaterThan(5f));
                    Assert.That(RightOfThordan(p.Member(leftTank)!.Position), Is.LessThan(-5f));
                    seen++;
                }
                if (p.Crossed(61.8f))
                {
                    var bashes = p.World.Children.OfType<SimTether>().Where(t => t.IsActive && t.TetherId == TetherId.HolyShieldBash).ToList();
                    Assert.That(bashes.Select(t => t.B), Is.EquivalentTo(new[] { p.Member(rightTank), p.Member(leftTank) }));
                    Assert.That(RightOfThordan(bashes.Single(t => t.B == p.Member(rightTank)).A!.Position), Is.GreaterThan(5f));
                    Assert.That(RightOfThordan(p.Member(rightTank)!.Position), Is.LessThan(-3f));
                    Assert.That(RightOfThordan(p.Member(leftTank)!.Position), Is.GreaterThan(3f));
                    seen++;
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.EqualTo(2));
    }

    private sealed class Orders : AsuMech.Core.Game.Ai.IPlayerGuidanceSink
    {
        public readonly List<AsuMech.Core.Game.Ai.GuidanceOrder> Seen = [];
        public void OnMove(AsuMech.Core.Game.Ai.GuidanceOrder order) => Seen.Add(order);
    }

    // The lesson judges the player against the bot's spot, so it has to follow the chosen side too.
    [Test]
    public void TheLessonSendsAPlayerTankToTheChosenSide(
        [Values(0, Oce, Lpdu)] int strat, [Values] KnightSide choice, [Values(MainTank, OffTank)] AsuMech.Core.Game.Party.PartyRole tank, [Values(90f, 270f)] float thordan)
    {
        var orders = new Orders();
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), strat, 11, new ScenarioRunOptions
        {
            PlayerRole = tank,
            StopAt = 62f,
            Overrides = o => (((DsrP2ThordanStateOverrides)o).ThordanBearing, ((DsrP2ThordanStateOverrides)o).MainTankKnight) = (thordan, choice),
            Probe = p => p.World.Guidance ??= orders,
        });
        Assert.That(run.Passed, run.ToString);
        float RightOfThordan(float time) => Vector2.Dot(Flat(orders.Seen.Single(o => MathF.Abs(o.Key.Time - time) < 0.01f).Target), Flat(AtBearing(thordan + 90f, 1f)));
        var takesRight = choice == KnightSide.Right == (tank == MainTank);
        Assert.That(RightOfThordan(53.0f), takesRight ? Is.GreaterThan(5f) : Is.LessThan(-5f));
        Assert.That(RightOfThordan(strat == Lpdu ? 57.3f : 57.7f), takesRight ? Is.LessThan(-3f) : Is.GreaterThan(3f));
    }

    [Test]
    public void EverySeatClearsStrengthWithTheKnightsOnEitherSide(
        [Values(0, Oce, Lpdu)] int strat, [Values(null, KnightSide.Left, KnightSide.Right)] KnightSide? choice,
        [Values] AsuMech.Core.Game.Party.PartyRole seat, [Values(90f, 180f, 270f)] float thordan)
    {
        foreach (var seed in Enumerable.Range(100, 3))
        {
            var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), strat, seed, new ScenarioRunOptions
            {
                PlayerRole = seat,
                StopAt = 74f,
                Overrides = o => (((DsrP2ThordanStateOverrides)o).ThordanBearing, ((DsrP2ThordanStateOverrides)o).MainTankKnight) = (thordan, choice),
            });
            Assert.That(run.Passed, run.ToString);
        }
    }

    [Test]
    public void KeepingTheTetherShortKillsTheTankAndTheSoakerBehindThemWithTheKnightsOnEitherSide([Values(90f, 270f)] float thordan)
        => Negative<DsrP2ThordanScenario>(MainTank)
            .Overrides<DsrP2ThordanStateOverrides>(o => (o.ThordanBearing, o.MainTankKnight, o.Defamations) = (thordan, KnightSide.Left, [RegenHealer, ShieldHealer, MeleeDpsA]))
            .TeleportAt(59.5f, to: Flat(AtBearing(thordan - 55f, 10f)))
            .ShouldKill(ActionId.HolyBladedance, MainTank, MeleeDpsB);

    [Test]
    public void ATankLeftWithBothTethersDiesToTheTwoCharges([Values(90f, 270f)] float thordan)
        => Negative<DsrP2ThordanScenario>(MainTank)
            .Overrides<DsrP2ThordanStateOverrides>(o => (o.ThordanBearing, o.MainTankKnight) = (thordan, KnightSide.Left))
            .TeleportAt(56.5f, to: Flat(AtBearing(thordan + 17f, 20f)))
            .At(61.8f, p => Assert.That(p.World.Children.OfType<SimTether>().Where(t => t.IsActive && t.TetherId == TetherId.HolyShieldBash).Select(t => t.B),
                Is.EqualTo(new[] { p.Member(OffTank), p.Member(OffTank) })))
            .ShouldKill(ActionId.HolyShieldBash, OffTank);

    private static PartyRole?[] ShieldBashHolders(ScenarioProbe p)
        => [.. p.World.Children.OfType<SimTether>().Where(t => t.IsActive && t.TetherId == TetherId.HolyShieldBash).Select(t => (t.B as ISimPartyMember)?.Role).Order()];

    // The off tank ends up with both; the main tank steps into their own knight's beam and takes it back.
    [Test]
    public void ATankTakesOneTetherBackFromTheTankHoldingBoth([Values(90f, 270f)] float thordan)
    {
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), 0, 11, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 74f,
            Overrides = o => (((DsrP2ThordanStateOverrides)o).ThordanBearing, ((DsrP2ThordanStateOverrides)o).MainTankKnight) = (thordan, KnightSide.Left),
            Takeovers = [new Takeover(56.5f, Flat(AtBearing(thordan + 17f, 20f)))],
            Probe = p =>
            {
                if (p.Crossed(60.9f))
                {
                    Assert.That(ShieldBashHolders(p), Is.EqualTo(new PartyRole?[] { OffTank, OffTank }));
                    var mine = p.World.Children.OfType<SimTether>().Where(t => t.IsActive && t.TetherId == TetherId.HolyShieldBash)
                        .MaxBy(t => Vector3.Distance(t.A!.Position, p.Member(MainTank)!.Position))!;
                    p.Member(MainTank)!.SetPosition(new Placement(Vector3.Lerp(mine.A!.Position, mine.B!.Position, 0.3f), 0f));
                }
                if (p.Crossed(61.2f)) p.Member(MainTank)!.SetPosition(new Placement(AtBearing(thordan + 17f, 20f), 0f));
                if (p.Crossed(61.8f)) Assert.That(ShieldBashHolders(p), Is.EqualTo(new PartyRole?[] { MainTank, OffTank }));
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    // The player takes the bot's tether too: the bot comes back for it.
    [Test]
    public void ABotTankLeftWithoutATetherFetchesTheirs([Values(0, Oce, Lpdu)] int strat, [Values(90f, 270f)] float thordan)
    {
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), strat, 11, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 74f,
            Overrides = o => (((DsrP2ThordanStateOverrides)o).ThordanBearing, ((DsrP2ThordanStateOverrides)o).MainTankKnight) = (thordan, KnightSide.Left),
            Probe = p =>
            {
                if (p.Time is > 56.6f and < 58f) p.Member(OffTank)!.SetPosition(new Placement(AtBearing(thordan + 120f, 14f), 0f));
                if (p.Crossed(56.9f)) p.Member(MainTank)!.SetPosition(new Placement(AtBearing(thordan, 17f), 0f));
                if (p.Crossed(57.0f)) p.Member(MainTank)!.SetPosition(new Placement(AtBearing(thordan, 17f), 0f));
                if (p.Crossed(61.8f)) Assert.That(ShieldBashHolders(p), Is.EqualTo(new PartyRole?[] { MainTank, OffTank }));
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void StandingInTheChargeAtATankIsLethal([Values(90f, 270f)] float thordan)
        => Negative<DsrP2ThordanScenario>(PhysRangedDps)
            .Overrides<DsrP2ThordanStateOverrides>(o => (o.ThordanBearing, o.Defamations) = (thordan, [RegenHealer, ShieldHealer, MeleeDpsA]))
            .TeleportAt(60f, to: Flat(AtBearing(thordan + 23f, 17f)))
            .ShouldKill(ActionId.HolyShieldBash, PhysRangedDps);

    // LPDU walks each light party in along the safe line behind the rings, together for the Mercy bait, then a
    // quarter-ish turn clockwise.
    [Test]
    public void LpduBaitsMercyTogetherNearTheCentreAndRotatesClockwise([Values(0f, 90f, 180f, 270f)] float guerrique, [Values(0f, 45f)] float safeLine)
    {
        var bait = new Dictionary<AsuMech.Core.Game.Party.PartyRole, Vector2>();
        var seen = false;
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), Lpdu, 6, new ScenarioRunOptions
        {
            StopAt = 53f,
            Overrides = o => (((DsrP2ThordanStateOverrides)o).GuerriqueBearing, ((DsrP2ThordanStateOverrides)o).SafeLineBearing) = (guerrique, safeLine),
            Probe = p =>
            {
                if (p.Crossed(50.1f))
                    foreach (var role in Everyone)
                    {
                        bait[role] = Flat(p.Member(role)!.Position);
                        Assert.That(bait[role].Length(), Is.LessThan(5f), role.ToString());
                    }
                if (!p.Crossed(51.9f)) return;
                seen = true;
                foreach (var role in Everyone)
                {
                    var at = Flat(p.Member(role)!.Position);
                    var turned = MathF.Atan2(bait[role].X * at.Y - bait[role].Y * at.X, Vector2.Dot(bait[role], at)) * 180f / MathF.PI;
                    Assert.That(turned, Is.InRange(40f, 70f), role.ToString());
                }
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(seen, Is.True);
    }

    [Test]
    public void LpduLightPartyOneAlwaysGoesAwayAndOnlyRolePartnersSwap()
    {
        foreach (var one in Everyone)
            foreach (var two in Everyone.Where(r => r != one))
            {
                var away = DsrP2ThordanAi.LightPartyOneAwaySwappingByRole(one, two);
                Assert.That(away, Has.Count.EqualTo(4).And.Contains(one).And.Not.Contains(two), $"{one} {two}");
                foreach (var stranger in away.Where(r => !DsrP2ThordanState.InLightPartyOne(r)))
                    Assert.That(new[] { one, DsrP2ThordanState.Partner(two) }, Does.Contain(stranger), $"{one} {two}");
            }
        Assert.That(DsrP2ThordanAi.LightPartyOneAwaySwappingByRole(OffTank, RegenHealer), Is.EquivalentTo(new[] { OffTank, ShieldHealer, MeleeDpsA, PhysRangedDps }));
        Assert.That(DsrP2ThordanAi.LightPartyOneAwaySwappingByRole(MainTank, ShieldHealer), Is.EquivalentTo(DsrP2ThordanState.LightPartyOne));
    }

    [Test]
    public void OceAndLpduSwapByRoleWithTheSwordsOnTheWrongLightParties([Values(Oce, Lpdu)] int strat, [Values(OffTank, MeleeDpsB)] AsuMech.Core.Game.Party.PartyRole one)
    {
        var two = one == OffTank ? ShieldHealer : MainTank;
        var seen = false;
        var run = ScenarioRun.Execute(typeof(DsrP2ThordanScenario), strat, 4, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var s = (DsrP2ThordanStateOverrides)o;
                (s.FirstPlungeTarget, s.SecondPlungeTarget, s.DarkKnightBearing) = (one, two, 45f);
            },
            Probe = p =>
            {
                if (!p.Crossed(113f)) return;
                seen = true;
                foreach (var role in DsrP2ThordanAi.LightPartyOneAwaySwappingByRole(one, two))
                    Assert.That(p.Member(role)!.Position.X, Is.LessThan(0f), role.ToString());
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.True);
    }
}
