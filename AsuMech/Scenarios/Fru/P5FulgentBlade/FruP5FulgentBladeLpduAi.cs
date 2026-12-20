using AsuMech.Core.Game.Ai;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Fru.P5FulgentBlade;

public sealed class FruP5FulgentBladeLpduAi : IScenarioAi<FruP5FulgentBladeState>
{
    public string Name => "EU · LPDU";
    public string Group => "EU";

    public void Run(FruP5FulgentBladeState state, SimWorld world) => new FruP5FulgentBladeAi().Run(state, world);
}
