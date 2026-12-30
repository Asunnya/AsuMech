using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using AsuMech.Core.Game;
using AsuMech.Learn;
using AsuMech.Scenarios.Dsr;
using NUnit.Framework;

namespace AsuMech.Tests.Learn;

// The waymarks move as Thordan arrives, so a lesson from P2 on that names one means the arena's.
public class DsrLessonWaymarkTests
{
    private static readonly Regex Named = new(@"waymark ([ABCD1234]), (\d+)m (north|south|east|west)", RegexOptions.IgnoreCase);

    [Test]
    public void ALessonPastTheKnightsPutsAWaymarkWhereTheArenaHasIt()
    {
        var wrong = new List<string>();
        foreach (var lesson in LessonLoader.All.Where(l => l.Scenario.StartsWith("DsrP") && !l.Scenario.StartsWith("DsrP1")))
        {
            var marks = Marks(lesson.Strat);
            foreach (var step in lesson.Steps)
            foreach (var rule in (step.Roles?.Values.Select(r => r.Rule) ?? []).Append(step.Rule))
            foreach (Match m in Named.Matches(rule ?? ""))
            {
                var at = marks.Single(w => w.Slot == Slot(m.Groups[1].Value)).Offset;
                if (Vector2.Dot(new Vector2(at.X, at.Z), Towards(m.Groups[3].Value)) <= 0f) wrong.Add($"{lesson.Scenario}/{lesson.Strat}: {rule}");
            }
        }
        Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
    }

    private static IReadOnlyList<Waymark> Marks(string strat) => DsrWaymarks.For(
        strat.StartsWith("KR") ? DsrStrat.Kr : strat.Contains("OCE") ? DsrStrat.Oce : strat.Contains("LPDU") ? DsrStrat.Lpdu : DsrStrat.Naur).Arena;

    private static WaymarkSlot Slot(string name) => name switch
    {
        "1" => WaymarkSlot.One, "2" => WaymarkSlot.Two, "3" => WaymarkSlot.Three, "4" => WaymarkSlot.Four,
        _ => Enum.Parse<WaymarkSlot>(name),
    };

    private static Vector2 Towards(string direction) => direction.ToLowerInvariant() switch
    {
        "north" => new Vector2(0f, -1f), "south" => new Vector2(0f, 1f), "east" => new Vector2(1f, 0f), _ => new Vector2(-1f, 0f),
    };
}
