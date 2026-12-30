using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top.P5Delta;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P5Delta;

// Eye north and Swivel Cannon left, so the strat's coordinates are its own: beetle west, safe side
// south. Tether slots: MT OT (blue, on the number line), RH SH (blue, outer), M1 M2 (green, on the
// number line), R C (green, outer).
public class TopP5DeltaKrTests
{
    private const uint Yellow = BNpcBaseId.RocketPunchYellow;
    private const uint Blue = BNpcBaseId.RocketPunchBlue;
    private static readonly int Kr = TopKrTests.StratOf<TopP5DeltaScenario>();
    private static readonly uint[] NeedNoSwap = [Yellow, Blue, Blue, Yellow, Yellow, Blue, Blue, Yellow];
    private static readonly uint[] NeedBothSwaps = [Yellow, Blue, Yellow, Blue, Yellow, Blue, Yellow, Blue];

    private static void Deal(TopP5DeltaStateOverrides o, uint[] fists)
    {
        o.EyeSpawn = NorthSouth.North;
        o.SwivelCannonSide = Side.Left;
        o.OmegaMonitorSide = Side.Left;
        o.PlayerMonitorSide = Side.Left;
        o.TetherOrder = [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        o.FistColors = fists;
        o.HelloWorld[MainTank] = HelloWorldOption.Far;
        o.HelloWorld[OffTank] = HelloWorldOption.Near;
        o.Monitor[ShieldHealer] = true;
        o.BeyondDefence[MainTank] = true;
    }

    private static Dictionary<PartyRole, Vector2> At(float time, uint[] fists)
        => BotSpots.At<TopP5DeltaScenario>(1, [time], Kr, o => Deal((TopP5DeltaStateOverrides)o, fists))[time];

    [Test]
    public void OnlyTheOuterPairsCrossToFixTheFists([Values] bool swap)
    {
        var spots = At(27.5f, swap ? NeedBothSwaps : NeedNoSwap);
        Assert.That((spots[MainTank].Y < 0f, spots[OffTank].Y > 0f), Is.EqualTo((true, true)), "blue on the number line stays");
        Assert.That((spots[MeleeDpsA].Y < 0f, spots[MeleeDpsB].Y > 0f), Is.EqualTo((true, true)), "green on the number line stays");
        Assert.That(spots[RegenHealer].Y > 0f, Is.EqualTo(swap), "outer blue");
        Assert.That(spots[PhysRangedDps].Y > 0f, Is.EqualTo(swap), "outer green");
    }

    [Test]
    public void NearWorldWaitsOnTheWallAndDistantWorldNearTheMiddle()
    {
        var spots = At(49.5f, NeedNoSwap);
        Assert.That(spots[OffTank].Length(), Is.GreaterThan(17f), "Near World");
        Assert.That(spots[MainTank].Length(), Is.LessThan(8f), "Distant World");
        TopKrTests.ExpectAt(spots, RegenHealer, new(3.2f, 18.5f));
        TopKrTests.ExpectAt(spots, ShieldHealer, new(-3.2f, 18.5f));
    }

    // Clockwise, beetle as 12: the one north of the middle goes under the beetle, the other round to the far wall.
    [Test]
    public void TheInnerGreenTurnClockwise()
    {
        var spots = At(52.5f, NeedNoSwap);
        TopKrTests.ExpectAt(spots, MeleeDpsA, new(16.2f, 10.2f));
        TopKrTests.ExpectAt(spots, MeleeDpsB, new(-18.3f, 1.9f));
    }

    [Test]
    public void TheOuterGreenOnTheUnsafeSideCrossesToItsPartner()
    {
        var before = At(49.5f, NeedNoSwap);
        TopKrTests.ExpectAt(before, CasterDps, new(10f, 16.4f));
        TopKrTests.ExpectAt(before, PhysRangedDps, new(10f, -3f));
        TopKrTests.ExpectAt(At(54f, NeedNoSwap), PhysRangedDps, new(10f, 16.4f));
    }

    [Test]
    public void StayingOnTheUnsafeSideDiesToSwivelCannon()
        => Negative<TopP5DeltaScenario>(PhysRangedDps, Kr)
            .Overrides<TopP5DeltaStateOverrides>(o => Deal(o, NeedNoSwap))
            .FreezeAt(49.5f)
            .ShouldKill(ActionId.SwivelCannonL, PhysRangedDps);

    [Test]
    public void TheOuterBlueCrossingWhenTheFistsAlreadyMatchWipes()
        => Negative<TopP5DeltaScenario>(RegenHealer, Kr)
            .Overrides<TopP5DeltaStateOverrides>(o => Deal(o, NeedNoSwap))
            .TeleportAt(29.8f, to: new(-10f, 7.2f))
            .ShouldKill(ActionId.DeltaUnmitigatedExplosion, PerRole.All);
}
