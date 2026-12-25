using System.Numerics;
using AsuMech.Scenarios.Fru.P1Fatebreaker;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class FruP1FallOfFaithLayoutTests
{
    private static readonly FruP1FatebreakerAi.FallOfFaith.Layout Lpdu = FruP1FatebreakerAi.FallOfFaith.Layout.NorthSouth;

    [Test]
    public void TheNorthSouthCongaRunsSupportsThenDps()
        => Assert.That(Lpdu.CongaOrder, Is.EqualTo(new[]
        {
            RegenHealer, ShieldHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps,
        }));

    [Test]
    public void TheFirstGroupGoesNorth()
        => Assert.That(Lpdu.Spot(-5.5f, 0f), Is.EqualTo(new Vector3(0, 0, -5.5f)));

    [Test]
    public void TheFirstUntetheredOfEachSideTakesTheWiderLightningSpot()
        => Assert.Multiple(() =>
        {
            Assert.That(Lpdu.Spot(-5.5f, Lpdu.LightningSpread[0][0]), Is.EqualTo(new Vector3(2.5f, 0, -5.5f)));
            Assert.That(Lpdu.Spot(-5.5f, Lpdu.LightningSpread[0][1]), Is.EqualTo(new Vector3(-2f, 0, -5.5f)));
            Assert.That(Lpdu.Spot(5.5f, Lpdu.LightningSpread[1][0]), Is.EqualTo(new Vector3(-2.5f, 0, 5.5f)));
            Assert.That(Lpdu.Spot(5.5f, Lpdu.LightningSpread[1][1]), Is.EqualTo(new Vector3(2f, 0, 5.5f)));
        });
}
