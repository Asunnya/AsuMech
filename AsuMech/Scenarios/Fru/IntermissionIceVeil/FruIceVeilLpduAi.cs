using AsuMech.Core.Game.Ai;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Fru.IntermissionIceVeil;

public sealed class FruIceVeilLpduAi : IScenarioAi<FruIceVeilState>
{
    public string Name => "EU · LPDU";
    public string Group => "EU";

    public void Run(FruIceVeilState state, SimWorld world) => new FruIceVeilAi().Run(state, world);
}
