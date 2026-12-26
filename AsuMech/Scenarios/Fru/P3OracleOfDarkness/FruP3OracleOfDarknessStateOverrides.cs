using System;
using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P3OracleOfDarkness;

// Which wave a player's fire goes off in, or would for the one holding Dark Blizzard.
public enum RelativityFire { Short, Medium, Long }

// As ApocalypseRolls.WaterDurations counts them: none, then its three durations.
public enum ApocalypseWater { None, Short, Medium, Long }

// User-forced rolls for FruP3OracleOfDarknessState; null leaves a field randomized.
public sealed class FruP3OracleOfDarknessStateOverrides
{
    public FruP3Practice Practice { get; set; }

    // -- Ultimate Relativity --

    // Dark Blizzard on the long DPS (true) or the short support (false).
    public bool? DpsIce { get; set; }
    // Every role's debuff; two short DPS, a short, medium and two long supports, a medium and a long DPS.
    // Overrides Fire.
    public IReadOnlyDictionary<PartyRole, RelativityDebuff>? Debuffs { get; set; }
    // Eighths of a turn the hourglass layout is turned.
    public int? North { get; set; }
    // Bit n: hourglass clock n sweeps clockwise.
    public int? ClockwiseMask { get; set; }
    // Unholy Darkness per fire wave; each must not hold that wave's fire.
    public IReadOnlyList<PartyRole>? Darkness { get; set; }
    public PartyRole? ShellCrusherTarget { get; set; }

    public PerRoleSetting<RelativityFire> Fire { get; set; } = new();

    // -- Apocalypse --

    // Eighths of a turn from north, 0-3.
    public int? Rotation { get; set; }
    public bool? Clockwise { get; set; }
    public PartyRole? SpiritTakerTarget { get; set; }
    // Indexed by PartyRole: 0 = no Dark Water, else its duration slot 1-3; two of each. Overrides
    // DarkWater.
    public IReadOnlyList<int>? WaterDurations { get; set; }

    public PerRoleSetting<ApocalypseWater> DarkWater { get; set; } = new();

    public const int SeatsPerWater = 2;

    // Places are indexed by RelativityFire.
    private static readonly (PartyRole[] Seats, string Group, int[] Places)[] Groups =
    [
        ([PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer], "supports", [1, 1, 2]),
        ([PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps], "DPS", [2, 1, 1]),
    ];

    public static string Label(RelativityFire fire) => fire.ToString().ToLowerInvariant();

    public static string Label(ApocalypseWater water) => water switch
    {
        ApocalypseWater.None => "no Dark Water",
        ApocalypseWater.Short => "a short Dark Water",
        ApocalypseWater.Medium => "a medium Dark Water",
        _ => "a long Dark Water",
    };

    private bool Plays(FruP3Practice mechanic) => Practice == FruP3Practice.WholePhase || Practice == mechanic;

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        if (Plays(FruP3Practice.UltimateRelativity))
            foreach (var (seats, group, places) in Groups)
                foreach (var fire in Enum.GetValues<RelativityFire>())
                    conflicts.AtMost(places[(int)fire], seats.Where(r => Fire[r] == fire).ToList(), $"{Label(fire)} fire among the {group}");
        if (Plays(FruP3Practice.Apocalypse))
            foreach (var water in Enum.GetValues<ApocalypseWater>())
                conflicts.AtMost(SeatsPerWater, PerRole.All.Where(r => DarkWater[r] == water).ToList(), Label(water));
        return conflicts;
    }
}
