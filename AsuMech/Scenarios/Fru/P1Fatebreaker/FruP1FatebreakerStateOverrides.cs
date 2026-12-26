using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P1Fatebreaker;

public enum BoundOfFaithDuty { Tethered, Untethered }

public enum FallOfFaithTether { None, First, Second, Third, Fourth }

// User-forced rolls for FruP1FatebreakerState; null leaves a field randomized.
public sealed class FruP1FatebreakerStateOverrides
{
    public P1Practice Practice { get; set; }

    // -- Utopian Sky --

    public bool? CyclonicFire { get; set; }
    public bool? UtopianFire { get; set; }
    public int? SafeAxis { get; set; }
    public bool? FireOnTanks { get; set; }

    // -- Turn of the Heavens --

    public bool? ImageCyclonicFire { get; set; }
    public bool? HeavensFire { get; set; }
    // The halos of flame on the west half (N, NW, W, SW), the halos of levin on the east.
    public bool? FlameWest { get; set; }

    public PerRoleSetting<BoundOfFaithDuty> BoundOfFaith { get; set; } = new();

    // -- Fall of Faith --

    // Per tether, in the order they go off.
    public bool?[] FaithFire { get; set; } = new bool?[4];
    public bool? TowersWest { get; set; }
    public bool? TowersFire { get; set; }
    // An index into FruP1FatebreakerState.FallOfFaithRolls.TowerPatterns.
    public int? TowerPattern { get; set; }

    public PerRoleSetting<FallOfFaithTether> Tether { get; set; } = new();

    // Only the mechanics the picked practice plays.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        if (FruP1FatebreakerPractice.Plays(Practice, P1Practice.TurnOfTheHeavens))
        {
            conflicts.AtMost(2, PerRole.All.Where(r => BoundOfFaith[r] == BoundOfFaithDuty.Tethered).ToList(), "a Bound of Faith tether");
            conflicts.AtLeast(2, PerRole.All.Where(r => BoundOfFaith[r] == BoundOfFaithDuty.Untethered).ToList(), 8, "a Bound of Faith tether");
        }
        if (FruP1FatebreakerPractice.Plays(Practice, P1Practice.FallOfFaith))
        {
            foreach (var slot in new[] { FallOfFaithTether.First, FallOfFaithTether.Second, FallOfFaithTether.Third, FallOfFaithTether.Fourth })
                conflicts.AtMost(1, PerRole.All.Where(r => Tether[r] == slot).ToList(), $"the {slot.ToString().ToLowerInvariant()} Fall of Faith tether");
            conflicts.AtLeast(4, PerRole.All.Where(r => Tether[r] == FallOfFaithTether.None).ToList(), 8, "a Fall of Faith tether");
        }
        return conflicts;
    }
}
