using System;
using AsuMech.Core.Game.Party;
using static AsuMech.Core.Game.Party.PartyRole;
using System.Numerics;
using System.Linq;
using AsuMech.Core.SimObjects;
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
}
