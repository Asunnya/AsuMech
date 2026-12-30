using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Top.P2PartySynergy;

public class TopP2PartySynergyLpduAi(TopP2PartySynergyLpduAi.Layout layout) : IScenarioAi<TopP2PartySynergyState>
{
    public sealed record Layout(
        string Name, Dictionary<PartyRole, Vector2> LineUp, PartyRole[] WestPriority,
        PlaystationSymbol[] RowsFromTheEye, bool StackNearestTheEyeSwaps);

    public string Name => layout.Name;

    private TopP2PartySynergyState state = null!;

    public void Run(TopP2PartySynergyState s, SimWorld world)
    {
        state = s;
        var ai = new AiManager(world);
        ai.Move(1f, LineUpForTheSymbols, jitter: 0.7f);
        ai.Move(11f, AttackDodge, arrivalTime: 14.8f);
        ai.Move(16f, SpreadPositions, arrivalTime: 21.5f);
        ai.Move(23f, KnockbackPositions, arrivalTime: 28.4f);
        ai.Move(30f, StackPositions, arrivalTime: 33f);
    }

    private IAiMove LineUpForTheSymbols()
        => AiMove.Create(PerRole.All.OrderBy(role => (int)role).Select(role => (Vector2?)layout.LineUp[role]).ToArray()).NaturalOrder();

    private List<PartyRole> PairsFromTheEye()
        => layout.RowsFromTheEye.SelectMany(symbol => new[] { state.Order[2 * (int)symbol], state.Order[2 * (int)symbol + 1] }).ToList();

    private IAiMove AttackDodge()
    {
        return AiMove.All(new(0, -1f))
                     .ApplyPositions(
                         AttackSafeCardinal,
                         AttackSafeSpot
                     );
    }

    private IAiMove SpreadPositions()
    {
        return AiMove.Create(
                         new(-11, -16),
                         new(11, -16),
                         new(-11, -5.5f),
                         new(11, -5.5f),
                         new(-11, 5.5f),
                         new(11, 5.5f),
                         new(-11, 16),
                         new(11, 16)
                     )
                     .Assignments(PairsFromTheEye())
                     .ApplySwaps(SwapForWestPriority, FullCrossOnFarGlitch)
                     .ApplyPositions(GlitchGeometry, state.NewNorthA.Apply);
    }

    private IAiMove KnockbackPositions()
    {
        return AiMove.Create(
                         new(-2, 0),
                         new(2, 0),
                         new(-2, 0),
                         new(2, 0),
                         new(-2, 0),
                         new(2, 0),
                         new(-2, 0),
                         new(2, 0)
                     )
                     .Assignments(PairsFromTheEye())
                     .ApplySwaps(SwapForWestPriority, FullCrossOnFarGlitch, SplitSameSideStacks)
                     .ApplyPositions(AdjustKbForFarGlitch, state.NewNorthB.Apply);
    }

    private IAiMove StackPositions()
    {
        return AiMove.Create(
                         new(-15, 0),
                         new(15, 0),
                         new(-15, 0),
                         new(15, 0),
                         new(-15, 0),
                         new(15, 0),
                         new(-15, 0),
                         new(15, 0)
                     )
                     .Assignments(PairsFromTheEye())
                     .ApplySwaps(SwapForWestPriority, FullCrossOnFarGlitch, SplitSameSideStacks)
                     .ApplyPositions(AdjustKbForFarGlitch, state.NewNorthB.Apply);
    }

    private void AttackSafeCardinal(IAiPositions move)
    {
        state.AttackDir.Rotate(1).Apply(move);
    }

    private void AttackSafeSpot(IAiPositions move)
    {
        float mul;
        if (state.AttackF == OmegaAttack.Legs)
            mul = state.AttackM == OmegaAttack.Sword ? 2.5f : -2.5f;
        else
            mul = state.AttackM == OmegaAttack.Sword ? -17f : -10f;
        move.Multiply(mul);
    }

    private void SwapForWestPriority(IAiRoles s)
    {
        for (int i = 0; i < 4; i++)
        {
            if (WestPriority(s.RoleAt(2 * i)) > WestPriority(s.RoleAt(2 * i + 1)))
            {
                s.ByPosition(2 * i, 2 * i + 1);
            }
        }
    }

    private void FullCrossOnFarGlitch(IAiRoles s)
    {
        if (state.Glitch == GlitchType.Far)
        {
            s.ByPosition(1, 7);
            s.ByPosition(3, 5);
        }
    }

    private void GlitchGeometry(IAiPositions move)
    {
        if (state.Glitch == GlitchType.Far)
        {
            var mul = 18f / 11;
            move.MultiplyX(2, mul);
            move.MultiplyX(3, mul);
            move.MultiplyX(4, mul);
            move.MultiplyX(5, mul);
        }
    }

    private void SplitSameSideStacks(IAiRoles s)
    {
        var pos0 = s.PositionOf(state.Stacks[0]);
        var pos1 = s.PositionOf(state.Stacks[1]);
        if ((pos0 + pos1) % 2 != 0) return;
        var swapped = layout.StackNearestTheEyeSwaps ? Math.Min(pos0, pos1) : Math.Max(pos0, pos1);
        s.ByPosition(swapped, TetherPartnerAfterCross(swapped));
    }

    private int TetherPartnerAfterCross(int position)
    {
        return state.Glitch == GlitchType.Far ? 7 - position : position ^ 1;
    }

    private void AdjustKbForFarGlitch(IAiPositions move)
    {
        if (state.Glitch == GlitchType.Mid)
            for (var i = 0; i < 4; i++)
                move.Rotate(i * 2 + 1, MathF.PI / 2);
        else
            move.Multiply(19f / 15);
    }

    private int WestPriority(PartyRole role) => Array.IndexOf(layout.WestPriority, role);

    public static readonly Layout Lpdu = new("LPDU",
        new()
        {
            [PartyRole.MainTank] = new(-4f, -3.6f), [PartyRole.OffTank] = new(4f, -3.6f),
            [PartyRole.RegenHealer] = new(-4f, -1.2f), [PartyRole.ShieldHealer] = new(4f, -1.2f),
            [PartyRole.MeleeDpsA] = new(-4f, 1.2f), [PartyRole.MeleeDpsB] = new(4f, 1.2f),
            [PartyRole.PhysRangedDps] = new(-4f, 3.6f), [PartyRole.CasterDps] = new(4f, 3.6f),
        },
        [
            PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps,
            PartyRole.CasterDps, PartyRole.MeleeDpsB, PartyRole.ShieldHealer, PartyRole.OffTank,
        ],
        [PlaystationSymbol.Cross, PlaystationSymbol.Square, PlaystationSymbol.Circle, PlaystationSymbol.Triangle],
        StackNearestTheEyeSwaps: false);

    public static readonly Layout Kr = new(TopKr.Name,
        TopKr.Priority.Select((role, i) => (role, i)).ToDictionary(slot => slot.role, slot => new Vector2((slot.i - 3.5f) * 2.5f, 4f)),
        TopKr.Priority,
        [PlaystationSymbol.Circle, PlaystationSymbol.Triangle, PlaystationSymbol.Square, PlaystationSymbol.Cross],
        StackNearestTheEyeSwaps: true);
}
