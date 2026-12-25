namespace AsuMech.Scenarios.Fru.P1Fatebreaker;

public enum P1Practice
{
    WholePhase,
    UtopianSky,
    TurnOfTheHeavens,
    FallOfFaith,
}

public sealed record P1PracticeEntry(P1Practice Practice, string Label, float Start, string Covers);

// Where each mechanic starts on the phase clock. Turn of the Heavens starts while Utopian Sky is
// still resolving, so a practice is told apart by the mechanic an event belongs to, not by its time.
public static class FruP1FatebreakerPractice
{
    public static readonly P1PracticeEntry[] All =
    [
        new(P1Practice.WholePhase, "Whole phase", 0f, "The pull to Fatebreaker's fall, on one Fatebreaker."),
        new(P1Practice.UtopianSky, "Utopian Sky", 0f, "Cyclonic Break, Powder Mark Trail, and the images' Blasting Zones with Sinbound Fire III or Thunder III."),
        new(P1Practice.TurnOfTheHeavens, "Turn of the Heavens", 41.48f, "The image's Cyclonic Break, the halos, both Burnt Strikes, Bound of Faith and Burnished Glory."),
        new(P1Practice.FallOfFaith, "Fall of Faith", 85.64f, "The four tethers, Burnished Glory, Powder Mark Trail, Burnt Strike's towers and the enrage."),
    ];

    public static P1PracticeEntry Of(P1Practice practice) => All[(int)practice];

    public static bool Plays(P1Practice practice, P1Practice mechanic) => practice == P1Practice.WholePhase || practice == mechanic;
}
