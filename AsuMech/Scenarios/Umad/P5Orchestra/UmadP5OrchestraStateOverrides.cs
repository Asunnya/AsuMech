using System.Linq;

namespace AsuMech.Scenarios.Umad.P5Orchestra;

public enum OrchestraJob { HitFirst, HitSecond }

// Random leaves a field to the roll at scenario start.
public sealed class UmadP5OrchestraStateOverrides
{
    // Which of the two Holies a healer or DPS is there for; a tank's own is never read.
    public PerRoleSetting<OrchestraJob> Holy { get; set; } = new();

    public static string Label(OrchestraJob job) => job == OrchestraJob.HitFirst ? "the first Holy" : "the second Holy";

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var job in new[] { OrchestraJob.HitFirst, OrchestraJob.HitSecond })
            conflicts.AtMost(UmadP5OrchestraState.HoliesPerHit, UmadP5OrchestraState.NonTanks.Where(r => Holy[r] == job).ToList(), Label(job));
        return conflicts;
    }
}
