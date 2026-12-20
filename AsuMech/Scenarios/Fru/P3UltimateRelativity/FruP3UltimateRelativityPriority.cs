using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P3UltimateRelativity;

// Who takes the west hourglass when two players share a spot: the first of the pair in each list.
public sealed record FruP3UltimateRelativityPriority(string Name, string Group, PartyRole[] ShortDpsWestFirst, PartyRole[] LongSupportWestFirst)
{
    public static readonly FruP3UltimateRelativityPriority Na = new("NA", "NA",
        [PartyRole.CasterDps, PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB],
        [PartyRole.ShieldHealer, PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank]);

    public static readonly FruP3UltimateRelativityPriority Lpdu = new("EU · LPDU", "EU",
        [PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.CasterDps],
        [PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.ShieldHealer]);
}
