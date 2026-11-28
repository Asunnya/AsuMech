using AsuMech.Core.UserActions.Jobs;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AsuMech.Tests;

public class AstrologianStateHandlerTests
{
    private static AstrologianCard Slot(short cards, int slot) => (AstrologianCard)((cards >> (4 * slot)) & 0xF);

    [Test]
    public void AstralDrawDealsBalanceArrowSpireAndLordThenOffersUmbral()
    {
        var (cards, next) = AstrologianStateHandler.Dealt(AstrologianDraw.Astral);
        Assert.Multiple(() =>
        {
            Assert.That(Enumerable.Range(0, 4).Select(s => Slot(cards, s)),
                Is.EqualTo(new[] { AstrologianCard.Balance, AstrologianCard.Arrow, AstrologianCard.Spire, AstrologianCard.Lord }));
            Assert.That(next, Is.EqualTo(AstrologianDraw.Umbral));
        });
    }

    [Test]
    public void UmbralDrawDealsSpearBoleEwerAndLadyThenOffersAstral()
    {
        var (cards, next) = AstrologianStateHandler.Dealt(AstrologianDraw.Umbral);
        Assert.Multiple(() =>
        {
            Assert.That(Enumerable.Range(0, 4).Select(s => Slot(cards, s)),
                Is.EqualTo(new[] { AstrologianCard.Spear, AstrologianCard.Bole, AstrologianCard.Ewer, AstrologianCard.Lady }));
            Assert.That(next, Is.EqualTo(AstrologianDraw.Astral));
        });
    }
}
