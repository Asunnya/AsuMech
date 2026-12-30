using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Top.P5Sigma;

public sealed class TopP5SigmaKrAi : TopP5SigmaAi
{
    private static readonly int[] ColumnsLeftToRight = [2, 3, 1, 0];

    public override string Name => TopKr.Name;

    protected override IReadOnlyList<PartyRole> CongaOrder => TopKr.Priority;

    protected override void SignalTheBindSides(AiManager ai) { }

    protected override IAiMove Lineup()
    {
        const float upper = 5.8f, lower = 8.7f;
        return AiMove.Create(
            new(4.4f, upper), new(4.4f, lower),
            new(1.5f, upper), new(1.5f, lower),
            new(-4.4f, upper), new(-4.4f, lower),
            new(-1.5f, upper), new(-1.5f, lower)
        )
        .Assignments(PairsLeftToRight())
        .ApplyPositions(state.NewNorthA.Apply);
    }

    protected override IReadOnlyList<PartyRole> WaveCannonAssignments()
    {
        var upperAndLower = PairsLeftToRight();
        int[] unmarked = [state.FirstMissing, state.SecondMissing];
        var fullPairs = ColumnsLeftToRight.Where(pair => unmarked.All(slot => slot / 2 != pair)).ToList();
        var halfPairs = ColumnsLeftToRight.Where(pair => !fullPairs.Contains(pair)).ToList();
        PartyRole Unmarked(int pair) => state.Order[unmarked.First(slot => slot / 2 == pair)];
        PartyRole Marked(int pair) => state.Order[unmarked.First(slot => slot / 2 == pair) ^ 1];
        return
        [
            upperAndLower[2 * fullPairs[0]],
            Unmarked(halfPairs[0]),
            upperAndLower[2 * fullPairs[1] + 1],
            Marked(halfPairs[1]),
            upperAndLower[2 * fullPairs[0] + 1],
            Marked(halfPairs[0]),
            upperAndLower[2 * fullPairs[1]],
            Unmarked(halfPairs[1]),
        ];
    }

    protected override IAssignStep KnockbackSpots()
        => state.GlitchType == GlitchType.Mid
               ? AiMove.Create(
                   new(0.7f, 1.5f), new(1.5f, 0.7f), new(-0.7f, 1.5f), new(-1.5f, 0.7f),
                   new(-1.5f, 0.7f), new(0.7f, -1.5f), new(1.5f, 0.7f), new(-0.7f, -1.5f))
               : AiMove.Create(
                   new(1.2f, 1.2f), new(1.2f, 1.2f), new(-1.2f, 1.2f), new(-1.2f, 1.2f),
                   new(-1.8f, 0f), new(0f, -1.8f), new(1.8f, 0f), new(0f, -1.8f));

    protected override IAssignStep TowerSpots()
        => state.GlitchType == GlitchType.Mid
               ? AiMove.Create(
                   new(6.5f, 15.7f), new(15.7f, 6.5f), new(-6.5f, 15.7f), new(-15.7f, 6.5f),
                   new(-15.7f, 6.5f), new(6.5f, -15.7f), new(15.7f, 6.5f), new(-6.5f, -15.7f))
               : AiMove.Create(
                   new(13.7f, 13.1f), new(13.1f, 13.7f), new(-13.7f, 13.1f), new(-13.1f, 13.7f),
                   new(-19f, -1f), new(-1f, -19f), new(19f, -1f), new(1f, -19f));

    protected override RoleList BuildMarkingsOrder(SimParty party)
    {
        var hellos = state.HelloWorldTargets;
        var free = TopKr.Priority.Where(role => !hellos.Contains(role)).ToList();
        var binds = free.Where(role => state.DynamisTargets.Contains(role)).Take(3).ToList();
        return new(party, [.. binds, .. free.Except(binds), hellos[0], hellos[1]]);
    }

    protected override Dictionary<PartyRole, Sign> MarkerMapping()
    {
        Sign[] signs = [Sign.Bind1, Sign.Bind2, Sign.Bind3, Sign.Attack1, Sign.Attack2, Sign.Attack3];
        return signs.Select((sign, i) => (sign, i)).ToDictionary(mark => markingsOrder[mark.i], mark => mark.sign);
    }

    protected override IAiMove RearLasersPrePosition() => BindsNorthNumbersSouth(6.5f, 17f);

    protected override IAiMove AdjustForLegs()
        => state.OmegaFAttack == OmegaAttack.Staff ? AiMove.Create().NaturalOrder() : BindsNorthNumbersSouth(2f, 18f);

    private IAiMove BindsNorthNumbersSouth(float x, float z)
        => AiMove.Create(
            new(x, -z), new(x, -z), new(x, -z),
            new(-x, z), new(-x, z), new(-x, z),
            new(-x, z),
            new(x, -z)
        )
        .Assignments(markingsOrder.List)
        .ApplyPositions(SpinnerRotation, state.NewNorthB.Apply);

    protected override IAiMove HelloWorldPositions()
        => AiMove.Create(
            new(-13.4f, -13f),
            new(0f, -18f),
            new(13.4f, -13f),
            new(0f, 19.6f),
            new(16.5f, 10.4f),
            new(10.2f, 16.7f),
            new(19.3f, 0f),
            new(0f, -9.2f)
        )
        .Assignments(markingsOrder.List)
        .ApplyPositions(SpinnerRotation, BindsKeepTheirSide, state.NewNorthB.Apply);

    private void BindsKeepTheirSide(IAiPositions move)
    {
        move.MultiplyX(0, state.SpinnerRotation.Mul);
        move.MultiplyX(2, state.SpinnerRotation.Mul);
    }
}
