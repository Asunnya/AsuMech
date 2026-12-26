using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P2UsurperOfFrost;

public enum LightRampantDuty { Tether, Bait }

// Who the two Luminous Hammer baiters are, so the six chained are 4 supports + 2 DPS, 2 + 4, or 3 + 3.
public enum HammerBaiters { TwoDps, TwoSupports, OneOfEach }

// User-forced rolls for FruP2UsurperOfFrostState; null leaves a field randomized.
public sealed class FruP2UsurperOfFrostStateOverrides
{
    public P2Practice Practice { get; set; }

    // -- Diamond Dust --

    // Axe Kick (out) or Scythe Kick (in).
    public bool? Axe { get; set; }
    public bool? Stillness { get; set; }
    // Octants clockwise from north; the first icicles drop on FirstIcicle and FirstIcicle + 4.
    public int? FirstIcicle { get; set; }
    public bool? SupportsMarked { get; set; }
    public int? MirrorOctant { get; set; }
    public int? GazeOctant { get; set; }

    // -- Mirror, Mirror --

    // Octants clockwise from north.
    public int? BlueOctant { get; set; }
    // The second red sits two octants clockwise of it; ignored when either would take the blue's spot.
    public int? FirstRedOctant { get; set; }
    public PartyRole? RayTarget { get; set; }
    public bool? MirrorBanishPairs { get; set; }
    public bool? MirrorBanishSupportPairs { get; set; }

    // -- Light Rampant --

    public bool? NorthOrbsFirst { get; set; }
    public bool? Pairs { get; set; }
    public bool? SupportPairs { get; set; }
    // The bots form up as the cast starts instead of just in time for the chains.
    public bool PreFormation { get; set; }
    // The four who start with a Lightsteeped stack.
    public IReadOnlyList<PartyRole>? InitiallySteeped { get; set; }
    // Slot 0-5 of the first Powerful Light target; the second is the loop neighbour the strat's ring puts after it.
    public int? WeightSlot { get; set; }
    // The hammer baiter beside whom the chain loop starts linking.
    public PartyRole? ChainStartsBeside { get; set; }
    public HammerBaiters? Baiters { get; set; }

    // Bait = one of the two Luminous Hammer baiters; Tether = one of the six chained.
    public PerRoleSetting<LightRampantDuty> Duty { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        conflicts.AtMost(2, PerRole.All.Where(r => Duty[r] == LightRampantDuty.Bait).ToList(), "a Luminous Hammer bait");
        conflicts.AtMost(6, PerRole.All.Where(r => Duty[r] == LightRampantDuty.Tether).ToList(), "a tether");
        if (Baiters is { } baiters)
        {
            var (dps, supports) = BaiterCounts(baiters);
            if (PerRole.All.Count(r => r.IsDps() && Duty[r] == LightRampantDuty.Bait) > dps
                || PerRole.All.Count(r => !r.IsDps() && Duty[r] == LightRampantDuty.Bait) > supports)
                conflicts.Add($"a Luminous Hammer bait that {baiters} leaves no room for");
            if (PerRole.All.Count(r => r.IsDps() && Duty[r] != LightRampantDuty.Tether) < dps
                || PerRole.All.Count(r => !r.IsDps() && Duty[r] != LightRampantDuty.Tether) < supports)
                conflicts.Add($"too many tethers for {baiters}");
        }
        return conflicts;
    }

    public static (int Dps, int Supports) BaiterCounts(HammerBaiters baiters) => baiters switch
    {
        HammerBaiters.TwoDps => (2, 0),
        HammerBaiters.TwoSupports => (0, 2),
        _ => (1, 1),
    };
}
