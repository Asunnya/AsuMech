using AsuMech.Core.Game.Party;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Scenarios.Ucob.P3Heavensfall;

public sealed class UcobP3HeavensfallKrAi : UcobP3HeavensfallAi, IUcobStrat
{
    public override string Name => "KR";
    public UcobMarkers Markers => UcobMarkers.Korean;

    private static readonly PartyRole[] ClockwiseFromNaelIncludingIt = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly PartyRole[] CounterClockwiseFromNaelExcludingIt = [MainTank, OffTank, RegenHealer, ShieldHealer];

    protected override PartyRole[] ClockwiseTowersFromNael => ClockwiseFromNaelIncludingIt;
    protected override PartyRole[] CounterClockwiseTowersFromNael => CounterClockwiseFromNaelExcludingIt;

    protected override float DiveSpreadBearing(PartyRole role) => role switch
    {
        MainTank => state.NaelBearing - 10f,
        MeleeDpsA => state.NaelBearing + 10f,
        OffTank => MiddleBossBearing - 80f,
        RegenHealer => MiddleBossBearing - 100f,
        MeleeDpsB => MiddleBossBearing + 80f,
        PhysRangedDps => MiddleBossBearing + 100f,
        ShieldHealer => state.NaelBearing + 190f,
        _ => state.NaelBearing + 170f,
    };
}
