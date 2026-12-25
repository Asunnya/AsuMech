using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using static AsuMech.Tests.FruP3Tab;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// LPDU boxes: supports north-west, DPS south-east, each box two rows facing the center with the
// first two of MT OT H1 H2 / M1 M2 R1 R2 in front. Two with the same Dark Water in one box send
// the higher of that order across, into the place of the one coming the other way.
public class FruP3ApocalypseLpduBoxTests
{
    private static readonly int Lpdu = new FruP3OracleOfDarknessScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai.Name == "EU · LPDU")
        .index;

    private static readonly int[] NoDuplicates = [0, 1, 2, 3, 0, 1, 2, 3];
    private static readonly int[] MainTankAndM1Duplicate = [0, 0, 1, 2, 3, 3, 1, 2];
    private static readonly int[] BothFrontPairsDuplicate = [0, 0, 1, 1, 2, 2, 3, 3];

    private static readonly Vector2 FrontClockwise = new(-3.54f, -7.07f);
    private static readonly Vector2 FrontAnticlockwise = new(-7.07f, -3.54f);
    private static readonly Vector2 BackClockwise = new(-7.07f, -10.61f);
    private static readonly Vector2 BackAnticlockwise = new(-10.61f, -7.07f);

    private static readonly Vector2 SpiritTakerFrontClockwise = new(-0.88f, -7.60f);
    private static readonly Vector2 SpiritTakerFrontAnticlockwise = new(-7.60f, -0.88f);
    private static readonly Vector2 SpiritTakerBackClockwise = new(-7.60f, -14.32f);
    private static readonly Vector2 SpiritTakerBackAnticlockwise = new(-14.32f, -7.60f);

    [Test]
    public void TheBoxesStartInPriorityOrder()
    {
        var box = Capture(ApocalypseClock + 16.8f, NoDuplicates);
        Assert.Multiple(() =>
        {
            Expect(box, MainTank, FrontClockwise);
            Expect(box, OffTank, FrontAnticlockwise);
            Expect(box, RegenHealer, BackClockwise);
            Expect(box, ShieldHealer, BackAnticlockwise);
            Expect(box, MeleeDpsA, -FrontClockwise);
            Expect(box, MeleeDpsB, -FrontAnticlockwise);
            Expect(box, PhysRangedDps, -BackClockwise);
            Expect(box, CasterDps, -BackAnticlockwise);
        });
    }

    [Test]
    public void TheHigherOfEachDuplicatePairSwapsBoxesAndTheRestStay()
    {
        var box = Capture(ApocalypseClock + 20.1f, MainTankAndM1Duplicate);
        Assert.Multiple(() =>
        {
            Expect(box, MainTank, -FrontClockwise);
            Expect(box, MeleeDpsA, FrontClockwise);
            Expect(box, OffTank, FrontAnticlockwise);
            Expect(box, RegenHealer, BackClockwise);
            Expect(box, ShieldHealer, BackAnticlockwise);
            Expect(box, MeleeDpsB, -FrontAnticlockwise);
            Expect(box, PhysRangedDps, -BackClockwise);
            Expect(box, CasterDps, -BackAnticlockwise);
        });
    }

    [Test]
    public void TwoDuplicatePairsSwapTwiceAndTheAnchorsNeverMove()
    {
        var box = Capture(ApocalypseClock + 20.1f, BothFrontPairsDuplicate);
        Assert.Multiple(() =>
        {
            Expect(box, MainTank, -FrontClockwise);
            Expect(box, MeleeDpsA, FrontClockwise);
            Expect(box, RegenHealer, -BackClockwise);
            Expect(box, PhysRangedDps, BackClockwise);
            Expect(box, OffTank, FrontAnticlockwise);
            Expect(box, ShieldHealer, BackAnticlockwise);
            Expect(box, MeleeDpsB, -FrontAnticlockwise);
            Expect(box, CasterDps, -BackAnticlockwise);
        });
    }

    [Test]
    public void SpiritTakerSpreadsEachBoxWideOnItsOwnSide()
    {
        var spread = Capture(ApocalypseClock + 24.75f, NoDuplicates);
        Assert.Multiple(() =>
        {
            Expect(spread, MainTank, SpiritTakerFrontClockwise);
            Expect(spread, OffTank, SpiritTakerFrontAnticlockwise);
            Expect(spread, RegenHealer, SpiritTakerBackClockwise);
            Expect(spread, ShieldHealer, SpiritTakerBackAnticlockwise);
            Expect(spread, MeleeDpsA, -SpiritTakerFrontClockwise);
            Expect(spread, MeleeDpsB, -SpiritTakerFrontAnticlockwise);
            Expect(spread, PhysRangedDps, -SpiritTakerBackClockwise);
            Expect(spread, CasterDps, -SpiritTakerBackAnticlockwise);
        });
    }

    [Test]
    public void SpiritTakerSpotsFollowTheSwappedPlaces()
    {
        var spread = Capture(ApocalypseClock + 24.75f, MainTankAndM1Duplicate);
        Assert.Multiple(() =>
        {
            Expect(spread, MainTank, -SpiritTakerFrontClockwise);
            Expect(spread, MeleeDpsA, SpiritTakerFrontClockwise);
            Expect(spread, OffTank, SpiritTakerFrontAnticlockwise);
            Expect(spread, MeleeDpsB, -SpiritTakerFrontAnticlockwise);
        });
    }

    private static void Expect(Dictionary<PartyRole, Vector3> positions, PartyRole role, Vector2 spot)
    {
        var p = new Vector2(positions[role].X, positions[role].Z);
        Assert.That(Vector2.Distance(p, spot), Is.LessThan(0.6f), $"{role} at ({p.X:F2}, {p.Y:F2}), expected ({spot.X:F2}, {spot.Y:F2})");
    }

    private static Dictionary<PartyRole, Vector3> Capture(float at, int[] waterDurations)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = ShieldHealer,
            Overrides = o =>
            {
                var overrides = TabApocalypse(o);
                overrides.Rotation = 0;
                overrides.Clockwise = false;
                overrides.WaterDurations = waterDurations;
                overrides.SpiritTakerTarget = OffTank;
            },
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member)
                        positions[role] = member.Position;
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), Lpdu, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return positions;
    }
}
