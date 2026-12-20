using AsuMech.Core.Game.Ai;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Fru.P2QuadrupleSlap;

public sealed class FruP2QuadrupleSlapLpduAi : IScenarioAi<FruP2QuadrupleSlapState>
{
    public string Name => "EU · LPDU";
    public string Group => "EU";

    public void Run(FruP2QuadrupleSlapState state, SimWorld world) => new FruP2QuadrupleSlapAi().Run(state, world);
}
