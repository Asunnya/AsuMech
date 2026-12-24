namespace AsuMech.Scenarios.Fru.P4UsurperAndOracle;

public enum FruP4Practice
{
    WholePhase,
    Materialization,
    DarklitDragonsong,
    CrystallizeTime,
}

public sealed record P4PracticeEntry(FruP4Practice Practice, string Label, float Start, string Covers);

// Where each mechanic starts on the phase clock, which counts from the Usurper's spawn after Memory's End.
public static class FruP4UsurperAndOraclePractice
{
    // Where the cutscene into P5 begins.
    public const float PhaseEnd = 181f;
    public const float CrystallizeTimeEnd = 169.07f;

    public static readonly P4PracticeEntry[] All =
    [
        new(FruP4Practice.WholePhase, "Whole phase", 0f, "The Usurper's return to the second Morn Afah, on one Usurper and one Oracle."),
        new(FruP4Practice.Materialization, "Materialization", 0f, "The Usurper returns and the Fragment of Fate appears."),
        new(FruP4Practice.DarklitDragonsong, "Darklit Dragonsong", 13.46f, "Akh Rhai, the chains and towers, Path of Light, Spirit Taker, Hallowed Wings, Somber Dance, Akh Morn and Morn Afah."),
        new(FruP4Practice.CrystallizeTime, "Crystallize Time", 88.57f, "The hourglasses, dragon heads, Tidal Light, Quietus, the rewind, Akh Morn and Morn Afah."),
    ];

    public static P4PracticeEntry Of(FruP4Practice practice) => All[(int)practice];

    // Where a run of `practice` stops: the next mechanic's start, or the phase's end.
    public static float RunEnd(FruP4Practice practice)
        => practice is FruP4Practice.WholePhase ? PhaseEnd
            : practice is FruP4Practice.CrystallizeTime ? CrystallizeTimeEnd
            : practice is FruP4Practice.Materialization ? FruP4UsurperAndOracleState.DarklitDragonsongStartsAt
            : All[(int)practice + 1].Start;

    // Whether a phase-clock moment is part of the run.
    public static bool Covers(FruP4Practice practice, float time) => time >= Of(practice).Start && time < RunEnd(practice);

    public static bool Plays(FruP4Practice practice, FruP4Practice mechanic) => practice == FruP4Practice.WholePhase || practice == mechanic;
}
