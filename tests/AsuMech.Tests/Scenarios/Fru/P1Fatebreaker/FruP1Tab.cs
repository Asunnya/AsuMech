using AsuMech.Scenarios.Fru.P1Fatebreaker;

namespace AsuMech.Tests;

// Picks the practice a P1 test plays and hands its overrides back.
internal static class FruP1Tab
{
    public const float TurnOfTheHeavensStarts = 41.48f;
    public const float FallOfFaithStarts = 85.64f;

    public const int Na = 0;
    public const int EuLpdu = 1;
    public const int Kr = 2;

    public static FruP1FatebreakerStateOverrides TabUtopianSky(object overrides) => Pick(overrides, P1Practice.UtopianSky);
    public static FruP1FatebreakerStateOverrides TabTurnOfTheHeavens(object overrides) => Pick(overrides, P1Practice.TurnOfTheHeavens);
    public static FruP1FatebreakerStateOverrides TabFallOfFaith(object overrides) => Pick(overrides, P1Practice.FallOfFaith);

    private static FruP1FatebreakerStateOverrides Pick(object overrides, P1Practice practice)
    {
        var picked = (FruP1FatebreakerStateOverrides)overrides;
        picked.Practice = practice;
        return picked;
    }
}
