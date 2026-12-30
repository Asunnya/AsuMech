using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.M12s.CurtainCall.M12sCurtainCallScenario;

namespace AsuMech.Scenarios.M12s.CurtainCall;

public sealed class M12sCurtainCallAi(bool korean = false) : IScenarioAi<M12sCurtainCallState>, IM12sWaymarkStrat
{
    public string Name => korean ? M12sKr.Name : "Toxic Friends";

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
        if (korean && !state.CardinalPlatforms) KrStepBetweenTheHoles(ai);
        WalkToTheGrotesquerieSpots(ai);
        if (korean) ai.Move(SpotlightAt[^1] + TheFourthPuddleHasLanded + 0.1f, () => ByRole(role => KrWaitsOutTheLastPuddle(role) ? GrotesquerieSpot(role) : null), jitter: 0f);
        ai.Move(BurstingSpreadsAt + 0.15f, () => ByRole(role => Huddle[(int)role]));
        ai.Move(ChainsAt + Reaction, () => ByRole(ChainBreakingSpot), jitter: 0f);
        ai.Move(ChainsAt + 3.35f, () => ByRole(SafeCorner), sprint: true);
        ai.Move(BurstHitsAt + 1f, () => ByRole(role => new Vector2(0f, -5f) + Huddle[(int)role]));
    }

    private Vector2 Mirror(Vector2 p) => new(p.X * state.DragonSide, p.Y);

    private Vector2 OnTheTrail(int wave, PartyRole role)
        => (korean ? (state.CardinalPlatforms ? KrRoundTheNorthwestToTheNortheast : KrRoundTheNorthwestPlatform) : state.CardinalPlatforms ? AlongTheNorthEdge : AroundTheNorthwestPlatform)[wave] + Huddle[(int)role];

    private static int IndexInRole(PartyRole role)
        => Array.IndexOf(role.IsDps() ? M12sCurtainCallState.Dps : M12sCurtainCallState.Supports, role);

    private Vector2 GrotesquerieSpot(PartyRole role)
    {
        var (inTheCleave, besideTheHead) = state.CardinalPlatforms
            ? korean ? (KrInTheCleaveOnCardinals, KrBesideTheHeadOnCardinals) : (InTheCleaveOnCardinals, BesideTheHeadOnCardinals)
            : korean ? (KrInTheCleaveOnIntercardinals, KrBesideTheHeadOnIntercardinals) : (InTheCleaveOnIntercardinals, BesideTheHeadOnIntercardinals);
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
            foreach (var stop in floor.RouteAroundTheHoles(from, korean && KrWaitsOutTheLastPuddle(role) ? Mirror(KrOffTheLastPuddle) : GrotesquerieSpot(role), CornersOfTheMiddle))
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
        if (korean) return KrChainSpotsWest[IndexInRole(role)] * new Vector2(-Side(role), 1f);
        var support = role.IsDps() ? state.ChainPartner[role] : role;
        return new Vector2(Side(role) * ChainEdge, ChainRows[IndexInRole(support)]);
    }

    private Vector2? SafeCorner(PartyRole role)
        => new Vector2(Side(role) * CornerX, state.SafeCornerZ(Side(role)) * CornerZ) + Huddle[(int)role];

    public string? Group => korean ? M12sKr.Group : "NA";
    public IReadOnlyList<Core.Game.Waymark> Waymarks => korean ? M12sConstants.KrP1Waymarks : M12sConstants.ToxicWaymarks;

    private static readonly Vector2[] KrRoundTheNorthwestToTheNortheast = [new(-9f, -5.7f), new(-9f, -13.8f), new(-0.7f, -13.8f), new(6.5f, -13.8f), new(8.8f, -6.3f)];
    private static readonly Vector2[] KrRoundTheNorthwestPlatform = [new(-6.2f, -14f), new(-13.2f, -14f), new(-13.6f, -6.1f), new(-6.6f, -6f), new(0f, -3.6f)];
    private static readonly Vector2 KrBetweenTheHoles = new(-6.2f, -4f);
    private static readonly Vector2[] KrInTheCleaveOnCardinals = [new(-7.8f, -13.2f), new(0f, -5.3f), new(-5.3f, 0f), new(0f, 5.35f)];
    private static readonly Vector2[] KrBesideTheHeadOnCardinals = [new(6.7f, -14f), new(12.2f, -4.2f), new(11.7f, 4.3f), new(6.9f, 14.2f)];
    private static readonly Vector2[] KrInTheCleaveOnIntercardinals = [new(-7f, -13.7f), new(0f, -4.3f), new(-6f, 0f), new(0f, 4.3f)];
    private static readonly Vector2[] KrBesideTheHeadOnIntercardinals = [new(6.1f, -14.2f), new(10.8f, -5.9f), new(10.8f, 5.9f), new(6.3f, 14.1f)];
    private static readonly Vector2[] KrChainSpotsWest = [new(-14.9f, -14f), new(-18.8f, -5.3f), new(-18.9f, 5.8f), new(-14.9f, 14.2f)];
    private const float KrPuddleClearance = 6f;
    private Vector2 KrOffTheLastPuddle => state.CardinalPlatforms ? new Vector2(4.5f, 0f) : new Vector2(-7.2f, -3f);

    private bool KrWaitsOutTheLastPuddle(PartyRole role)
        => Vector2.Distance(GrotesquerieSpot(role), OnTheTrail(SpotlightAt.Length - 1, role)) < KrPuddleClearance;

    private const float KrOntoTheFirstPuddleAt = 4.2f;
    private const float KrRoundTheCornerTakes = 0.45f;

    private void KrStepBetweenTheHoles(AiManager ai)
    {
        ai.Move(0.6f, () => ByRole(role => KrBetweenTheHoles + Huddle[(int)role]), jitter: 0f, sprint: true);
        ai.Move(KrOntoTheFirstPuddleAt, () => ByRole(role => OnTheTrail(0, role)), jitter: 0f);
        ai.Move(SpotlightAt[^2] + 0.06f, () => ByRole(role => KrBetweenTheHoles + Huddle[(int)role]), jitter: 0f);
        ai.Move(SpotlightAt[^2] + KrRoundTheCornerTakes, () => ByRole(role => OnTheTrail(SpotlightAt.Length - 1, role)), jitter: 0f);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
