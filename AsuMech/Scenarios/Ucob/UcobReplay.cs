using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Ucob;

// Checks on the rolls a peer is sent: null or false for what no roll could have dealt.
public static class UcobReplay
{
    public static Direction? Compass(float radians)
        => float.IsFinite(radians) ? Direction.All.FirstOrDefault(d => d.RadiansFromNorth == radians) : null;

    public static bool AreDistinct(IReadOnlyList<PartyRole>? roles, int count)
        => roles is not null && roles.Count == count && roles.All(PerRole.All.Contains) && roles.Distinct().Count() == count;
}
