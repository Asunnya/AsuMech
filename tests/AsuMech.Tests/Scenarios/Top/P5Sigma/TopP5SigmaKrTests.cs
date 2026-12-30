using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top;
using AsuMech.Scenarios.Top.P5Sigma;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P5Sigma;

// Both norths N and no tower flip, so the strat's coordinates are its own. Symbols: MT-OT cross,
// RH-SH square, M1-M2 circle, R-C triangle; MT and RH carry no Wave Cannon.
public class TopP5SigmaKrTests
{
    private static readonly int Kr = TopKrTests.StratOf<TopP5SigmaScenario>();

    private static void Deal(TopP5SigmaStateOverrides o, GlitchType glitch, Rotation spinner)
    {
        o.NewNorthA = Direction.N;
        o.NewNorthB = Direction.N;
        o.TowerNorthFlip = false;
        o.CloseFarTether = glitch;
        o.SpinnerRotation = spinner;
        o.OmegaFForm = OmegaAttack.Staff;
        o.Order = [OffTank, MainTank, RegenHealer, ShieldHealer, MeleeDpsB, MeleeDpsA, PhysRangedDps, CasterDps];
        o.WaveCannonSkips = (1, 2);
        o.HelloWorld[OffTank] = HelloWorldOption.Near;
        o.HelloWorld[ShieldHealer] = HelloWorldOption.Far;
        o.Dynamis[MeleeDpsA] = false;
        o.Dynamis[MeleeDpsB] = false;
    }

    private static Dictionary<PartyRole, Vector2> At(float time, GlitchType glitch, Rotation spinner, int seed = 1)
        => BotSpots.At<TopP5SigmaScenario>(seed, [time], Kr, o => Deal((TopP5SigmaStateOverrides)o, glitch, spinner))[time];

    [Test]
    public void SymbolsLineUpInColumnsWithTheEarlierOfThePairInFront()
    {
        var spots = At(19f, GlitchType.Mid, Rotation.Clockwise);
        PartyRole[] front = [MeleeDpsA, PhysRangedDps, RegenHealer, MainTank];
        PartyRole[] back = [MeleeDpsB, CasterDps, ShieldHealer, OffTank];
        float[] columns = [-4.4f, -1.5f, 1.5f, 4.4f];
        for (var i = 0; i < 4; i++)
        {
            TopKrTests.ExpectAt(spots, front[i], new(columns[i], 5.8f));
            TopKrTests.ExpectAt(spots, back[i], new(columns[i], 8.7f));
        }
    }

    [Test]
    public void LeftFullPairTakesNorthAndSouthAndLeftHalfPairNorthEastAndSouthWest()
    {
        var spots = At(30f, GlitchType.Mid, Rotation.Clockwise);
        PartyRole[] clockwiseFromNorth = [MeleeDpsA, RegenHealer, CasterDps, OffTank, MeleeDpsB, ShieldHealer, PhysRangedDps, MainTank];
        for (var i = 0; i < 8; i++)
            Assert.That(MathF.Abs(TopCompass.Turn(45f * i, TopCompass.Bearing(spots[clockwiseFromNorth[i]]))), Is.LessThan(8f), $"{clockwiseFromNorth[i]}");
    }

    // Four-tower side south here, so the waymark a player stands on throws it across the middle.
    [Test]
    public void TowersAreTakenByTheWaymarkOnePlayerStandsOn()
    {
        var mid = At(43.4f, GlitchType.Mid, Rotation.Clockwise);
        TopKrTests.ExpectAt(mid, MeleeDpsA, new(6.5f, 15.7f), 2f);
        TopKrTests.ExpectAt(mid, CasterDps, new(-6.5f, 15.7f), 2f);
        TopKrTests.ExpectAt(mid, ShieldHealer, new(6.5f, -15.7f), 2f);
        TopKrTests.ExpectAt(mid, MainTank, new(-6.5f, -15.7f), 2f);
        TopKrTests.ExpectAt(mid, RegenHealer, new(15.7f, 6.5f), 2f);
        TopKrTests.ExpectAt(mid, PhysRangedDps, new(15.7f, 6.5f), 2f);
        TopKrTests.ExpectAt(mid, MeleeDpsB, new(-15.7f, 6.5f), 2f);
        TopKrTests.ExpectAt(mid, OffTank, new(-15.7f, 6.5f), 2f);

        var far = At(43.4f, GlitchType.Far, Rotation.Clockwise);
        TopKrTests.ExpectAt(far, MeleeDpsB, new(-19f, -1f), 2f);
        TopKrTests.ExpectAt(far, PhysRangedDps, new(19f, -1f), 2f);
        TopKrTests.ExpectAt(far, ShieldHealer, new(0f, -19f), 2f);
        TopKrTests.ExpectAt(far, MainTank, new(0f, -19f), 2f);
    }

    // Binds are the first three in the priority with a Dynamis stack and no Hello World.
    [Test]
    public void BindsAndDistantGoToOmegaFAndNumbersAndNearOpposite([Values] bool clockwise)
    {
        var spots = At(67.3f, GlitchType.Mid, clockwise ? Rotation.Clockwise : Rotation.CounterClockwise);
        var toTheSpin = clockwise ? -1f : 1f;
        TopKrTests.ExpectAt(spots, RegenHealer, new(-13.4f, -13f));
        TopKrTests.ExpectAt(spots, MainTank, new(0f, -18f));
        TopKrTests.ExpectAt(spots, PhysRangedDps, new(13.4f, -13f));
        TopKrTests.ExpectAt(spots, ShieldHealer, new(0f, -9.2f));
        TopKrTests.ExpectAt(spots, MeleeDpsA, new(0f, 19.6f));
        TopKrTests.ExpectAt(spots, MeleeDpsB, new(toTheSpin * 16.5f, 10.4f));
        TopKrTests.ExpectAt(spots, CasterDps, new(toTheSpin * 10.2f, 16.7f));
        TopKrTests.ExpectAt(spots, OffTank, new(toTheSpin * 19.3f, 0f));
    }

    [Test]
    public void NearWorldGoingNorthWithTheBindsHitsThemAndWipes()
        => Negative<TopP5SigmaScenario>(OffTank, Kr)
            .Seed(1)
            .Overrides<TopP5SigmaStateOverrides>(o => Deal(o, GlitchType.Mid, Rotation.Clockwise))
            .TeleportAt(66.5f, to: new(0f, -13.5f))
            .ShouldKillSomeone(ActionId.HelloWorldFail);

    [Test]
    public void TheUpperOfThePairLeavingItsTowerWipes()
        => Negative<TopP5SigmaScenario>(MeleeDpsA, Kr)
            .Seed(1)
            .Overrides<TopP5SigmaStateOverrides>(o => Deal(o, GlitchType.Mid, Rotation.Clockwise))
            .TeleportAt(42f, to: new(5f, -5f))
            .ShouldKill(ActionId.StorageViolationObliteration, PerRole.All);
}
