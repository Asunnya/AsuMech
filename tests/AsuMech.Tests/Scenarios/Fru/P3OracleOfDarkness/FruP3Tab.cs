using AsuMech.Scenarios.Fru.P3OracleOfDarkness;

namespace AsuMech.Tests;

// Picks the practice a P3 test plays and hands its overrides back.
internal static class FruP3Tab
{
    // Phase time of the moment each mechanic's own notes count from.
    public const float RelativityClock = 34.03f;
    public const float ApocalypseClock = 114.69f;

    public const int Na = 0;
    public const int JpMana = 1;
    public const int EuLpdu = 2;
    public const int Kr = 3;

    public static FruP3OracleOfDarknessStateOverrides TabUltimateRelativity(object overrides) => Pick(overrides, FruP3Practice.UltimateRelativity);
    public static FruP3OracleOfDarknessStateOverrides TabApocalypse(object overrides) => Pick(overrides, FruP3Practice.Apocalypse);

    private static FruP3OracleOfDarknessStateOverrides Pick(object overrides, FruP3Practice practice)
    {
        var picked = (FruP3OracleOfDarknessStateOverrides)overrides;
        picked.Practice = practice;
        return picked;
    }
}
