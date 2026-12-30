using System;
using AsuMech.Core.Game.Party;
using static AsuMech.Core.Game.Party.PartyRole;
using System.Numerics;
using System.Linq;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Uwu.P1Garuda;
using static AsuMech.Scenarios.Uwu.UwuConstants;

namespace AsuMech.Tests;

public class UwuP1GarudaScenarioTests
{
    [Test]
    public void TheFirstPlumesAreUpTwoSecondsBeforeTheSecondSlipstream()
    {
        var plumes = 0;
        ScenarioRun.Execute(typeof(UwuP1GarudaScenario), 0, 1234, new ScenarioRunOptions
        {
            StopAt = 19f,
            WriteArtifactsOnFailure = false,
            Probe = probe =>
            {
                if (!probe.Crossed(18.7f)) return;
                plumes = probe.World.Children.OfType<SimEnemy>()
                    .Count(e => e.SpawnConfig.BNpcBaseId is BNpcBaseId.SatinPlume or BNpcBaseId.SpinyPlume);
            },
        });

        Assert.That(plumes, Is.EqualTo(5));
    }

    private const int Lpdu = 1;

    [Test]
    public void LpduTakesTheOpeningSongSouthThroughThePartyBehindTheOffTank([Values(RegenHealer, ShieldHealer)] PartyRole marked)
    {
        Vector3 song = default, offTank = default;
        var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Lpdu, 1234, new ScenarioRunOptions
        {
            StopAt = 10.5f,
            Overrides = o => ((UwuP1GarudaStateOverrides)o).MistralSongTarget = marked,
            Probe = probe =>
            {
                if (!probe.Crossed(10.2f)) return;
                (song, offTank) = (probe.Member(marked)!.Position, probe.Member(OffTank)!.Position);
            },
        });

        Assert.That(run.Deaths, Is.Empty);
        Assert.That(song.Z, Is.GreaterThan(7f));
        Assert.That(MathF.Abs(song.X), Is.LessThan(1f));
        Assert.That(offTank.Z, Is.InRange(1f, 3f));
    }

    [Test]
    public void LpduHoldsGarudaSouthFacingEastForTheFirstDownburst()
    {
        SimEnemy? garuda = null;
        Vector3 at = default;
        var facing = 0f;
        ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Lpdu, 1234, new ScenarioRunOptions
        {
            StopAt = 27f,
            Probe = probe =>
            {
                garuda ??= probe.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.SpawnConfig.BNpcBaseId == BNpcBaseId.Garuda);
                if (probe.Crossed(26.5f)) (at, facing) = (garuda!.Position, garuda.Rotation);
            },
        });

        Assert.That(at.Z, Is.GreaterThan(9f));
        Assert.That(MathF.Abs(at.X), Is.LessThan(1f));
        Assert.That(facing, Is.EqualTo(MathF.PI / 2f).Within(0.3f), "facing east");
    }

    [TestCase(0f, 90f, 0f, 90f)]
    [TestCase(0f, 180f, 0f, 180f)]
    [TestCase(0f, 270f, 0f, 270f)]
    [TestCase(90f, 180f, 90f, 180f)]
    [TestCase(90f, 270f, 270f, 90f)]
    [TestCase(180f, 270f, 270f, 180f)]
    public void LpduSendsTheMainTankNorthOrWestAndTheOffTankSouthOrEast(float oneSister, float otherSister, float mainTank, float offTank)
    {
        foreach (var (suparna, chirada) in new[] { (oneSister, otherSister), (otherSister, oneSister) })
        {
            (float Main, float Off) nearest = default;
            var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Lpdu, 1234, new ScenarioRunOptions
            {
                StopAt = 100f,
                Overrides = o =>
                {
                    ((UwuP1GarudaStateOverrides)o).SuparnaSongBearing = suparna;
                    ((UwuP1GarudaStateOverrides)o).ChiradaSongBearing = chirada;
                },
                Probe = probe =>
                {
                    if (probe.Crossed(99f)) nearest = (Closest(probe.Member(MainTank)!), Closest(probe.Member(OffTank)!));
                },
            });
            Assert.That(run.Deaths, Is.Empty);
            Assert.That(nearest, Is.EqualTo((mainTank, offTank)));
        }

        float Closest(SimCharacter tank) => new[] { oneSister, otherSister }
            .MinBy(bearing => Vector3.Distance(tank.Position, UwuP1GarudaState.AtBearing(bearing, UwuP1GarudaState.SongSpotRadius)));
    }

    [Test]
    public void LpduGivesTheEastTetherToTheOffTankAndTheWestOneToTheCaster([Range(0, 9)] int seed)
    {
        PartyRole? west = null, east = null;
        var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Lpdu, seed, new ScenarioRunOptions
        {
            StopAt = 125f,
            Probe = probe =>
            {
                if (!probe.Crossed(124.5f)) return;
                var state = ((UwuP1GarudaScenario)probe.Game.ActiveScenario!).LastState!;
                west = (state.SuparnaMesohigh?.B as ISimPartyMember)?.Role;
                east = (state.ChiradaMesohigh?.B as ISimPartyMember)?.Role;
            },
        });

        Assert.That(run.Deaths, Is.Empty);
        Assert.That((west, east), Is.EqualTo(((PartyRole?)CasterDps, (PartyRole?)OffTank)));
    }

    private const int Kr = 2;

    [Test]
    public void KrTakesTheOpeningSongWestBehindTheOffTank([Values(RegenHealer, ShieldHealer)] PartyRole marked)
    {
        Vector3 song = default, offTank = default;
        var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Kr, 1234, new ScenarioRunOptions
        {
            StopAt = 10.5f,
            Overrides = o => ((UwuP1GarudaStateOverrides)o).MistralSongTarget = marked,
            Probe = probe =>
            {
                if (!probe.Crossed(10.2f)) return;
                (song, offTank) = (probe.Member(marked)!.Position, probe.Member(OffTank)!.Position);
            },
        });

        Assert.That(run.Deaths, Is.Empty);
        Assert.That(song.X, Is.LessThan(-11f));
        Assert.That(offTank.X, Is.InRange(-9f, -7f));
        Assert.That(MathF.Max(MathF.Abs(song.Z), MathF.Abs(offTank.Z)), Is.LessThan(1f));
    }

    [Test]
    public void KrMarkedHealerDiesToTheSongWithoutTheOffTankInFront()
    {
        var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Kr, 1234, new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            StopAt = 11f,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((UwuP1GarudaStateOverrides)o).MistralSongTarget = RegenHealer,
            Takeovers = [new Takeover(9f, new Vector2(-8f, 8f))],
        });
        Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Is.EqualTo(new[] { (RegenHealer, (uint?)ActionId.MistralSongBoss) }));
    }

    [TestCase(0, -1)]
    [TestCase(Lpdu, -1)]
    [TestCase(Kr, 1)]
    public void TheSpinyPlumeDiesOnTheStratsSide(int strat, int side)
    {
        var at = Vector3.Zero;
        var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), strat, 1234, new ScenarioRunOptions
        {
            StopAt = 45f,
            Probe = probe =>
            {
                if (probe.Crossed(41f)) at = probe.World.Children.OfType<SimEnemy>().Single(e => e.IsActive && e.SpawnConfig.BNpcBaseId == BNpcBaseId.SpinyPlume).Position;
            },
        });
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(at.X * side, Is.InRange(6.5f, 8f));
    }

    [Test]
    public void KrPartyEntersTheBubbleBeforeTheOffTankAndTheFirstMeleeCleansesBeforeTheSecond()
    {
        var entered = new List<(PartyRole Role, float At)>();
        Vector3? bubble = null;
        var charges = 0;
        var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Kr, 1234, new ScenarioRunOptions
        {
            StopAt = 66f,
            Probe = probe =>
            {
                if (probe.Crossed(41f)) bubble = probe.World.Children.OfType<SimEnemy>().Single(e => e.IsActive && e.SpawnConfig.BNpcBaseId == BNpcBaseId.SpinyPlume).Position;
                if (bubble is not { } at || probe.Time < 43.45f) return;
                var from = probe.Time < 53f ? 0f : 53f;
                foreach (var role in PerRole.All)
                    if (Vector3.Distance(probe.Member(role)!.Position, at) < UwuP1GarudaState.BubbleRadius && !entered.Any(e => e.Role == role && e.At >= from))
                        entered.Add((role, probe.Time));
                if (probe.Crossed(65f))
                    charges = probe.World.Children.OfType<SimEnemy>().First(e => e.SpawnConfig.BNpcBaseId == BNpcBaseId.Garuda).FindStatus(StatusId.AetheriallyCharged)?.Stacks ?? 0;
            },
        });

        Assert.That(run.Deaths, Is.Empty);
        Assert.That(entered.Where(e => e.At < 53f).MaxBy(e => e.At).Role, Is.EqualTo(OffTank));
        Assert.That(entered.Where(e => e.At >= 57f).Select(e => e.Role), Is.EqualTo(new[] { MeleeDpsA, MeleeDpsB }));
        Assert.That(charges, Is.EqualTo(3));
    }

    [Test]
    public void KrMeleeWhoSkipsSteppingOutLeavesGarudaACharge()
    {
        var withoutHim = ChargesAt65(new Takeover(47f, new Vector2(5.8f, 5f)));
        Assert.That((ChargesAt65(), withoutHim), Is.EqualTo((3, 2)));

        static int ChargesAt65(params Takeover[] takeovers)
        {
            var charges = 0;
            ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Kr, 1234, new ScenarioRunOptions
            {
                PlayerRole = MeleeDpsA,
                StopAt = 66f,
                WriteArtifactsOnFailure = false,
                Takeovers = takeovers,
                Probe = probe =>
                {
                    if (probe.Crossed(65f))
                        charges = probe.World.Children.OfType<SimEnemy>().First(e => e.SpawnConfig.BNpcBaseId == BNpcBaseId.Garuda).FindStatus(StatusId.AetheriallyCharged)?.Stacks ?? 0;
                },
            });
            return charges;
        }
    }

    [TestCase(0f, 90f, 90f, 0f)]
    [TestCase(0f, 180f, 180f, 0f)]
    [TestCase(0f, 270f, 0f, 270f)]
    [TestCase(90f, 180f, 90f, 180f)]
    [TestCase(90f, 270f, 90f, 270f)]
    [TestCase(180f, 270f, 180f, 270f)]
    public void KrHoldsGarudaSouthEastAndTheMainTankTakesEastSouthNorthWestInThatOrder(float oneSister, float otherSister, float mainTank, float offTank)
    {
        foreach (var (suparna, chirada) in new[] { (oneSister, otherSister), (otherSister, oneSister) })
        {
            (float Main, float Off) nearest = default;
            Vector3 garuda = default, party = default;
            var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Kr, 1234, new ScenarioRunOptions
            {
                StopAt = 112f,
                Overrides = o =>
                {
                    ((UwuP1GarudaStateOverrides)o).SuparnaSongBearing = suparna;
                    ((UwuP1GarudaStateOverrides)o).ChiradaSongBearing = chirada;
                },
                Probe = probe =>
                {
                    if (!probe.Crossed(99f)) return;
                    nearest = (Closest(probe.Member(MainTank)!), Closest(probe.Member(OffTank)!));
                    garuda = probe.World.Children.OfType<SimEnemy>().First(e => e.SpawnConfig.BNpcBaseId == BNpcBaseId.Garuda).Position;
                    party = probe.Member(RegenHealer)!.Position;
                },
            });
            Assert.That(run.Deaths, Is.Empty);
            Assert.That(nearest, Is.EqualTo((mainTank, offTank)));
            Assert.That((garuda.X, garuda.Z), Is.EqualTo((9f, 9f)).Within(0.5f));
            Assert.That(party.Length(), Is.LessThan(2f));
        }

        float Closest(SimCharacter tank) => new[] { oneSister, otherSister }
            .MinBy(bearing => Vector3.Distance(tank.Position, UwuP1GarudaState.AtBearing(bearing, UwuP1GarudaState.SongSpotRadius)));
    }

    [Test]
    public void KrStayingUnderTheTornadoWhereTheSongWasTakenDies()
        => NegativeRun.Negative<UwuP1GarudaScenario>(OffTank, Kr)
            .TeleportAt(15.8f, to: new Vector2(-8f, 0f))
            .ShouldKill(ActionId.GreatWhirlwind, OffTank);
}
