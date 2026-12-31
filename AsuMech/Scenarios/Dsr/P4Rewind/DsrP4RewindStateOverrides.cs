using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Dsr.P4Rewind;

public sealed class DsrP4RewindStateOverrides
{
    // MainTank or OffTank; null rolls it, a tank played by a person first.
    public PartyRole? LimitBreakTank { get; set; }
}
