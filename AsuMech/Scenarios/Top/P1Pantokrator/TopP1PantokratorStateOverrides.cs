using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorStateOverrides
{
    // --- Fight-wide: one roll the whole sim shares -------------------------------------
    public PantokratorSpin? Spin { get; set; }
    // Compass bearing, a multiple of 30 below 180.
    public float? FirstFlameThrower { get; set; }

    // --- Per player: everyone has their own ---------------------------------------------
    // In Line 1..4; two seats carry each number.
    public PerRoleSetting<int> Number { get; set; } = new();
    // Wave Cannon Kyrios 1 or 2, non-tanks only; three seats take each.
    public PerRoleSetting<int> WaveCannon { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;

        foreach (var number in Enumerable.Range(1, 4))
            conflicts.AtMost(2, PerRole.All.Where(r => Number[r] == number).ToList(), $"In Line {number}");
        foreach (var wave in Enumerable.Range(1, 2))
            conflicts.AtMost(3, PerRole.All.Where(r => !r.IsTank() && WaveCannon[r] == wave).ToList(), $"Wave Cannon Kyrios {wave}");
        return conflicts;
    }
}
