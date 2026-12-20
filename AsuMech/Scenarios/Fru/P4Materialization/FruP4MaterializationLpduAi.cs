using AsuMech.Core.Game.Ai;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Fru.P4Materialization;

public sealed class FruP4MaterializationLpduAi : IScenarioAi<FruP4MaterializationState>
{
    public string Name => "EU · LPDU";
    public string Group => "EU";

    public void Run(FruP4MaterializationState state, SimWorld world) => new FruP4MaterializationAi().Run(state, world);
}
