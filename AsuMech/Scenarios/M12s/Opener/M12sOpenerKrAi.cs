using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.M12s.Opener.M12sOpenerScenario;

namespace AsuMech.Scenarios.M12s.Opener;

public sealed class M12sOpenerKrAi : IScenarioAi<M12sOpenerState>, IM12sWaymarkStrat
{
    public string Name => M12sKr.Name;
    public string? Group => M12sKr.Group;
    public IReadOnlyList<Waymark> Waymarks => M12sConstants.KrP1Waymarks;

    private const float OrbsAllSeenAt = 28.9f;
    private static readonly Vector2 GatherInTheMiddle = new(0f, -2f);

    public void Run(M12sOpenerState state, SimWorld world)
    {
        var mortalSlayer = new M12sMortalSlayerKr(state.PurpleEast ? 1 : -1, (pair, east) => state.OrbsOn(pair, east).Select(o => o.Purple).ToList());
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(role => GatherInTheMiddle + M12sOpenerAi.StackOffset(role)));
        ai.Move(OrbsAllSeenAt, () => ByRole(role => mortalSlayer.Station(role, 0)), jitter: 0f, sprint: true);
        for (var p = 1; p < M12sOpenerState.Pairs; p++)
        {
            var pair = p;
            ai.Move(OrbsHitAt[pair - 1] + 0.1f, () => ByRole(role => mortalSlayer.Station(role, pair)), jitter: 0f, sprint: true);
        }
        ai.Move(OrbsHitAt[^1] + 0.3f, () => ByRole(role => GatherInTheMiddle + M12sOpenerAi.StackOffset(role)));
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
