using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Dsr;

// Checks shared by the DSR states' FromNetworkReplay: a peer's shadow comes off the wire.
public static class DsrReplayData
{
    public static bool AreBearings(params float[] bearings) => bearings.All(b => float.IsFinite(b) && MathF.Abs(b) <= 720f);

    // `count` different seats.
    public static bool AreRoles([NotNullWhen(true)] PartyRole[]? roles, int count)
        => roles is not null && roles.Length == count && roles.All(Enum.IsDefined) && roles.Distinct().Count() == count;
}
