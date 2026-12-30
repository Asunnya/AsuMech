using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Umad.P2Forsaken.Ai;

public sealed class UmadP2ForsakenKrAi : IScenarioAi<UmadP2ForsakenState>
{
    public string Name => "KR · 09STOP";
    public string? Group => "KR";

    public void Run(UmadP2ForsakenState state, SimWorld world)
        => new UmadP2ForsakenRinonAiHelper(StackTowers, ConeTowers, UmadP2ForsakenRinonAiHelper.SouthFlexReorder)
        {
            Lineup = PairsWestAndEast,
        }.Run(state, world);

    private static readonly Vector2?[] StackTowers =
    [
        new(6f, -5.9f), new(8.2f, -8.2f), new(-4.1f, -5.1f), new(-8.2f, -8.2f),
        new(9.9f, -10.1f), new(1.9f, -8.4f), new(-1.3f, -6.7f), new(-1.3f, -6.7f),
    ];

    private static readonly Vector2?[] ConeTowers =
    [
        new(6.1f, -2.1f), new(6.2f, -9.3f), new(-6.1f, -2.1f), new(-6.2f, -9.3f),
        new(12.2f, 0f), new(4.8f, 5.1f), new(-4.8f, 5.1f), new(-12.2f, 0f),
    ];

    private static readonly Vector2?[] PairsWestAndEast =
    [
        new(-6.4f, 2.8f), new(-2.7f, 2.9f), new(-6.3f, 6f), new(-2.7f, 6f),
        new(2f, 2.9f), new(5.9f, 2.9f), new(2f, 6f), new(5.9f, 6.1f),
    ];
}
