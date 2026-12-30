using AsuMech.Scenarios.Fru.P4UsurperAndOracle;

namespace AsuMech.Tests;

// Picks the practice a P4 test plays and hands its overrides back. The Starts are where each
// mechanic's own times count from on the phase clock.
internal static class FruP4Tab
{
    public const float DarklitDragonsongStarts = 17.46f;
    public const float CrystallizeTimeStarts = 89.07f;

    public const int Na = 0;
    public const int NaPlayerTakesSomberDance = 1;
    public const int JpMana = 2;
    public const int EuLpdu = 3;
    public const int EuLpduPlayerTakesSomberDance = 4;
    public const int Kr = 5;

    public static FruP4UsurperAndOracleStateOverrides TabMaterialization(object overrides) => Pick(overrides, FruP4Practice.Materialization);
    public static FruP4UsurperAndOracleStateOverrides TabDarklitDragonsong(object overrides) => Pick(overrides, FruP4Practice.DarklitDragonsong);
    public static FruP4UsurperAndOracleStateOverrides TabCrystallizeTime(object overrides) => Pick(overrides, FruP4Practice.CrystallizeTime);

    private static FruP4UsurperAndOracleStateOverrides Pick(object overrides, FruP4Practice practice)
    {
        var picked = (FruP4UsurperAndOracleStateOverrides)overrides;
        picked.Practice = practice;
        return picked;
    }
}
