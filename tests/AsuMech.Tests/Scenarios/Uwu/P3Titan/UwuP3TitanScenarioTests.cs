using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Uwu.P3Titan;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Uwu.UwuConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class UwuP3TitanScenarioTests
{
    [Test]
    public void StandingBesideTitanDiesToTheLandingGeocrush()
        => Negative<UwuP3TitanScenario>(MeleeDpsA)
            .TeleportAt(4.5f, to: new Vector2(0f, 3f))
            .ShouldKill(ActionId.GeocrushLanding, MeleeDpsA);

    [Test]
    public void StayingInTheMiddleDiesToTheJumpGeocrush()
        => Negative<UwuP3TitanScenario>(RegenHealer)
            .TeleportAt(34f, to: Vector2.Zero)
            .ShouldKill(ActionId.GeocrushJump, RegenHealer);

    [TestCase(24.6f, ActionId.WeightOfTheLand)]
    [TestCase(48.7f, ActionId.LandslideLine)]
    public void HelperCastsShowTheirOmensWhileTheirCastersAreStillArriving(float at, uint actionId)
    {
        var casting = 0;
        ScenarioRun.Execute(typeof(UwuP3TitanScenario), 0, 1234, new ScenarioRunOptions
        {
            PacketSpawnFrames = (2, 5),
            StopAt = at + 0.5f,
            WriteArtifactsOnFailure = false,
            Probe = probe =>
            {
                if (!probe.Crossed(at)) return;
                casting = probe.World.Children.OfType<SimEnemy>().Count(e => e.IsCasting && e.CastActionId == actionId);
            },
        });

        Assert.That(casting, Is.GreaterThan(0));
    }

    [Test]
    public void TitanFacesTheCentreThroughUpheavalWhereverTheMainTankStands()
    {
        var facings = new System.Collections.Generic.List<float>();
        var towardTheCentre = 0f;
        var run = ScenarioRun.Execute(typeof(UwuP3TitanScenario), 0, 1234, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(39f, new Vector2(7f, 2f))],
            Probe = probe =>
            {
                if (probe.Time < 40.1f || probe.Time > 48.3f) return;
                var titan = probe.World.Children.OfType<SimEnemy>().First(e => e.SpawnConfig.BNpcBaseId == BNpcBaseId.Titan);
                facings.Add(titan.Rotation);
                towardTheCentre = MathF.Atan2(-titan.Position.X, -titan.Position.Z);
            },
        });
        Assert.That(facings, Is.Not.Empty);
        Assert.That(facings.Max() - facings.Min(), Is.LessThan(1e-3f));
        Assert.That(facings[0], Is.EqualTo(towardTheCentre).Within(1e-3f));
    }

    [Test]
    public void APrisonerWhoStaysOnTheGaolSpotDiesToSludge()
    {
        var run = ScenarioRun.Execute(typeof(UwuP3TitanScenario), 0, 4321, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsB,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((UwuP3TitanStateOverrides)o).PlayerAlwaysInFirstGaols = true,
            Takeovers = [new Takeover(52f, null)],
        });
        Assert.That(run.Deaths.Select(d => (d.Role, d.Cause)), Does.Contain((MeleeDpsB, "Died to Sludge (stayed in a broken gaol's puddle)")));
    }

    [Test]
    public void LandslideThrowsWhoeverItHitsFiftyYalms()
    {
        Vector3 hitFrom = default, titanAt = default, after = default;
        ScenarioRun.Execute(typeof(UwuP3TitanScenario), 0, 1234, new ScenarioRunOptions
        {
            PlayerRole = RegenHealer,
            StopAt = 53f,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(49f, null)],
            Probe = probe =>
            {
                var player = probe.Member(RegenHealer)!;
                if (probe.Crossed(50.3f))
                {
                    var line = probe.World.Children.OfType<SimEnemy>().First(e => e.IsCasting && e.CastActionId == ActionId.LandslideLine);
                    titanAt = line.Position;
                    hitFrom = line.Position + 3f * new Vector3(MathF.Sin(line.Rotation), 0f, MathF.Cos(line.Rotation));
                    player.SetPosition(hitFrom);
                }
                if (probe.Crossed(52.5f)) after = player.Position;
            },
        });
        Assert.That(Vector3.Distance(after, hitFrom), Is.EqualTo(50f).Within(1f));
        Assert.That(Vector3.Distance(after, titanAt), Is.GreaterThan(Vector3.Distance(hitFrom, titanAt)));
    }

    [Test]
    public void TitanRoarsAsHeWakes()
    {
        var rows = CastTimelines.SimRows(typeof(UwuP3TitanScenario), 0, 1, out _);
        var talk = rows.Single(r => r["kind"] == "battle_talk" && r["id"] == BattleTalkId.AllMyFury.ToString());
        var woken = rows.First(r => r["kind"] == "status_gain" && r["id"] == StatusId.Woken.ToString());
        Assert.That(talk["detail"], Is.EqualTo($"speaker={BNpcNameId.Titan} duration_ms=4000"));
        Assert.That(float.Parse(talk["t"], System.Globalization.CultureInfo.InvariantCulture),
            Is.EqualTo(float.Parse(woken["t"], System.Globalization.CultureInfo.InvariantCulture)).Within(0.05f));
    }
}
