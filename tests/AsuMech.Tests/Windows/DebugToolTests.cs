using System.Linq;
using AsuMech.Windows;
using NUnit.Framework;

namespace AsuMech.Tests.Windows;

[TestFixture]
public class DebugToolTests
{
    private static readonly DebugTool[] Tools =
    [
        new("Run", "Seed", "reuse copy", () => { }),
        new("Target", "Apply status", "statusid duration stacks", () => { }),
        new("Target", "Cast", "actionid", () => { }),
        new("Run", "Speed", "x1 x2", () => { }),
    ];

    private static string[] Names(string query) => DebugTool.Find(Tools, query).SelectMany(g => g.Tools).Select(t => t.Name).ToArray();

    [Test]
    public void AnEmptySearchListsEveryToolUnderItsGroup()
    {
        var found = DebugTool.Find(Tools, "  ");
        Assert.That(found.Select(g => g.Group), Is.EqualTo(new[] { "Run", "Target" }));
        Assert.That(Names("  "), Is.EqualTo(new[] { "Seed", "Speed", "Apply status", "Cast" }));
    }

    [Test]
    public void ASearchFindsAToolByItsNameItsFieldsOrItsGroup()
    {
        Assert.That(Names("SEED"), Is.EqualTo(new[] { "Seed" }));
        Assert.That(Names("statusid"), Is.EqualTo(new[] { "Apply status" }));
        Assert.That(Names("target"), Is.EqualTo(new[] { "Apply status", "Cast" }));
    }

    [Test]
    public void EveryWordHasToMatch()
    {
        Assert.That(Names("status stacks"), Is.EqualTo(new[] { "Apply status" }));
        Assert.That(Names("status seed"), Is.Empty);
    }
}
