namespace AsuMech.Scenarios.Fru.P5Pandora;

public enum FruP5Practice
{
    WholePhase,
    FulgentBlade,
    ParadiseRegained,
    PandorasBox,
    FulgentBlade2,
    ParadiseRegained2,
    FulgentBlade3,
    ParadiseLost,
}

public sealed record FruP5PracticeEntry(FruP5Practice Practice, string Label, float Start, string Covers);

// Where each mechanic starts on the phase clock.
public static class FruP5PandoraPractice
{
    public const float PhaseEnd = 273.5f;

    public static readonly FruP5PracticeEntry[] All =
    [
        new(FruP5Practice.WholePhase, "Whole phase", 0f, "Pandora's arrival to Paradise Lost, on one Pandora."),
        new(FruP5Practice.FulgentBlade, "Fulgent Blade", 0f, "The first exalines and their Akh Morn."),
        new(FruP5Practice.ParadiseRegained, "Paradise Regained", 41.15f, "The towers and wings, then Polarizing Strikes."),
        new(FruP5Practice.PandorasBox, "Pandora's Box", 98.8f, "The tank limit break."),
        new(FruP5Practice.FulgentBlade2, "Fulgent Blade II", 117f, "The second exalines and their Akh Morn."),
        new(FruP5Practice.ParadiseRegained2, "Paradise Regained II", 158.48f, "The second towers and wings, then Polarizing Strikes."),
        new(FruP5Practice.FulgentBlade3, "Fulgent Blade III", 207.62f, "The third exalines and their Akh Morn."),
        new(FruP5Practice.ParadiseLost, "Paradise Lost", 249.02f, "The enrage."),
    ];

    public static FruP5PracticeEntry Of(FruP5Practice practice) => All[(int)practice];

    // Where a run of `practice` stops: the next mechanic's start, or the phase's end.
    public static float RunEnd(FruP5Practice practice)
        => practice is FruP5Practice.WholePhase or FruP5Practice.ParadiseLost ? PhaseEnd : All[(int)practice + 1].Start;

    // Whether a phase-clock moment is part of the run.
    public static bool Covers(FruP5Practice practice, float time) => time >= Of(practice).Start && time < RunEnd(practice);
}
