using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Learn.Toolbox;
using AsuMech.Windows.Learn;
using NUnit.Framework;

namespace AsuMech.Tests.Learn.Toolbox;

public class ToolboxViewerLayoutTests
{
    [TestCase(100f, 400f, TestName = "A short text leaves the drawing the whole width")]
    [TestCase(900f, 360f, TestName = "A long text can't squeeze the drawing below its share")]
    public void TheDrawingKeepsItsShareOfTheWindow(float textHeight, float expected)
        => Assert.That(ToolboxViewer.MapSize(new Vector2(400f, 600f), textHeight), Is.EqualTo(expected).Within(0.01f));

    [TestCase("35", "Go east/west based on prio", ExpectedResult = "Go east/west based on prio")]
    [TestCase("5s", "1 min", ExpectedResult = "Step 1")]
    [TestCase("Flex", "35", ExpectedResult = "Flex")]
    public string ADebuffTimerNeverNamesAPage(params string[] texts)
    {
        var step = new ToolboxStep(0, "Step 1", "", texts.Select((t, i) => new ToolboxObject("text", $"text{i}", t, 0, 0, 1, 1, 0, "text")).ToList());
        return new ToolboxPlan("id", "", "", "", 1f, [step]).Title(step);
    }

    [TestCase(-24f, -4f, ExpectedResult = false, TestName = "A dragon outside the west wall is part of the drawing")]
    [TestCase(-18f, -18f, ExpectedResult = false, TestName = "A boss on the corner of the arena is part of the drawing")]
    [TestCase(-21f, -21f, ExpectedResult = true, TestName = "An icon left past the corner is parked")]
    public bool OnlyACornerParksAnEnemy(float x, float z) => ToolboxViewer.IsParked(Object("add", x, z));

    [Test]
    public void AnEnemyOutsideTheDrawingShowsAtItsEdge()
    {
        var centre = new Vector2(100f, 100f);
        Assert.Multiple(() =>
        {
            Assert.That(ToolboxViewer.OnMap(new Vector2(-30f, 90f), centre, 100f, 20f), Is.EqualTo(new Vector2(20f, 90f)));
            Assert.That(ToolboxViewer.OnMap(new Vector2(110f, 90f), centre, 100f, 20f), Is.EqualTo(new Vector2(110f, 90f)));
        });
    }

    [Test]
    public void AnObjectTheAuthorTurnedOffIsImportedHidden()
    {
        const string text = """{"steps":[{"instance":{"waymarkA":{"position":{"x":7,"y":2}},"waymarkB":{"position":{"x":12,"y":7}},"waymarkC":{"position":{"x":7,"y":12}},"waymarkD":{"position":{"x":2,"y":7},"layer":{"hidden":true}},"tank1":{"position":{"x":7,"y":7},"label":"PLD","opacity":0},"tank2":{"position":{"x":7,"y":7},"label":"WAR","opacity":50}}}]}""";
        var layout = new WaymarkLayout("test", [new(WaymarkSlot.A, new Vector3(0, 0, -10)), new(WaymarkSlot.B, new Vector3(10, 0, 0)), new(WaymarkSlot.C, new Vector3(0, 0, 10)), new(WaymarkSlot.D, new Vector3(-10, 0, 0))]);
        var (plan, _) = ToolboxImport.Convert(System.Text.Encoding.UTF8.GetBytes(text), "x", layout);
        Assert.That(plan.Steps[0].Objects.Where(o => o.Hidden == true).Select(o => o.Key), Is.EquivalentTo(new[] { "tank1", "waymarkD" }));
    }

    [TestCase("default-arrow", "square", "arrow", "square", 110f, 1f, 4f, TestName = "The board's arrow points right")]
    [TestCase("triangle-default-aoe", "square", "zone", "cone", 110f, 1f, 4f, TestName = "The board's triangle points right")]
    [TestCase("denmo-triangle-default-aoe", "square", "zone", "cone", 200f, 4f, 1f, TestName = "The other set's cone points down")]
    [TestCase("circle-donut-aoe", "circle", "zone", "donut", 20f, 4f, 1f, TestName = "A donut keeps its hole")]
    public void AZonePresetKeepsItsShape(string preset, string shape, string expectedKind, string expectedShape, float rotation, float width, float height)
    {
        var o = Zone($$"""{"presetId":"{{preset}}","shape":"{{shape}}","width":4,"height":1,"rotation":20,"position":{"x":5,"y":6.5},"backgroundColor":"transparent"}""");
        Assert.That((o.Kind, o.Shape, o.Rotation, o.Width, o.Height, o.X, o.Z), Is.EqualTo((expectedKind, expectedShape, rotation, width, height, 0f, 0f)));
    }

    [Test]
    public void ARingIsNotFilled()
    {
        var o = Zone("""{"presetId":null,"shape":"circle","width":4,"height":4,"position":{"x":5,"y":5},"backgroundColor":"transparent","outline":{"thickness":120,"color":"rgb(230, 240, 38)"}}""");
        Assert.That((o.NoFill, o.Color), Is.EqualTo(((bool?)true, "rgb(230, 240, 38)")));
    }

    [TestCase("#ff8000", 1f, 0.5f, 0f)]
    [TestCase("rgb(255, 128, 0)", 1f, 0.5f, 0f)]
    [TestCase("yellow", 1f, 1f, 0f)]
    [TestCase("nonsense", 0f, 0f, 0f)]
    [TestCase(null, 0f, 0f, 0f)]
    public void AColourIsReadAsAPageWritesIt(string? css, float r, float g, float b)
        => Assert.That(Vector4.Distance(ToolboxViewer.ParseColor(css, new Vector4(0f, 0f, 0f, 1f)), new Vector4(r, g, b, 1f)), Is.LessThan(0.01f));

    [TestCase("healer2", ExpectedResult = "H2")]
    [TestCase("tank1", ExpectedResult = "MT")]
    [TestCase("dps9", ExpectedResult = "D9")]
    public string APlayerIsNamedByTheSeatTheLessonGivesThem(string key)
        => ToolboxViewer.SeatLabel(Object("player", 0f, 0f) with { Key = key, Label = "D9" }, new Dictionary<string, string> { ["ShieldHealer"] = "healer2", ["MainTank"] = "tank1" });

    private static ToolboxObject Zone(string zone)
    {
        var text = """{"steps":[{"instance":{"waymarkA":{"position":{"x":6.5,"y":1.5}},"waymarkB":{"position":{"x":11.5,"y":6.5}},"waymarkC":{"position":{"x":6.5,"y":11.5}},"waymarkD":{"position":{"x":1.5,"y":6.5}},"ZoneManager":{"instances":[""" + zone + "]}}}]}";
        var layout = new WaymarkLayout("test", [new(WaymarkSlot.A, new Vector3(0, 0, -5)), new(WaymarkSlot.B, new Vector3(5, 0, 0)), new(WaymarkSlot.C, new Vector3(0, 0, 5)), new(WaymarkSlot.D, new Vector3(-5, 0, 0))]);
        return ToolboxImport.Convert(System.Text.Encoding.UTF8.GetBytes(text), "x", layout).Plan.Steps[0].Objects.Single(o => o.Kind != "waymark");
    }

    private static ToolboxObject Object(string kind, float x, float z) => new(kind, kind, "", x, z, 1f, 1f, 0f, "circle");
}
