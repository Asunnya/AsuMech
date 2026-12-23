using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Dsr.P3Nidhogg;

// Pins the random rolls; null keeps the roll.
public sealed class DsrP3NidhoggStateOverrides
{
    public IReadOnlyDictionary<PartyRole, int>? Lines { get; set; }
    public IReadOnlyDictionary<PartyRole, DiveArrow>? Arrows { get; set; }
    public IReadOnlyList<bool>? LashFirst { get; set; }
    // Soakers each Darkdragon Dive tower needs, NE, SE, SW, NW.
    public IReadOnlyList<int>? TowerSoakers { get; set; }
    public int? QuietTower { get; set; }
    public IReadOnlyList<PartyRole>? SoulTetherTargets { get; set; }
    // Each player's Dive from Grace number (1-3) and arrow; the rest of the party is rolled around them.
    public PerRoleSetting<int> PlayerLine { get; set; } = new();
    public PerRoleSetting<DiveArrow> PlayerArrow { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        for (var line = 1; line <= DsrP3NidhoggState.Dives; line++)
        {
            var inLine = PerRole.All.Where(r => PlayerLine[r] == line).ToList();
            conflicts.AtMost(DsrP3NidhoggState.LineSizes[line - 1], inLine, $"number {line}");
            conflicts.AtMost(1, inLine.Where(r => PlayerArrow[r] == DiveArrow.Up).ToList(), $"number {line} with the up arrow");
            conflicts.AtMost(1, inLine.Where(r => PlayerArrow[r] == DiveArrow.Down).ToList(), $"number {line} with the down arrow");
        }
        conflicts.AtMost(2, PerRole.All.Where(r => PlayerArrow[r] == DiveArrow.Up).ToList(), "the up arrow");
        conflicts.AtMost(2, PerRole.All.Where(r => PlayerArrow[r] == DiveArrow.Down).ToList(), "the down arrow");
        if (PerRole.All.Where(r => PlayerArrow[r] is DiveArrow.Up or DiveArrow.Down).Select(r => PlayerLine[r]).OfType<int>().Distinct().Count() > 2)
            conflicts.Add("arrows on all three dives (one or two carry them)");
        if (PerRole.All.Any(r => PlayerLine[r] == 2 && PlayerArrow[r] == DiveArrow.Circle) && PerRole.All.Any(r => PlayerLine[r] == 2 && PlayerArrow[r] is DiveArrow.Up or DiveArrow.Down))
            conflicts.Add("a circle and an arrow on number 2 (its two dives match)");
        return conflicts;
    }
}
