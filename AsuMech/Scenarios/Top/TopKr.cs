using System;
using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Top;

public static class TopKr
{
    public const string Name = "KR · 09STOP";

    // The one order that splits every pair of the fight.
    public static readonly PartyRole[] Priority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    public static bool IsEarlyHalf(PartyRole role) => Array.IndexOf(Priority, role) < 4;

    // True = the later of the two, which takes the west or counter-clockwise spot.
    public static Dictionary<PartyRole, bool> SplitByInLine(Func<int, IEnumerable<PartyRole>> withNumber)
        => TopLightParties.SplitByPriority(withNumber, Priority);
}
