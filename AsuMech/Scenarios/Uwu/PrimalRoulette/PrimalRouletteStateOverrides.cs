using System.Linq;

namespace AsuMech.Scenarios.Uwu.PrimalRoulette;

public class PrimalRouletteStateOverrides
{
    // Index into PrimalRouletteState.Orders; null rolls one.
    public int? Order { get; set; }
    public PerRoleSetting<bool> Viscous { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (PerRole.SeatsActive) conflicts.AtMost(3, PerRole.All.Where(r => Viscous[r] == true).ToList(), "Viscous Aetheroplasm");
        return conflicts;
    }
}
