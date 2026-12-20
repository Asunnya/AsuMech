using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruCyclonicBreakDance;

namespace AsuMech.Scenarios.Fru.P1TurnOfTheHeavens;

public sealed class FruP1TurnOfTheHeavensLpduAi : IScenarioAi<FruP1TurnOfTheHeavensState>
{
    public string Name => "EU · LPDU";
    public string Group => "EU";

    private static readonly PartyRole[] NorthOfWestStrikeAfterCyclonic =
        [PartyRole.MainTank, PartyRole.CasterDps, PartyRole.RegenHealer, PartyRole.PhysRangedDps];

    private FruP1TurnOfTheHeavensState state = null!;

    public void Run(FruP1TurnOfTheHeavensState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);
        Dance(ai, 10.6f, state.CyclonicFire);
        ai.Move(16.8f, () => ByRole(role => OutsideBothStrikes(NorthOfWestStrikeAfterCyclonic.Contains(role))), sprint: true);
        ai.Move(20.8f, () => ByRole(role => OutsideBothStrikes(StacksNorth(role))), arrivalTime: 24.8f);
        ai.Move(24.75f, () => ByRole(role => IntoTheNorthStrike(StacksNorth(role))), arrivalTime: 26.4f);
        ai.Move(29.15f, () => ByRole(role => SinsmokeStack(StacksNorth(role))), arrivalTime: 32.6f);
    }

    private float SafeSide => state.SmallHalosWest ? -1f : 1f;

    private Vector3 OutsideBothStrikes(bool north) => new(SafeSide * 7f, 0, north ? -13f : 13f);

    private Vector3 IntoTheNorthStrike(bool north) => new(SafeSide * 1.5f, 0, north ? -7f : 7f);

    private Vector3 SinsmokeStack(bool north) => new(SafeSide * 5.5f, 0, north ? -4.5f : 4.5f);

    private static bool InLightPartyOne(PartyRole role) => ((int)role & 1) == 0;

    private static int SwapPriority(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => 0,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 1,
        PartyRole.PhysRangedDps or PartyRole.CasterDps => 2,
        _ => 3,
    };

    private static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;

    private bool StacksNorth(PartyRole role)
    {
        var groupOne = InLightPartyOne(role);
        var tethered = state.Tethered.ToList();
        if (InLightPartyOne(tethered[0]) != InLightPartyOne(tethered[1])) return groupOne;
        var crowdedGroupOne = InLightPartyOne(tethered[0]);
        var swapper = tethered.OrderBy(SwapPriority).First();
        if (role == swapper) return !groupOne;
        if (IsTank(role) && groupOne != crowdedGroupOne) return !groupOne;
        return groupOne;
    }
}
