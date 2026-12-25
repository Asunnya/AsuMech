namespace AsuMech.Scenarios.Fru.P3OracleOfDarkness;

public enum FruP3Practice
{
    WholePhase,
    UltimateRelativity,
    Apocalypse,
}

public sealed record FruP3PracticeEntry(FruP3Practice Practice, string Label, float Start, string Covers);

// Where each mechanic starts on the phase clock.
public static class FruP3OracleOfDarknessPractice
{
    // Where P4's own scenario takes over: its actors spawn as the Oracle leaves.
    public const float PhaseEnd = 188.45f;

    public static readonly FruP3PracticeEntry[] All =
    [
        new(FruP3Practice.WholePhase, "Whole phase", 0f, "The Ice Veil's fall to Memory's End, on one Oracle."),
        new(FruP3Practice.UltimateRelativity, "Ultimate Relativity", 0f, "The Oracle takes the stage, Hell's Judgment, Ultimate Relativity, Shell Crusher and Shockwave Pulsar."),
        new(FruP3Practice.Apocalypse, "Apocalypse", 99.5f, "Black Halo, Dark Water III, Apocalypse, Spirit Taker, Dark Eruption, Darkest Dance and Memory's End."),
    ];

    public static FruP3PracticeEntry Of(FruP3Practice practice) => All[(int)practice];

    // The Apocalypse tab picks up before this, with time to set up for Black Halo.
    public const float UltimateRelativityEnd = 103f;

    public static float RunEnd(FruP3Practice practice)
        => practice is FruP3Practice.UltimateRelativity ? UltimateRelativityEnd : PhaseEnd;

    // Whether a phase-clock moment is part of the run.
    public static bool Covers(FruP3Practice practice, float time) => time >= Of(practice).Start && time < RunEnd(practice);
}
