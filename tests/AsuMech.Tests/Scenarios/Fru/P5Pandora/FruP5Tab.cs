using AsuMech.Scenarios.Fru.P5Pandora;

namespace AsuMech.Tests;

// Picks the practice a P5 test plays and hands its overrides back.
internal static class FruP5Tab
{
    // Phase time of the moment each mechanic's own notes count from. Polarizing Strikes keeps a
    // clock of its own, as it follows the towers by a little less than those notes have it.
    public const float FulgentBladeClock = 3.76f;
    public const float ParadiseClock = 41.15f;
    public const float ParadiseLinesClock = 40.97f;
    public const float PandorasBoxClock = 98.8f;
    public const float FulgentBlade2Clock = 117f;
    public const float Paradise2Clock = 158.48f;
    public const float Paradise2LinesClock = 158.43f;
    public const float FulgentBlade3Clock = 207.62f;
    public const float ParadiseLostClock = 249.02f;

    public const int Na = 0;
    public const int JpMana = 1;
    public const int EuLpdu = 2;
    public const int Kr = 3;

    public static FruP5PandoraStateOverrides TabFulgentBlade(object overrides) => Pick(overrides, FruP5Practice.FulgentBlade);
    public static FruP5PandoraStateOverrides TabParadiseRegained(object overrides) => Pick(overrides, FruP5Practice.ParadiseRegained);
    public static FruP5PandoraStateOverrides TabPandorasBox(object overrides) => Pick(overrides, FruP5Practice.PandorasBox);
    public static FruP5PandoraStateOverrides TabFulgentBlade2(object overrides) => Pick(overrides, FruP5Practice.FulgentBlade2);
    public static FruP5PandoraStateOverrides TabParadiseRegained2(object overrides) => Pick(overrides, FruP5Practice.ParadiseRegained2);
    public static FruP5PandoraStateOverrides TabFulgentBlade3(object overrides) => Pick(overrides, FruP5Practice.FulgentBlade3);
    public static FruP5PandoraStateOverrides TabParadiseLost(object overrides) => Pick(overrides, FruP5Practice.ParadiseLost);

    private static FruP5PandoraStateOverrides Pick(object overrides, FruP5Practice practice)
    {
        var picked = (FruP5PandoraStateOverrides)overrides;
        picked.Practice = practice;
        return picked;
    }
}
