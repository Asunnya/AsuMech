using AsuMech.Core.Game.Ai;

namespace AsuMech.Scenarios.Top.P5Delta;

public sealed class TopP5DeltaKrAi() : TopP5DeltaAi(Kr)
{
    private static readonly Layout Kr = new(TopKr.Name,
        [new(-10f, -7.2f), new(-10f, 7.2f), new(-13.5f, -2.7f), new(-13.5f, 2.7f), new(10f, -7.6f), new(10f, 7.6f), new(13.3f, -7.7f), new(13.3f, 7.7f)],
        [null, null, new(-10f, -2.7f), new(-10f, 2.7f), null, null, new(10f, -7.6f), new(10f, 7.6f)],
        [new(-10f, -2.7f), new(-10f, 2.7f), null, null, null, null, null, null],
        -11f, -11f, OuterPairsFixTheFists: true);

    protected override IAiMove MonitorPositions()
        => AiMove.Create(
            null, null, null, null,
            new(-4f, -15.9f),
            new(-4f, 15.9f),
            new(11f, -13f),
            new(11f, 13f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(FixTheFarFists)
        .ApplyPositions(AdjustEyePosition);

    protected override IAiMove SwivelDodge()
        => AiMove.Create(
            new(0.5f, 6.7f),
            new(-11.5f, 14.4f),
            new(3.2f, 18.5f),
            new(-3.2f, 18.5f),
            new(16.2f, 10.2f),
            new(-18.3f, 1.9f),
            new(10f, 16.4f),
            new(10f, -3f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(FixTheFarFists, SwivelSwaps, GreenTurnsClockwiseFromTheBeetle)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);

    private void GreenTurnsClockwiseFromTheBeetle(IAiRoles s)
    {
        if (state.EyeSpawn.Mul < 0)
            s.ByPosition(4, 5);
    }

    protected override void ScheduleTetherBreak(AiManager ai) => ai.Move(50f, BreakTheOuterGreenTether);

    private IAiMove BreakTheOuterGreenTether()
        => AiMove.Single(7, new(10f, 16.4f))
        .Assignments(state.TetherOrder)
        .ApplySwaps(FixTheFarFists, SwivelSwaps)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);

    protected override IAiMove ReturnToMiddle()
        => AiMove.Create(
            new(-0.7f, 5.7f),
            new(-0.7f, 6.5f),
            new(-0.7f, 7.3f),
            new(0.7f, 5.7f),
            new(8f, 4f),
            new(-9f, 1f),
            new(0.7f, 6.5f),
            new(0.7f, 7.3f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(SwivelSwaps, GreenTurnsClockwiseFromTheBeetle)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);

    protected override IAiMove BreakLastTether()
        => AiMove.Create(
            null, null, null, null,
            new(4f, 2.7f),
            new(-4f, 2.5f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(SwivelSwaps, GreenTurnsClockwiseFromTheBeetle)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
}
