using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Top.P6WaveCannon2;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P6WaveCannon2;

public class TopP6WaveCannon2KrTests
{
    private const float InTheCorners = 8.5f;
    private const float FirstLasers = 18.9f;
    private static readonly int Kr = TopKrTests.StratOf<TopP6WaveCannon2Scenario>();

    // Corner, then the lane: north-south means beside that line.
    private static readonly Dictionary<PartyRole, (int X, int Z, bool NorthSouth)> Seats = new()
    {
        [MainTank] = (-1, -1, true), [PhysRangedDps] = (-1, -1, false),
        [CasterDps] = (1, -1, true), [OffTank] = (1, -1, false),
        [ShieldHealer] = (1, 1, true), [MeleeDpsB] = (1, 1, false),
        [MeleeDpsA] = (-1, 1, true), [RegenHealer] = (-1, 1, false),
    };

    [Test]
    public void PartnersShareACornerAndSplitToTheirOwnLines([Values] bool inFirst)
    {
        var spots = BotSpots.At<TopP6WaveCannon2Scenario>(1, [InTheCorners, FirstLasers], Kr, o => ((TopP6WaveCannon2StateOverrides)o).InFirst = inFirst);
        foreach (var (role, seat) in Seats)
        {
            var corner = spots[InTheCorners][role];
            Assert.That((MathF.Sign(corner.X), MathF.Sign(corner.Y)), Is.EqualTo((seat.X, seat.Z)), $"{role}'s corner");
            var split = spots[FirstLasers][role];
            Assert.That(MathF.Abs(split.Y) > MathF.Abs(split.X), Is.EqualTo(seat.NorthSouth), $"{role} at {split}");
        }
    }

    [Test]
    public void APartnerStayingOnTheOthersLineIsHitTwice()
        => Negative<TopP6WaveCannon2Scenario>(PhysRangedDps, Kr)
            .Seed(1)
            .Overrides<TopP6WaveCannon2StateOverrides>(o =>
            {
                o.InFirst = true;
                o.ProteanOrder = [MainTank, PhysRangedDps, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, OffTank, CasterDps];
            })
            .At(19f, p => p.Member(PhysRangedDps)!.SetPosition(p.Member(MainTank)!.Position))
            .TeleportAt(18.8f, to: new Vector2(-4f, -12f))
            .ShouldKill(ActionId.WaveCannonProtean, MainTank, PhysRangedDps);
}
