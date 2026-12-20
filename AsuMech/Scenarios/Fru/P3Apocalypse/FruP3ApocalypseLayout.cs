using System;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P3Apocalypse;

// What the strats that read Apocalypse off the waymarks do differently. Spokes and octants are
// eighths of a turn clockwise from north.
public sealed record FruP3ApocalypseLayout(
    string Name,
    string Group,
    float SupportBoxOctant,
    float BoxCenterRadius,
    float BoxHalfSize,
    // Sorts each group into its four spots after the swaps; null leaves everyone in their seat's
    // spot, a swapper taking the spot of whoever they swapped with.
    PartyRole[]? ZOrder,
    // The spoke a group (supports: true) spreads around and stacks on.
    Func<FruP3ApocalypseState, bool, int> SafeSpoke,
    PartyRole DarkestDanceTank,
    // The tank waits in the exact center, then baits on the far side from the party's stack, instead
    // of walking straight out one spoke past its own group's.
    bool BaitsDarkestDanceAcrossTheCenter)
{
    public static readonly FruP3ApocalypseLayout Mana = new("JP · Mana", "JP",
        SupportBoxOctant: 7.5f, BoxCenterRadius: 11f, BoxHalfSize: 2.25f,
        ZOrder:
        [
            PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.MainTank, PartyRole.OffTank,
            PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.ShieldHealer,
        ],
        SafeSpoke: OneSpokeAgainstTheFirstLights,
        DarkestDanceTank: PartyRole.OffTank, BaitsDarkestDanceAcrossTheCenter: false);

    public static readonly FruP3ApocalypseLayout Lpdu = new("EU · LPDU", "EU",
        SupportBoxOctant: 7f, BoxCenterRadius: 10f, BoxHalfSize: 2.5f,
        ZOrder: null,
        SafeSpoke: LastToExplodeOnTheGroupsWaymarkColors,
        DarkestDanceTank: PartyRole.MainTank, BaitsDarkestDanceAcrossTheCenter: true);

    public static int AgainstTheLights(FruP3ApocalypseState state) => state.Clockwise ? -1 : 1;

    public static int OneSpokeAgainstTheFirstLights(FruP3ApocalypseState state, bool supports)
    {
        var supportLight = state.Rotation <= 1 ? state.Rotation : state.Rotation + 4;
        return supportLight + AgainstTheLights(state) + (supports ? 0 : 4);
    }

    // Supports take whichever of the two last spokes lies on a red or purple waymark, DPS the
    // opposite one.
    public static int LastToExplodeOnTheGroupsWaymarkColors(FruP3ApocalypseState state, bool supports)
    {
        var lastToExplode = state.Spoke(3);
        return IsRedOrPurpleWaymark(lastToExplode) == supports ? lastToExplode : (lastToExplode + 4) % 8;
    }

    private static bool IsRedOrPurpleWaymark(int spoke) => spoke is 5 or 6 or 7 or 0;
}
