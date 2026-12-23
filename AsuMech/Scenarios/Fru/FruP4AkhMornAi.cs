using System.Numerics;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru;

internal static class FruP4AkhMornAi
{
    public static Vector3 Spot(PartyRole role, bool lightParties, PartyRole soloTank = PartyRole.MainTank)
        => lightParties ? LightPartiesWestAndEast(role) : OneTankAloneAndThePartyInTheMiddle(role, soloTank);

    private static Vector3 LightPartiesWestAndEast(PartyRole role)
        => new(role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps ? -5f : 5f, 0, 2.6f);

    private static Vector3 OneTankAloneAndThePartyInTheMiddle(PartyRole role, PartyRole soloTank)
        => role == soloTank ? new Vector3(soloTank == PartyRole.MainTank ? -9.3f : 9.3f, 0, 0) : Vector3.Zero;
}
