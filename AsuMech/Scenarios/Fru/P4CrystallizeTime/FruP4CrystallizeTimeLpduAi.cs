using AsuMech.Core.Game.Ai;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Fru.P4CrystallizeTime;

public sealed class FruP4CrystallizeTimeLpduAi : IScenarioAi<FruP4CrystallizeTimeState>
{
    public string Name => "EU · LPDU";
    public string Group => "EU";

    private readonly FruP4CrystallizeTimeAi na = new();

    public void Run(FruP4CrystallizeTimeState state, SimWorld world) => na.Run(state, world);

    public void Tick(FruP4CrystallizeTimeState state, SimWorld world, float delta) => na.Tick(state, world, delta);
}
