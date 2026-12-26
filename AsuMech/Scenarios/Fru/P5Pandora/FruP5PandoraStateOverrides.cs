using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P5Pandora;

// User-forced rolls for FruP5PandoraState; null leaves a field randomized. A forced Fulgent Blade
// or Paradise Regained roll holds for every pass the run plays.
public sealed class FruP5PandoraStateOverrides
{
    public FruP5Practice Practice { get; set; }

    // -- Fulgent Blade --

    // 0 = south, 1 = north, 2 = east, 3 = west pocket, before the mirror.
    public int? PositionIndex { get; set; }
    public int? RotationIndex { get; set; }
    public bool? Mirrored { get; set; }
    // One per group.
    public bool[]? CardinalDarkInward { get; set; }
    // 0-3: which of the four furthest to Pandora's left / right each Akh Morn picks.
    public int? AkhMornLeftPick { get; set; }
    public int? AkhMornRightPick { get; set; }

    // -- Paradise Regained --

    public int? Rotation { get; set; }
    public bool? EastSecond { get; set; }
    public bool? DarkFirst { get; set; }

    // -- Pandora's Box --

    // MainTank or OffTank.
    public PartyRole? LimitBreakTank { get; set; }

    // -- Paradise Lost --

    public bool PlayOutEnrage { get; set; }
}
