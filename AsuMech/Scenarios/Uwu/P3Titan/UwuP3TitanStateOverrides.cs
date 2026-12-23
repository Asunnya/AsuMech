using System.Linq;

namespace AsuMech.Scenarios.Uwu.P3Titan;

public sealed class UwuP3TitanStateOverrides
{
    // One of the three first gaols; the main tank is never gaoled.
    public PerRoleSetting<bool> FirstGaol { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (PerRole.SeatsActive)
            conflicts.AtMost(3, PerRole.All.Where(r => r != Core.Game.Party.PartyRole.MainTank && FirstGaol[r] == true).ToList(), "a first gaol");
        return conflicts;
    }
}
