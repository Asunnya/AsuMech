using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.M12s.CurtainCall.M12sCurtainCallScenario;

namespace AsuMech.Scenarios.M12s.CurtainCall;

public sealed class M12sCurtainCallAi : IScenarioAi<M12sCurtainCallState>
{
    public string Name => "Toxic Friends";

    private static readonly Vector2[] AlongTheNorthEdge = [new(-9f, -13.5f), new(-1.3f, -13.5f), new(6.2f, -13.5f), new(8.8f, -6.8f), new(0.4f, -5.7f)];
    private static readonly Vector2[] AroundTheNorthwestPlatform = [new(-6.3f, -3.6f), new(-6.3f, -12.3f), new(-14f, -13.5f), new(-14f, -6.3f), new(-6.7f, -6f)];
    private static readonly Vector2[] InTheCleaveOnCardinals = [new(-8.4f, -14f), new(-7.2f, -5f), new(0.3f, 1.5f), new(-4.7f, 9.4f)];
    private static readonly Vector2[] BesideTheHeadOnCardinals = [new(3.6f, -14f), new(8.4f, -6.6f), new(15.4f, -0.2f), new(8.5f, 5.9f)];
    private static readonly Vector2[] InTheCleaveOnIntercardinals = [new(0.1f, -4.3f), new(7.1f, 1f), new(0f, 4.2f), new(-7.1f, 1f)];
    private static readonly Vector2[] BesideTheHeadOnIntercardinals = [new(5.8f, -14.3f), new(14.1f, -9f), new(5.8f, 14.1f), new(14f, 8.8f)];
    private static readonly float[] ChainRows = [-14f, -5f, 5f, 14f];
    private static readonly Vector2[] Huddle =
        [new(0f, -0.6f), new(0.6f, 0f), new(0f, 0.6f), new(-0.6f, 0f), new(0.45f, -0.45f), new(0.45f, 0.45f), new(-0.45f, 0.45f), new(-0.45f, -0.45f)];
    private const float ChainEdge = 19f;
    private const float CornerX = 18f;
    private const float CornerZ = 13.5f;
    private const float Reaction = 0.5f;
    private const float LegPause = 0.05f;
    private const float TheFourthPuddleHasLanded = 3.15f;

    private M12sCurtainCallState state = null!;

    public void Run(M12sCurtainCallState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(role => OnTheTrail(0, role)));
        for (var w = 1; w < SpotlightAt.Length; w++)
        {
            var wave = w;
            ai.Move(SpotlightAt[wave - 1] + 0.05f, () => ByRole(role => OnTheTrail(wave, role)));
        }
        WalkToTheGrotesquerieSpots(ai);
        ai.Move(BurstingSpreadsAt + 0.15f, () => ByRole(role => Huddle[(int)role]));
        ai.Move(ChainsAt + Reaction, () => ByRole(ChainBreakingSpot), jitter: 0f);
        ai.Move(ChainsAt + 3.35f, () => ByRole(SafeCorner), sprint: true);
        ai.Move(BurstHitsAt + 1f, () => ByRole(role => new Vector2(0f, -5f) + Huddle[(int)role]));
    }

    private Vector2 Mirror(Vector2 p) => new(p.X * state.DragonSide, p.Y);

    private Vector2 OnTheTrail(int wave, PartyRole role)
        => (state.CardinalPlatforms ? AlongTheNorthEdge : AroundTheNorthwestPlatform)[wave] + Huddle[(int)role];

    private static int IndexInRole(PartyRole role)
        => Array.IndexOf(role.IsDps() ? M12sCurtainCallState.Dps : M12sCurtainCallState.Supports, role);

    private Vector2 GrotesquerieSpot(PartyRole role)
    {
        var (inTheCleave, besideTheHead) = state.CardinalPlatforms
            ? (InTheCleaveOnCardinals, BesideTheHeadOnCardinals)
            : (InTheCleaveOnIntercardinals, BesideTheHeadOnIntercardinals);
        return Mirror((state.HasRotting(role) ? inTheCleave : besideTheHead)[IndexInRole(role)]);
    }

    private static readonly Vector2[] CornersOfTheMiddle = [new(-6f, -4f), new(6f, -4f), new(6f, 4f), new(-6f, 4f)];

    private void WalkToTheGrotesquerieSpots(AiManager ai)
    {
        var floor = new M12sBrokenFloor(state.CardinalPlatforms);
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            var from = OnTheTrail(SpotlightAt.Length - 1, role);
            var at = SpotlightAt[^2] + TheFourthPuddleHasLanded;
            foreach (var stop in floor.RouteAroundTheHoles(from, GrotesquerieSpot(role), CornersOfTheMiddle))
            {
                ai.Move(at, () => ByRole(r => r == role ? stop : null), jitter: 0f);
                at += Vector2.Distance(from, stop) / AiManager.RunSpeed + LegPause;
                from = stop;
            }
        }
    }

    private static int Side(PartyRole role) => role.IsDps() ? 1 : -1;

    private Vector2? ChainBreakingSpot(PartyRole role)
    {
        var support = role.IsDps() ? state.ChainPartner[role] : role;
        return new Vector2(Side(role) * ChainEdge, ChainRows[IndexInRole(support)]);
    }

    private Vector2? SafeCorner(PartyRole role)
        => new Vector2(Side(role) * CornerX, state.SafeCornerZ(Side(role)) * CornerZ) + Huddle[(int)role];

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
