using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Uwu.UltimateAnnihilation;

public enum IfritCorner { Random, SouthEast, SouthWest }

public class UltimateAnnihilationStateOverrides
{
    public IfritCorner IfritCorner { get; set; }
    public bool UltimaPushedBelowHalf { get; set; }

    // Healers only.
    public PerRoleSetting<bool> SearingWind { get; set; } = new();
    // DPS only.
    public PerRoleSetting<bool> FlamingCrush { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        conflicts.AtMost(1, PerRole.All.Where(r => !r.IsTank() && !r.IsDps() && SearingWind[r] == true).ToList(), "Searing Wind");
        conflicts.AtMost(1, PerRole.All.Where(r => r.IsDps() && FlamingCrush[r] == true).ToList(), "Flaming Crush");
        return conflicts;
    }
}
