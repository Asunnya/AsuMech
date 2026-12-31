using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.Dsr.P1Knights;

namespace AsuMech.Scenarios.Dsr.P4Rewind;

public sealed class DsrP4RewindAi(DsrStrat strat = DsrStrat.Naur) : IScenarioAi<DsrP4RewindState>, IDsrStrat
{
    public string Name => strat switch
    {
        DsrStrat.Oce => "OCE (PF)",
        DsrStrat.Lpdu => "LPDU (PF)",
        DsrStrat.Kr => "KR · 09STOP",
        _ => "NA PF",
    };

    public DsrWaymarks Waymarks => DsrWaymarks.For(strat);

    private const float LimitBreakAsHaurchefantRunsIn = 11.6f;
    private static readonly float[] RegenHealerHeals = [23.4f, 29.0f, 35.2f, 40.6f];
    private static readonly float[] ShieldHealerHeals = [25.9f, 32.0f, 38.6f, 41.9f];

    private const uint CureII = 135;
    private const uint Adloquium = 185;
    private const uint BeneficII = 3610;
    private const uint Diagnosis = 24284;

    private readonly DsrP1KnightsAi prison = new(strat);

    public void Run(DsrP4RewindState state, SimWorld world)
    {
        var ai = new AiManager(world);

        ai.Move(0.5f, () => AiMove.Create(prison.StackInPrison()).NaturalOrder());
        world.Events.Add(LimitBreakAsHaurchefantRunsIn, () => TankLimitBreak(state.LimitBreakTank, world));
        for (var pair = 0; pair < DsrP4RewindScenario.BrightwingBaits.Length; pair++)
        {
            var bait = DsrP4RewindScenario.BrightwingBaits[pair];
            var roles = DsrP1KnightsState.BrightwingPairs[pair];
            var drop = prison.SkyblindDrop(pair);
            ai.Move(bait - 3f, () => AiMove.Create(prison.PairBaitsBrightwing(roles)).NaturalOrder(), jitter: 0.1f);
            ai.Move(bait + 0.4f, () => AiMove.Create(prison.PairCarriesSkyblindOut(roles, drop)).NaturalOrder(), jitter: 0.1f);
            if (pair < DsrP4RewindScenario.BrightwingBaits.Length - 1)
                ai.Move(bait + 5.7f, () => AiMove.Create(prison.PairReturnsBehindCharibert(roles)).NaturalOrder(), jitter: 0.1f);
        }
        foreach (var heal in RegenHealerHeals) ai.UseAction(heal, PartyRole.RegenHealer, SingleTargetHeal, () => state.Haurchefant);
        foreach (var heal in ShieldHealerHeals) ai.UseAction(heal, PartyRole.ShieldHealer, SingleTargetHeal, () => state.Haurchefant);
        ai.Move(40.7f, () => AiMove.Create(EveryoneOnTheSpear()).NaturalOrder());
        ai.Move(57.0f, () => AiMove.Create(MainTankSouthPartyNorth()).NaturalOrder());
    }

    private static void TankLimitBreak(PartyRole role, SimWorld world)
    {
        if (world.Party.Get(role) is not ISimPartyMember tank || tank is not SimCharacter user) return;
        var limitBreak = LimitBreakHandler.ActionId(tank.ClassJob, 3);
        if (limitBreak != 0 && tank.UseAction(limitBreak)) LimitBreakHandler.Resolve(world.Party, user, limitBreak);
    }

    private static uint SingleTargetHeal(byte classJob) => classJob switch
    {
        28 => Adloquium,
        33 => BeneficII,
        40 => Diagnosis,
        _ => CureII,
    };

    private static Vector2?[] EveryoneOnTheSpear() => Enumerable.Repeat<Vector2?>(new Vector2(0f, -2f), 8).ToArray();

    private static Vector2?[] MainTankSouthPartyNorth()
    {
        var spots = Enumerable.Repeat<Vector2?>(new Vector2(0f, -4f), 8).ToArray();
        spots[(int)PartyRole.MainTank] = new Vector2(0f, 4f);
        return spots;
    }
}
