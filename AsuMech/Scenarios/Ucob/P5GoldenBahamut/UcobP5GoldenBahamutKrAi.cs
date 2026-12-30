using System.Collections.Generic;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using static AsuMech.Scenarios.Ucob.UcobConstants;
using Scenario = AsuMech.Scenarios.Ucob.P5GoldenBahamut.UcobP5GoldenBahamutScenario;
using State = AsuMech.Scenarios.Ucob.P5GoldenBahamut.UcobP5GoldenBahamutState;

namespace AsuMech.Scenarios.Ucob.P5GoldenBahamut;

public sealed class UcobP5GoldenBahamutKrAi : UcobP5GoldenBahamutAi, IUcobStrat
{
    public override string Name => "KR";
    public UcobMarkers Markers => UcobMarkers.Korean;

    private const int First = 0;
    private const int Second = 1;
    private const int Third = 2;
    private const int Fourth = 3;
    private const float LimitBreakIntoTheCast = 1.5f;
    private const float FullGauge = 3f;
    private static readonly float DuringTheThirdMornAfah = Scenario.MornAfahCasts[2] + 1f;

    public override void Run(State stateParam, SimWorld worldParam)
    {
        var firstInvuln = stateParam.FirstInvulnTank;
        var secondInvuln = State.OtherTank(firstInvuln);
        stateParam.AkhMorns = new AkhMornPlan(
            [firstInvuln, firstInvuln, secondInvuln, firstInvuln],
            [First, Third],
            new Dictionary<int, float> { [Third] = DuringTheThirdMornAfah });
        base.Run(stateParam, worldParam);

        Provoke(Third, secondInvuln);
        Provoke(Fourth, firstInvuln);
        foreach (var shared in new[] { Second, Fourth })
        {
            world.Events.Add(Scenario.AkhMornCasts[shared - 1], () => world.Party.LimitBreak.Set(FullGauge));
            world.Events.Add(Scenario.AkhMornCasts[shared] + LimitBreakIntoTheCast, () => world.Party.UseLimitBreak(PartyRole.OffTank));
        }
    }

    private void Provoke(int akhMorn, PartyRole tank)
        => ai.UseAction(Scenario.TakenOverAt(state, akhMorn), tank, Enmity.ProvokeActionId, () => UcobSim.FindEnemy(world, BNpcBaseId.BahamutPrime));
}
