using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Top.P2LimitlessSynergy;

public enum BladeCorner { NE, SE, SW, NW }

// Null leaves the roll to the fight. Clocks are 1 to 12, north being 12.
public sealed class TopP2LimitlessSynergyStateOverrides
{
    // Omega-M's sword clone; Omega-F's is opposite.
    public BladeCorner? Blades { get; set; }
    public int? ArrowClock { get; set; }
    public int? ShieldClock { get; set; }

    public PerRoleSetting<bool> Tether { get; set; } = new();
    public PerRoleSetting<bool> Arrow { get; set; } = new();
    public PerRoleSetting<bool> Prey { get; set; } = new();
    // Only counts while the seat is one of the two nearest the shield clone.
    public PerRoleSetting<bool> BeyondDefense { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (ArrowClock is { } arrow && ShieldClock is { } shield && !TopP2LimitlessSynergyState.CanShareTheEdge(arrow, shield))
            conflicts.Add("The shield clone never stands on the arrow clone's spot or opposite it.");
        if (!PerRole.SeatsActive) return conflicts;
        conflicts.AtMost(2, Wanting(Tether, true), "a sword clone's tether");
        conflicts.AtLeast(1, Wanting(Tether, false), 8, "a sword clone's tether");
        conflicts.AtMost(1, Wanting(Arrow, true), "the arrow");
        conflicts.AtLeast(1, Wanting(Arrow, false), 8, "the arrow");
        conflicts.AtMost(3, Wanting(Prey, true), "a meteor");
        conflicts.AtLeast(3, Wanting(Prey, false), 8, "a meteor");
        conflicts.AtMost(1, Wanting(BeyondDefense, true), "Beyond Defense");
        return conflicts;
    }

    private static List<PartyRole> Wanting(PerRoleSetting<bool> setting, bool value) => PerRole.All.Where(r => setting[r] == value).ToList();
}
