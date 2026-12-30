using AsuMech.Scenarios.Fru.P2UsurperOfFrost;

namespace AsuMech.Tests;

// Picks the practice a P2 test plays and hands its overrides back.
internal static class FruP2Tab
{
    public const float DiamondDustStarts = 23.98f;
    public const float MirrorMirrorStarts = 76.17f;
    public const float LightRampantStarts = 124.84f;
    public const float IceVeilStarts = 177.26f;

    public const int Na = 0;
    public const int JpMana = 1;
    public const int EuLpdu = 2;
    public const int Kr = 3;

    public static FruP2UsurperOfFrostStateOverrides TabQuadrupleSlap(object overrides) => Pick(overrides, P2Practice.QuadrupleSlap);
    public static FruP2UsurperOfFrostStateOverrides TabDiamondDust(object overrides) => Pick(overrides, P2Practice.DiamondDust);
    public static FruP2UsurperOfFrostStateOverrides TabMirrorMirror(object overrides) => Pick(overrides, P2Practice.MirrorMirror);
    public static FruP2UsurperOfFrostStateOverrides TabLightRampant(object overrides) => Pick(overrides, P2Practice.LightRampant);
    public static FruP2UsurperOfFrostStateOverrides TabIceVeil(object overrides) => Pick(overrides, P2Practice.IceVeil);

    private static FruP2UsurperOfFrostStateOverrides Pick(object overrides, P2Practice practice)
    {
        var picked = (FruP2UsurperOfFrostStateOverrides)overrides;
        picked.Practice = practice;
        return picked;
    }
}
