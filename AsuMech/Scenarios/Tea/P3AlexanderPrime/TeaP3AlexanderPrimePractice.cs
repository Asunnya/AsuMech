namespace AsuMech.Scenarios.Tea.P3AlexanderPrime;

public enum P3Practice
{
    WholePhase,
    Inception,
    Wormhole,
}

public sealed record P3PracticeEntry(P3Practice Practice, string Label, float Start, string Covers);

// Each mechanic starts under Alexander Prime right after the tankbusters before it, with his target
// where the phase would have left it.
public static class TeaP3AlexanderPrimePractice
{
    public static readonly P3PracticeEntry[] All =
    [
        new(P3Practice.WholePhase, "Whole phase", 0f, "Alexander Prime's arrival to Divine Judgment."),
        new(P3Practice.Inception, "Inception", 22.0f,
            "The orbs, crystals and True Heart, the debuffs, Sacrament, Super Jump and the swords."),
        new(P3Practice.Wormhole, "Wormhole", 111.5f,
            "Limit Cut, the chakrams and wormholes, Sacrament, Apocalyptic Ray, Enumeration, "
            + "Mega Holy and Divine Judgment."),
    ];

    public static P3PracticeEntry Of(P3Practice practice) => All[(int)practice];

    private const float AlexanderPrimeIsBackAfterInception = 91.6f;

    public static float RunEnd(P3Practice practice) => practice == P3Practice.Inception ? AlexanderPrimeIsBackAfterInception : float.MaxValue;

    // Whether a timeline moment is part of the run.
    public static bool Covers(P3Practice practice, float time) => time >= Of(practice).Start && time < RunEnd(practice);
}
