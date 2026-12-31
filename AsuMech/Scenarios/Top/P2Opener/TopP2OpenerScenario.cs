using System;
using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.EnemyActions;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;
using static AsuMech.Scenarios.Top.TopConstants;
using Actions = AsuMech.Scenarios.Top.TopActions;

namespace AsuMech.Scenarios.Top.P2Opener;

public sealed class TopP2OpenerScenario : IMultiplayerReplayable
{
    public string Name => "Opener";
    public IPhase Phase => TopZone.P2;
    public bool SupportsMultiplayer => true;

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP2OpenerAi(TopP2OpenerAi.Lpdu), new TopP2OpenerAi(TopP2OpenerAi.Kr)];

    private SimWorld world = null!;
    private TopP2OpenerState? state;
    private SimEnemy? omegaM, omegaF;
    private TopEnmity? enmityM, enmityF;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP2OpenerState();
        omegaM = omegaF = null;
        enmityM = enmityF = null;
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP2OpenerState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnBosses);
        world.Events.Add(1.16f, () => Both(boss => boss.PlayActionTimeline(ActionTimelineId.WarpEnd)));
        world.Events.Add(2.23f, Engage);
        world.Events.Add(3.81f, () => omegaM?.Cast(Actions.FirewallM));
        world.Events.Add(3.81f, () => omegaF?.Cast(Actions.FirewallF));
        world.Events.Add(9.39f, () => omegaM?.AddStatus(StatusId.OmegaM_D7E, stacks: 490, overrideStacks: true));
        world.Events.Add(9.39f, () => omegaF?.AddStatus(StatusId.OmegaF, stacks: 491, overrideStacks: true));
        world.Events.Add(9.97f, () => SolarRay(omegaM, enmityM, Actions.SolarRayP2M));
        world.Events.Add(9.97f, () => SolarRay(omegaF, enmityF, Actions.SolarRayP2F));
        world.Events.Add(19.60f, AutoAttacks);
        world.Events.Add(22.63f, AutoAttacks);
        world.Events.Add(25.66f, AutoAttacks);
    }

    private void SpawnBosses()
    {
        omegaM = SpawnBoss(BNpcBaseId.OmegaM, BNpcLayoutId.OmegaM, -3f);
        omegaF = SpawnBoss(BNpcBaseId.OmegaF, BNpcLayoutId.OmegaF, 3f);
    }

    private SimEnemy? SpawnBoss(uint baseId, uint layoutId, float x) => world.SpawnEnemy(new EnemySpawnConfig(
        InitialModeAttributeFlags: 0x10, BNpcBaseId: baseId, NameId: BNpcNameId.OmegaM_1DD3, Level: Level,
        Targetable: false, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown,
        LayoutId: layoutId, Placement: new Placement(new Vector3(x, 0f, 0f), 0f)));

    private void Engage()
    {
        Both(boss => boss.SetTargetable(true));
        if (omegaM is { } m) (enmityM = new TopEnmity(world, m, PartyRole.MainTank)).Engage();
        if (omegaF is { } f) (enmityF = new TopEnmity(world, f, PartyRole.OffTank)).Engage();
    }

    private void Both(Action<SimEnemy> act)
    {
        if (omegaM is { } m) act(m);
        if (omegaF is { } f) act(f);
    }

    private static void SolarRay(SimEnemy? boss, TopEnmity? enmity, EnemyAction action)
    {
        if (enmity?.Tank() is not { } tank) return;
        tank.AttachLockonVfx(LockonId.SolarRay);
        boss?.Cast(action, tank);
    }

    private void AutoAttacks()
    {
        if (enmityM?.Tank() is { } onM) omegaM?.Cast(Actions.AutoAttackP2M, onM);
        if (enmityF?.Tank() is { } onF) omegaF?.Cast(Actions.AutoAttackP2F, onF);
    }

    public MpMessage? BuildReplayStateMessage() => state is null ? null : new TopP2OpenerAiReplayStateMessage();

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not TopP2OpenerAiReplayStateMessage) return null;
        var shadowState = new TopP2OpenerState();
        ((IScenarioAi<TopP2OpenerState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }
}
