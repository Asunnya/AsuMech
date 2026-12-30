using System.Numerics;
using System.Runtime.CompilerServices;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Top.P6AlphaOmega.TopP6AlphaOmegaAi;

namespace AsuMech.Scenarios.Top.P6WaveCannon2;

public sealed class TopP6WaveCannon2KrAi : IScenarioAi<TopP6WaveCannon2State>
{
    public string Name => TopKr.Name;

    private const float CosmoArrowCast = 1.9f;
    private const float FirstLasers = 19.07f;
    private const float WildCharge = 21.6f;
    private const float MovePrompt = 0.3f;

    private AiManager ai = null!;

    public void Run(TopP6WaveCannon2State state, SimWorld world)
    {
        ai = new AiManager(world);
        foreach (var (role, sx, sz, lane) in Layout.Kr.ArrowTwoSeats)
        {
            var besideNorthSouthLine = lane == ArrowTwoLane.BesideNorthSouthLine;
            if (state.InFirst) StartInsideThenSplit(role, sx, sz, besideNorthSouthLine);
            else StartOutsideThenSplit(role, sx, sz, besideNorthSouthLine);
        }
        ai.Move(WildCharge + MovePrompt, WildChargeStack, arrivalTime: 27f);
    }

    private void StartInsideThenSplit(PartyRole role, int sx, int sz, bool besideNorthSouthLine)
    {
        var gap = GapFromPartner(sx, sz, besideNorthSouthLine);
        Go(1f, role, Diagonal(sx, sz, 6.5f, gap));
        Go(ArrowPulses[0] + 0.1f, role, Diagonal(sx, sz, 3.5f, gap * 0.5f));
        Go(ArrowPulses[2] + 0.05f, role, SplitSpot(sx, sz, besideNorthSouthLine, 6.5f, SplitAlongLine));
        Go(ArrowPulses[4] + 0.1f, role, SplitSpot(sx, sz, besideNorthSouthLine, SplitBesideLine, SplitAlongLine));
        Go(ArrowPulses[5] + 0.1f, role, SecondProteanSpot(sx, sz, besideNorthSouthLine));
    }

    private void StartOutsideThenSplit(PartyRole role, int sx, int sz, bool besideNorthSouthLine)
    {
        var gap = GapFromPartner(sx, sz, besideNorthSouthLine);
        Go(1f, role, Diagonal(sx, sz, 8.5f, gap));
        Go(ArrowPulses[0] + 0.1f, role, Diagonal(sx, sz, 11.5f, gap));
        Go(ArrowPulses[2] + 0.1f, role, SplitSpot(sx, sz, besideNorthSouthLine, 6f, 9f));
        Go(ArrowPulses[3] + 0.1f, role, SplitSpot(sx, sz, besideNorthSouthLine, SplitBesideLine, SplitAlongLine));
        Go(FirstLasers - CosmoArrowCast + 0.05f, role, SecondProteanSpot(sx, sz, besideNorthSouthLine));
    }

    private void Go(float sinceCast, PartyRole role, Vector2 spot, [CallerLineNumber] int line = 0)
        => ai.Move(CosmoArrowCast + sinceCast + MovePrompt, () => AiMove.Single(role, spot), jitter: 0.15f, line: line);

    private static IAiMove WildChargeStack()
        => AiMove.Create(
            new(0f, 9f), new(0f, 9f),
            new(0f, 11f), new(0f, 11f), new(0f, 11f), new(0f, 11f), new(0f, 11f), new(0f, 11f)
        ).NaturalOrder();
}
