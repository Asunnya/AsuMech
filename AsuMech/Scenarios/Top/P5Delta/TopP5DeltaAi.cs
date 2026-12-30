using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Core.Native.Interfaces;
using static AsuMech.Scenarios.Top.TopConstants.Geometry;

namespace AsuMech.Scenarios.Top.P5Delta;

public class TopP5DeltaAi(TopP5DeltaAi.Layout layout) : IScenarioAi<TopP5DeltaState>
{
    public sealed record Layout(
        string Name,
        Vector2[] Lineup,
        Vector2?[] FistSpots,
        Vector2?[] FirstPopStacks,
        float BeyondDefenceStep,
        float MonitorBeyondDefenceStep,
        bool OuterPairsFixTheFists = false);

    public static readonly Layout Standard = new("Standard",
        [new(-6f, -3f), new(-6f, 3f), new(-10f, -7f), new(-10f, 7f), new(4f, -6f), new(4f, 6f), new(9.5f, -10f), new(9.5f, 10f)],
        [new(-10f, -3f), new(-10f, 3f), null, null, new(8.5f, -10f), new(8.5f, 10f), null, null],
        [null, null, new(-10f, -3f), new(-10f, 3f), null, null, null, null],
        -11f, -11f);

    public static readonly Layout Lpdu = new("LPDU",
        [new(-7.5f, -3.7f), new(-7.5f, 3.7f), new(-12.2f, -2.2f), new(-12.2f, 2.2f), new(6.7f, -3.7f), new(6.7f, 3.7f), new(11.5f, -9f), new(11.5f, 9f)],
        [new(-12.2f, -5.5f), new(-12.2f, 5.5f), null, null, new(10.5f, -9f), new(10.5f, 9f), null, null],
        [new(-12.2f, -2.2f), new(-12.2f, 2.2f), null, null, null, null, null, null],
        -11f, 13f);

    public TopP5DeltaAi() : this(Standard) { }

    public virtual string Name => layout.Name;

    protected TopP5DeltaState state = null!;

    public void Run(TopP5DeltaState s, SimWorld world)
    {
        state = s;
        var ai = new AiManager(world);
        ai.Move(0.5f, InitialPositions);
        ai.Move(13f, TetherPrePosition);
        ai.Move(21f, FistResolveSlots);
        ai.Move(28.8f, TetherResolveStep);
        ai.Move(31.2f, HyperPulseBaitArms);
        ai.Move(36.2f, HyperPulseDodge, 0);
        ai.Move(38.4f, MonitorPositions);
        ai.Move(40, MonitorAdjustment, 0);
        ai.Move(46f, SwivelDodge);
        ScheduleTetherBreak(ai);
        ai.Move(56f, ReturnToMiddle);
        ai.Move(56.5f, TankForward);
        ai.Move(61.0f, BreakLastTether);
        MarkTheHelloWorldTethers(ai);
    }

    private void MarkTheHelloWorldTethers(AiManager ai)
    {
        if (state.NearWorldMarker is null && state.DistantWorldMarker is null) return;
        ai.Automarker(10.6f, HelloWorldMarkers);
        ai.Automarker(56f, () => new Dictionary<PartyRole, Sign>());
    }

    private Dictionary<PartyRole, Sign> HelloWorldMarkers()
    {
        var marks = new Dictionary<PartyRole, Sign>();
        if (state.NearWorldMarker is { } near) marks[state.NearWorldRole] = near;
        if (state.DistantWorldMarker is { } distant) marks[state.FarWorldRole] = distant;
        return marks;
    }

    private void FixTheCloseFists(IAiRoles s)
    {
        if (state.FistColors[0] == state.FistColors[2])
            s.ByPosition(layout.OuterPairsFixTheFists ? 2 : 0, layout.OuterPairsFixTheFists ? 3 : 1);
    }

    protected void FixTheFarFists(IAiRoles s)
    {
        if (state.FistColors[4] == state.FistColors[6])
            s.ByPosition(layout.OuterPairsFixTheFists ? 6 : 4, layout.OuterPairsFixTheFists ? 7 : 5);
    }

    private void BeyondDefence(IAiPositions move)
    {
        if (state.BeyondDefenseTarget is not { } beyondDefenseTarget) return;
        move.AddX(beyondDefenseTarget, state.BeyondDefenseTowardFinalOmega ? TowardFinalOmega : beyondDefenseTarget == state.PlayerMonitorRole ? layout.MonitorBeyondDefenceStep : layout.BeyondDefenceStep);
    }

    private void PlayerMonitorOffset(IAiPositions move)
    {
        move.AddY(state.PlayerMonitorRole, 2);
    }

    private void PlayerMonitorFacing(IAiPositions move)
    {
        move.AddX(state.PlayerMonitorRole, 1.2f * state.PlayerMonitorSide.Mul * state.OmegaMonitorSide.Mul);
    }

    private void OmegaMonitorSafeSide(IAiPositions move)
    {
        var mul = -state.OmegaMonitorSide.Mul * state.EyeSpawn.Mul;
        move.MultiplyY(0, mul);
        move.MultiplyY(1, mul);
        move.MultiplyY(2, mul);
        move.MultiplyY(3, mul);
    }

    protected void SwivelSafeSide(IAiPositions move)
    {
        move.MultiplyY(state.SwivelCannonSide.Mul * state.EyeSpawn.Mul);
    }

    protected void SwivelSwaps(IAiRoles s)
    {
        s.ByRole(state.TetherOrder[0], state.FarWorldRole);
        s.ByRole(state.FarWorldTetherIndex == 1 ? state.TetherOrder[0] : state.TetherOrder[1] , state.NearWorldRole);
        // make safe side plant consistent for Swivel Cannon
        if (state.SwivelCannonSide.Mul * state.EyeSpawn.Mul > 0)
            s.ByPosition(6, 7);
    }

    private void SwivelCannonAdjust(IAiPositions move)
    {
        var cannonMul = state.SwivelCannonSide.Mul * state.EyeSpawn.Mul;
        // 4/5 should not be adjusted by swivel side, so pre-unadjust it
        move.MultiplyY(4, cannonMul);
        move.MultiplyY(5, cannonMul);
    }

    protected void AdjustEyePosition(IAiPositions move)
    {
        move.MultiplyX(state.EyeSpawn.Mul);
    }

    private IAiMove InitialPositions()
    {
        return AiMove.Create(
            new(-2.10f, -5.08f),
            new(2.10f, -5.08f),
            new(-0.7f, 5.7f),
            new(-0.7f, 6.5f),
            new(-0.7f, 7.3f),
            new(0.7f, 5.7f),
            new(0.7f, 6.5f),
            new(0.7f, 7.3f)
        ).NaturalOrder();
    }

    private IAiMove TetherPrePosition()
    {
        return AiMove.Create(layout.Lineup.Cast<Vector2?>().ToArray())
        .Assignments(state.TetherOrder)
        .ApplyPositions(AdjustEyePosition);
    }

    private IAiMove FistResolveSlots()
    {
        return AiMove.Create(layout.FistSpots)
        .Assignments(state.TetherOrder)
        .ApplySwaps(FixTheCloseFists, FixTheFarFists)
        .ApplyPositions(AdjustEyePosition);
    }

    private IAiMove TetherResolveStep()
    {
        return AiMove.Create(layout.FirstPopStacks)
        .Assignments(state.TetherOrder)
        .ApplySwaps(FixTheCloseFists)
        .ApplyPositions(AdjustEyePosition);
    }

    private IAiMove HyperPulseBaitArms()
    {
        return AiMove.Create(
            ArmUnitPlacements.Select((placement, i) =>
                                         placement.MoveForward(0.5f)
                                                  .RotateAroundOrigin(
                                                      0.15f * state.ArmRotations[i].Mul * state.EyeSpawn.Mul)
                                                  .Position2)
                             .Prepend(new Vector2(0f, 6f))
                             .Prepend(new Vector2(0f, -6f))
                             .Cast<Vector2?>()
                             .ToArray()
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(FixTheCloseFists, FixTheFarFists)
        .ApplyPositions(AdjustEyePosition);
    }

    private IAiMove HyperPulseDodge()
    {
        return AiMove.Create(
            new(0, 1f), 
            new(0, 1f),
            new(0, 1f),
            new(0, 1f),
            new(0, -12),
            new(0, 12),
            new(9, -10),
            new(9, 10)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(FixTheFarFists)
        .ApplyPositions(BeyondDefence, PlayerMonitorOffset, OmegaMonitorSafeSide, AdjustEyePosition);
    }

    protected virtual IAiMove MonitorPositions()
    {
        return AiMove.Create(
            null, null, null, null,
            new(-10, -12),
            new(-10, 12),
            new(10, -12),
            new(10, 12)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(FixTheFarFists)
        .ApplyPositions(AdjustEyePosition);
    }

    private IAiMove MonitorAdjustment()
    {
        return AiMove.Single(state.PlayerMonitorRole, new(0f, 1f))
        .ApplyPositions(
            BeyondDefence,
            PlayerMonitorOffset,
            PlayerMonitorFacing, // move monitor player a little so they face their monitor properly
            OmegaMonitorSafeSide,
            AdjustEyePosition
        );
    }

    protected virtual IAiMove SwivelDodge()
    {
        return AiMove.Create(
            new(0f, 19f), // far
            new(0f, 6f),  // near
            new(9.5f, 17f),
            new(9.5f, 17f),
            new(-9.5f, -9.5f),
            new(-9.5f, 9.5f),
            new(16f, 10f),
            new(-19f, 1f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(SwivelSwaps, FixTheFarFists)
        .ApplyPositions(SwivelCannonAdjust, SwivelSafeSide, AdjustEyePosition);
    }

    protected virtual void ScheduleTetherBreak(AiManager ai)
    {
        ai.Move(50f, RescueUnsafe);
    }

    protected virtual IAiMove RescueUnsafe()
    {
        return AiMove.Single(
            state.SwivelCannonSide.Mul * state.EyeSpawn.Mul > 0 ? 4 : 5,
            new(-9.5f, 3.5f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(FixTheFarFists)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    protected virtual IAiMove ReturnToMiddle()
    {
        return AiMove.Create(
            new(-0.7f, 5.7f),
            new(-0.7f, 6.5f),
            new(-0.7f, 7.3f),
            new(0.7f, 5.7f),
            new(0.7f, 6.5f),
            new(0.7f, 7.3f),
            new(8f, 4f),
            new(-9f, 1f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(SwivelSwaps)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    private IAiMove TankForward()
    {
        return AiMove.Single(PartyRole.OffTank, new(0, -8f))
            .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    protected virtual IAiMove BreakLastTether()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(4f, 2.7f),
            new(-4f, 2.5f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(SwivelSwaps)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    private const float TowardFinalOmega = 13f;
}
