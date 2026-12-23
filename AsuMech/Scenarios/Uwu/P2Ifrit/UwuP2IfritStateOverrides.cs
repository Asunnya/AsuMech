using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Uwu.P2Ifrit;

public enum SearingWindChoice
{
    FirstAndThirdHowl,
    SecondHowl,
}

public class UwuP2IfritStateOverrides
{
    // Healers only.
    public PerRoleSetting<SearingWindChoice> SearingWind { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        var healers = PerRole.All.Where(r => !r.IsTank() && !r.IsDps()).ToList();
        conflicts.AtMost(1, healers.Where(r => SearingWind[r] == SearingWindChoice.FirstAndThirdHowl).ToList(), "the first and third Howl");
        conflicts.AtMost(1, healers.Where(r => SearingWind[r] == SearingWindChoice.SecondHowl).ToList(), "the second Howl");
        return conflicts;
    }
}
