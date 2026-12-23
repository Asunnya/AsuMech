using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P5PandorasBox;

public sealed class FruP5PandorasBoxState
{
    public PartyRole LimitBreakTank { get; }

    public FruP5PandorasBoxState(Rng rng, FruP5PandorasBoxStateOverrides overrides)
    {
        LimitBreakTank = overrides.LimitBreakTank ?? (rng.NextBool() ? PartyRole.MainTank : PartyRole.OffTank);
    }

    // A peer's shadow of the host's roll (see IMultiplayerReplayable).
    private FruP5PandorasBoxState(PartyRole limitBreakTank) => LimitBreakTank = limitBreakTank;

    public static FruP5PandorasBoxState? FromNetworkReplay(PartyRole limitBreakTank)
        => limitBreakTank is PartyRole.MainTank or PartyRole.OffTank ? new(limitBreakTank) : null;
}
