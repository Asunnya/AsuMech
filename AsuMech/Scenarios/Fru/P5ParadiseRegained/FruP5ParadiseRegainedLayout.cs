using System.Numerics;

namespace AsuMech.Scenarios.Fru.P5ParadiseRegained;

// Spots are for the first tower south, east side; the west side mirrors them.
public sealed record FruP5ParadiseRegainedLayout(
    string Name,
    string Group,
    float FirstTowerHealerDepthLightFirst,
    float FirstTowerHealerDepthDarkFirst,
    Vector3 SecondTowerMelee,
    Vector3 SecondTowerRanged)
{
    public static readonly FruP5ParadiseRegainedLayout Na = new(
        "H first / M1-R1 NW / M2-R2 NE; lines T-M-R-H", "NA",
        FirstTowerHealerDepthLightFirst: 7f,
        FirstTowerHealerDepthDarkFirst: 7f,
        SecondTowerMelee: new(5f, 0f, -4.5f),
        SecondTowerRanged: new(5.2f, 0f, -4.7f));

    public static readonly FruP5ParadiseRegainedLayout Lpdu = new(
        "EU · LPDU", "EU",
        FirstTowerHealerDepthLightFirst: 5.5f,
        FirstTowerHealerDepthDarkFirst: 8.5f,
        SecondTowerMelee: new(5.16f, 0f, -5.5f),
        SecondTowerRanged: new(5.66f, 0f, -5.8f));

    public float FirstTowerHealerDepth(bool darkFirst) => darkFirst ? FirstTowerHealerDepthDarkFirst : FirstTowerHealerDepthLightFirst;
}
