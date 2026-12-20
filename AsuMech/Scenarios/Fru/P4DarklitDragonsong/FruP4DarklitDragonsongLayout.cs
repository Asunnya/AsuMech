using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P4DarklitDragonsong;

// What a region's strat changes in FruP4DarklitDragonsongAi. Seats are 0-3 the tower soakers
// (NW, NE, SE, SW) and 4-7 the free players between them, in the same order; the water stacks are
// given for the east side and mirrored when the wing leaves the west one safe.
public sealed record FruP4DarklitDragonsongLayout(
    string Name,
    string Group,
    Func<PartyRole, Vector3> Lineup,
    Func<IReadOnlyList<PartyRole>, PartyRole[]> Seats,
    Func<PartyRole, PartyRole[], float> FreeSpiritTakerEast,
    Vector3 NorthWaterStack,
    Vector3 SouthWaterStack)
{
    internal const float S = 1f / 2.358f;

    private static readonly PartyRole[] WestToEast =
        [PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    public static readonly FruP4DarklitDragonsongLayout Na = new(
        "NA", "NA",
        SupportsNorthDpsSouthLineup,
        lineupOrder => lineupOrder.ToArray(),
        FreeSupportsOutsideOnTheirOwnSide,
        FromSim(17.3f, 15.5f),
        FromSim(-17.3f, 15.5f));

    public static readonly FruP4DarklitDragonsongLayout Lpdu = new(
        "EU · LPDU", "EU",
        HealersNorthTanksWestDpsSouthEastLineup,
        SeatHealerTetheredSouthAndFreeSupportsWestDpsEast,
        FreeSupportsWestDpsEast,
        new Vector3(7f, 0, -6f),
        new Vector3(3f, 0, 10.5f));

    internal static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

    private static Vector3 SupportsNorthDpsSouthLineup(PartyRole role) => role switch
    {
        PartyRole.MainTank => FromSim(4.5f, 5),
        PartyRole.OffTank => FromSim(0.2f, 11.3f),
        PartyRole.RegenHealer => FromSim(0.2f, -11.3f),
        PartyRole.ShieldHealer => FromSim(4.5f, -5),
        PartyRole.MeleeDpsA => FromSim(-25.5f, 5),
        PartyRole.MeleeDpsB => FromSim(-21.2f, 11.3f),
        PartyRole.PhysRangedDps => FromSim(-21.2f, -11.3f),
        _ => FromSim(-25.5f, -5),
    };

    private static Vector3 HealersNorthTanksWestDpsSouthEastLineup(PartyRole role) => role switch
    {
        PartyRole.RegenHealer => new(-2f, 0, -3f),
        PartyRole.ShieldHealer => new(2f, 0, -3f),
        PartyRole.MainTank => new(-9f, 0, 2f),
        PartyRole.OffTank => new(-9f, 0, 5f),
        PartyRole.MeleeDpsA => new(-2.5f, 0, 14f),
        PartyRole.MeleeDpsB => new(5f, 0, 13f),
        PartyRole.PhysRangedDps => new(9f, 0, 9.5f),
        _ => new(10.5f, 0, 4f),
    };

    private static PartyRole[] SeatHealerTetheredSouthAndFreeSupportsWestDpsEast(IReadOnlyList<PartyRole> lineupOrder)
    {
        var healer = lineupOrder[0];
        var notTetheredToHealer = lineupOrder[1];
        var tetheredToHealer = WestToEast.Where(r => r == lineupOrder[2] || r == lineupOrder[3]).ToArray();
        var free = lineupOrder.Skip(4).ToArray();
        var freeHealer = free.First(r => r is PartyRole.RegenHealer or PartyRole.ShieldHealer);
        var freeTank = free.First(r => r.IsTank());
        var freeDps = WestToEast.Where(r => free.Contains(r) && !r.IsTank()).ToArray();
        return
        [
            healer, notTetheredToHealer, tetheredToHealer[1], tetheredToHealer[0],
            freeHealer, freeDps[1], freeDps[0], freeTank,
        ];
    }

    private static float FreeSupportsOutsideOnTheirOwnSide(PartyRole role, PartyRole[] seats)
    {
        var west = Array.IndexOf(seats, role) is 4 or 7;
        return west ? ((int)role < 4 ? -38 : -19) : ((int)role < 4 ? 19 : 0);
    }

    private static float FreeSupportsWestDpsEast(PartyRole role, PartyRole[] seats)
    {
        if (role is PartyRole.RegenHealer or PartyRole.ShieldHealer) return -38;
        if (role.IsTank()) return -19;
        return role == WestToEast.First(r => !r.IsTank() && Array.IndexOf(seats, r) >= 4) ? 0 : 19;
    }
}
