using System.Numerics;
using AsuMech.Windows.Learn;
using NUnit.Framework;

namespace AsuMech.Tests.Windows.Learn;

public class PanelDragTests
{
    private static readonly Vector2 Display = new(1920f, 1080f);
    private static readonly Vector2 Size = new(300f, 200f);
    private static readonly Vector2 Home = new(1600f, 90f);

    [Test]
    public void NoOffsetSitsAtHome()
        => Assert.That(PanelDrag.Place(Home, Vector2.Zero, Size, Display), Is.EqualTo(Home));

    [Test]
    public void OffsetMovesFromHome()
        => Assert.That(PanelDrag.Place(Home, new Vector2(-400f, 300f), Size, Display), Is.EqualTo(new Vector2(1200f, 390f)));

    [Test]
    public void PanelStaysFullyOnScreen()
    {
        Assert.That(PanelDrag.Place(Home, new Vector2(500f, 2000f), Size, Display), Is.EqualTo(new Vector2(1620f, 880f)));
        Assert.That(PanelDrag.Place(Home, new Vector2(-5000f, -500f), Size, Display), Is.EqualTo(Vector2.Zero));
    }

    [Test]
    public void SavedOffsetFromABiggerScreenIsClampedOnASmallerOne()
        => Assert.That(PanelDrag.Place(new Vector2(2200f, 90f), new Vector2(200f, 0f), Size, new Vector2(1280f, 720f)), Is.EqualTo(new Vector2(980f, 90f)));

    [Test]
    public void PanelBiggerThanTheScreenPinsToTheTopLeft()
        => Assert.That(PanelDrag.Place(Home, Vector2.Zero, new Vector2(3000f, 2000f), Display), Is.EqualTo(Vector2.Zero));

    [Test]
    public void DragAddsTheMouseMoveToWhereThePanelIsDrawn()
        => Assert.That(PanelDrag.Dragged(new Vector2(1200f, 390f), Home, new Vector2(5f, -3f)), Is.EqualTo(new Vector2(-395f, 297f)));

    [Test]
    public void DragOutOfAClampedSpotMovesAtOnce()
    {
        var placed = PanelDrag.Place(Home, new Vector2(500f, 0f), Size, Display);
        var offset = PanelDrag.Dragged(placed, Home, new Vector2(-10f, 0f));
        Assert.That(PanelDrag.Place(Home, offset, Size, Display).X, Is.EqualTo(placed.X - 10f));
    }

    [Test]
    public void HandleSitsInTheTopRightPadding()
    {
        var at = PanelDrag.HandleAt(new Vector2(100f, 50f), width: 300f, padding: new Vector2(12f, 8f), button: 20f, gap: 4f);
        Assert.That(at, Is.EqualTo(new Vector2(374f, 54f)));
        Assert.That(at.X + 20f, Is.LessThanOrEqualTo(100f + 300f));
    }

    [TestCase(17f, 22f, 22f)]
    [TestCase(25f, 22f, 25f)]
    public void HeaderRowIsAtLeastAsTallAsTheHandle(float line, float button, float expected)
        => Assert.That(PanelDrag.HeaderHeight(line, button), Is.EqualTo(expected));
}
