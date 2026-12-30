using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Ucob.P3GrandOctet;

public sealed class UcobP3GrandOctetKrAi(bool tankLimitBreak) : UcobP3GrandOctetAi(tankLimitBreak), IUcobStrat
{
    public override string Name => UsesTankLimitBreak ? "KR (tank LB3)" : "KR";

    public UcobMarkers Markers => UcobMarkers.Korean;

    protected override PartyRole LimitBreakTank => state.TwintaniaTarget == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
}
