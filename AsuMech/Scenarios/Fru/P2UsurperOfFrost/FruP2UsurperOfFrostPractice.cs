namespace AsuMech.Scenarios.Fru.P2UsurperOfFrost;

public enum P2Practice
{
    WholePhase,
    QuadrupleSlap,
    DiamondDust,
    MirrorMirror,
    LightRampant,
    IceVeil,
}

public sealed record P2PracticeEntry(P2Practice Practice, string Label, float Start, string Covers);

// Where each mechanic starts on the phase clock.
public static class FruP2UsurperOfFrostPractice
{
    // A second after the Ice Veil falls: a run is over a second after its last step, and P3 starts there.
    public const float PhaseEnd = 256.16f;

    public static readonly P2PracticeEntry[] All =
    [
        new(P2Practice.WholePhase, "Whole phase", 0f, "The Usurper's spawn to the Ice Veil's fall, on one Usurper."),
        new(P2Practice.QuadrupleSlap, "Quadruple Slap", 0f, "The Usurper appears and slaps her tank twice."),
        new(P2Practice.DiamondDust, "Diamond Dust", 23.98f, "The kick, icicles, Frigid Stones, the knockback, Sinbound Holy and the Twin cleaves on ice."),
        new(P2Practice.MirrorMirror, "Mirror, Mirror", 76.17f, "Hallowed Ray, the mirrors' Scythe Kicks and Houses of Light, and Banish III."),
        new(P2Practice.LightRampant, "Light Rampant", 124.84f, "The chains, towers, Luminous Hammers, orbs, Banish III and the House of Light."),
        new(P2Practice.IceVeil, "Ice Veil", 177.26f, "Absolute Zero, the crystals around the Ice Veil, and Gaia breaking it."),
    ];

    public static P2PracticeEntry Of(P2Practice practice) => All[(int)practice];

    // Where a run of `practice` stops: the next mechanic's start, or the phase's end.
    public static float RunEnd(P2Practice practice)
        => practice is P2Practice.WholePhase or P2Practice.IceVeil ? PhaseEnd : All[(int)practice + 1].Start;

    // Whether a phase-clock moment is part of the run.
    public static bool Covers(P2Practice practice, float time) => time >= Of(practice).Start && time < RunEnd(practice);
}
