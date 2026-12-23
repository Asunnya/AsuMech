using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Dsr.P2Thordan;

public enum DsrP2Practice { WholePhase, Meteors }

public enum KnightSide { Left, Right }

// Pins the random rolls; null keeps the roll. Bearings are compass degrees (0 = north).
public sealed class DsrP2ThordanStateOverrides
{
    public DsrP2Practice Practice { get; set; }
    public float? ThordanBearing { get; set; }
    public float? SafeLineBearing { get; set; }
    public float? GuerriqueBearing { get; set; }
    public IReadOnlyList<PartyRole>? Defamations { get; set; }
    // Facing Thordan, the knight whose tether the main tank takes; null follows the strat.
    public KnightSide? MainTankKnight { get; set; }

    public bool? SanctityClockwise { get; set; }
    public float? DarkKnightBearing { get; set; }
    public PartyRole? FirstPlungeTarget { get; set; }
    public PartyRole? SecondPlungeTarget { get; set; }
    public IReadOnlyList<PartyRole>? MeteorTargets { get; set; }
    // True: that player always gets a meteor, partnered with a random member of their role.
    public PerRoleSetting<bool> Meteor { get; set; } = new();
    public IReadOnlyList<(float Bearing, float Radius)>? FirstTowers { get; set; }
    public IReadOnlyList<bool>? BroadSwingRightFirst { get; set; }

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        var wanted = PerRole.All.Where(r => Meteor[r] == true).ToList();
        conflicts.AtMost(2, wanted, "a meteor");
        if (wanted.Any(DsrP2ThordanState.IsSupport) && !wanted.All(DsrP2ThordanState.IsSupport))
            conflicts.Add("meteors on both supports and DPS (they always go on two of one)");
        return conflicts;
    }
}
