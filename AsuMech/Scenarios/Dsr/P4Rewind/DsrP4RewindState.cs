using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Dsr.P4Rewind;

public sealed class DsrP4RewindState
{
    public PartyRole LimitBreakTank { get; }

    // While he can be healed.
    public SimEnemy? Haurchefant { get; set; }

    public DsrP4RewindState(Rng rng, DsrP4RewindStateOverrides? overrides = null, IReadOnlyCollection<PartyRole>? tanksPlayedByPeople = null)
    {
        var rolled = rng.NextBool() ? PartyRole.MainTank : PartyRole.OffTank;
        LimitBreakTank = overrides?.LimitBreakTank ?? (tanksPlayedByPeople is { Count: 1 } ? tanksPlayedByPeople.Single() : rolled);
    }

    // A peer's shadow of the host's roll (see IMultiplayerReplayable).
    private DsrP4RewindState(PartyRole limitBreakTank) => LimitBreakTank = limitBreakTank;

    public static DsrP4RewindState? FromNetworkReplay(PartyRole limitBreakTank)
        => limitBreakTank is PartyRole.MainTank or PartyRole.OffTank ? new(limitBreakTank) : null;
}
