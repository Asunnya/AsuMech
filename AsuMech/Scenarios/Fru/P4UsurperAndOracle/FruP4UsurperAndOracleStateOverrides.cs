using System;
using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;
using static AsuMech.Scenarios.Fru.P4UsurperAndOracle.FruP4UsurperAndOracleState;

namespace AsuMech.Scenarios.Fru.P4UsurperAndOracle;

// What a player can ask to hold: Ice, Water and Eruption on blue are one pick.
public enum CrystallizeDebuffChoice { RedIce, RedAero, BlueDarkness, BlueIceWaterEruption }

// User-forced rolls for FruP4UsurperAndOracleState; null leaves a field randomized.
public sealed class FruP4UsurperAndOracleStateOverrides
{
    public FruP4Practice Practice { get; set; }
    public bool? UsurperNorth { get; set; }

    // -- Darklit Dragonsong --
    public bool? EastWing { get; set; }
    public PartyRole? ChainedTank { get; set; }
    public PartyRole? ChainedHealer { get; set; }
    // R, C, M1, M2 shuffled: the first two are chained.
    public IReadOnlyList<PartyRole>? DpsOrder { get; set; }
    // 0 bowtie, 1 box, 2 hourglass.
    public int? Shape { get; set; }
    // Lineup slot 0-3 of the chained and of the free Dark Water.
    public int? TetherWaterIndex { get; set; }
    public int? FreeWaterIndex { get; set; }
    public PartyRole? SpiritTakerTarget { get; set; }
    // 4-4 by light party instead of one tank alone.
    public bool LightPartyAkhMorn { get; set; }

    // True = one of the four chained: a tank, a healer and two DPS. Any of the deal's pins above
    // overrides this and DarkWater.
    public PerRoleSetting<bool> Chained { get; set; } = new();
    // One chained player and one free one carry it.
    public PerRoleSetting<bool> DarkWater { get; set; } = new();

    // -- Crystallize Time --
    public bool? SlowNorthwest { get; set; }
    public CrystallizeCorner? Corner { get; set; }

    // Every role's debuff, overriding PlayerDebuffs: two of each red, one of each blue.
    public IReadOnlyDictionary<PartyRole, CrystallizeDebuff>? Debuffs { get; set; }
    public IReadOnlyList<PartyRole>? Quietus { get; set; }
    public PartyRole? CrystallizeSpiritTakerTarget { get; set; }
    public bool CrystallizeLightPartyAkhMorn { get; set; }

    public PerRoleSetting<CrystallizeDebuffChoice> PlayerDebuffs { get; set; } = new();

    private static readonly (PartyRole[] Seats, int Chained, string What)[] Groups =
    [
        ([PartyRole.MainTank, PartyRole.OffTank], 1, "a tank's chain"),
        ([PartyRole.RegenHealer, PartyRole.ShieldHealer], 1, "a healer's chain"),
        ([PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps], 2, "a DPS chain"),
    ];

    public static CrystallizeDebuff[] Matching(CrystallizeDebuffChoice choice) => choice switch
    {
        CrystallizeDebuffChoice.RedIce => [CrystallizeDebuff.RedIce],
        CrystallizeDebuffChoice.RedAero => [CrystallizeDebuff.RedAero],
        CrystallizeDebuffChoice.BlueDarkness => [CrystallizeDebuff.BlueDarkness],
        _ => [CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueWater, CrystallizeDebuff.BlueEruption],
    };

    public static string Label(CrystallizeDebuffChoice choice) => choice switch
    {
        CrystallizeDebuffChoice.RedIce => "Red + Ice",
        CrystallizeDebuffChoice.RedAero => "Red + Aero",
        CrystallizeDebuffChoice.BlueDarkness => "Blue + Darkness",
        _ => "Blue + Ice / Water / Eruption",
    };

    // Only the mechanics the practice plays are checked.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        if (FruP4UsurperAndOraclePractice.Plays(Practice, FruP4Practice.DarklitDragonsong)) ValidateDarklitDragonsong(conflicts);
        if (FruP4UsurperAndOraclePractice.Plays(Practice, FruP4Practice.CrystallizeTime)) ValidateCrystallizeTime(conflicts);
        return conflicts;
    }

    private void ValidateDarklitDragonsong(SettingsConflicts conflicts)
    {
        var before = conflicts.Problems.Count;
        foreach (var (seats, chained, what) in Groups)
        {
            conflicts.AtMost(chained, seats.Where(r => Chained[r] == true).ToList(), what);
            conflicts.AtLeast(chained, seats.Where(r => Chained[r] == false).ToList(), seats.Length, what);
        }
        var water = PerRole.All.Where(r => DarkWater[r] == true).ToList();
        conflicts.AtMost(2, water, "Dark Water");
        conflicts.AtMost(1, water.Where(r => Chained[r] == true).ToList(), "Dark Water on a chain");
        conflicts.AtMost(1, water.Where(r => Chained[r] == false).ToList(), "Dark Water off the chains");
        conflicts.AtLeast(2, PerRole.All.Where(r => DarkWater[r] == false).ToList(), 8, "Dark Water");
        if (conflicts.Problems.Count == before && !DarklitDragonsongRolls.CanDeal(Forced(Chained), Forced(DarkWater)))
            conflicts.Add($"{SettingsConflicts.Seats(PerRole.All.Where(r => Chained[r] != null || DarkWater[r] != null))} "
                + "can't all get the chain and Dark Water they asked for.");
    }

    // Each pick has as many places as the deal has matching debuffs.
    private void ValidateCrystallizeTime(SettingsConflicts conflicts)
    {
        foreach (var choice in Enum.GetValues<CrystallizeDebuffChoice>())
            conflicts.AtMost(CrystallizeTimeRolls.Dealt.Count(Matching(choice).Contains),
                PerRole.All.Where(r => PlayerDebuffs[r] == choice).ToList(), Label(choice));
    }

    private static List<(PartyRole Role, bool Value)> Forced(PerRoleSetting<bool> setting)
        => PerRole.All.Where(r => setting[r] != null).Select(r => (r, setting[r]!.Value)).ToList();
}
