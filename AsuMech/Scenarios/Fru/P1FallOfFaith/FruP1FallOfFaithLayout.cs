using System;
using System.Numerics;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P1FallOfFaith;

// Where a strat lines the party up and splits it for the tethers. The conga runs along the axis its
// two groups part on: `Spot` takes a distance along that axis (negative for the first group's side)
// and an offset across it. The spreads are that offset for each side's two untethered players,
// indexed [side][place among the side's untethered, in conga order].
public sealed record FruP1FallOfFaithLayout(
    PartyRole[] CongaOrder,
    float CongaSpacing,
    float CongaAcross,
    Func<float, float, Vector3> Spot,
    float[][] FireSpread,
    float[][] LightningSpread)
{
    public static readonly FruP1FallOfFaithLayout WestEast = new(
        CongaOrder:
        [
            PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.MainTank,
            PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.ShieldHealer, PartyRole.CasterDps,
        ],
        CongaSpacing: 1.5f,
        CongaAcross: 1.5f,
        Spot: (along, across) => new(along, 0, across),
        FireSpread: [[-0.8f, 0.8f], [0.8f, -0.8f]],
        LightningSpread: [[-2.5f, 2f], [2f, -2.5f]]);

    public static readonly FruP1FallOfFaithLayout NorthSouth = new(
        CongaOrder:
        [
            PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
            PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
        ],
        CongaSpacing: 2f,
        CongaAcross: -5f,
        Spot: (along, across) => new(across, 0, along),
        FireSpread: [[0.8f, -0.8f], [-0.8f, 0.8f]],
        LightningSpread: [[2.5f, -2f], [-2.5f, 2f]]);
}
