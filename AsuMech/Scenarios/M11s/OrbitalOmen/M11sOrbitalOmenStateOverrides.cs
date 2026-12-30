namespace AsuMech.Scenarios.M11s.OrbitalOmen;

// Pins the random rolls; null keeps the roll.
public sealed class M11sOrbitalOmenStateOverrides
{
    // Index into M11sOrbitalOmenState.Patterns.
    public int? Pattern { get; set; }

    // The KR strat's two versions; every other strat ignores it.
    public bool KrSecondOmen { get; set; }
}
