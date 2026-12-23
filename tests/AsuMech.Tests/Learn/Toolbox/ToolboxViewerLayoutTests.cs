using System.Collections.Generic;
using System.Linq;
using System.Numerics;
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
}
