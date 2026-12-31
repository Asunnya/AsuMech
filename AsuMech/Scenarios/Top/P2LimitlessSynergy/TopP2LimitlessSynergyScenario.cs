using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;
using static AsuMech.Scenarios.Top.TopConstants;
using Actions = AsuMech.Scenarios.Top.TopActions;

namespace AsuMech.Scenarios.Top.P2LimitlessSynergy;

public sealed class TopP2LimitlessSynergyScenario : IMultiplayerReplayable
{
    // Party Synergy ends 12.2s before the cast, this scenario starts 8s before it.
    private const float DelayWhenContinued = 4.2f;

    public string Name => "Limitless Synergy";
    public IPhase Phase => TopZone.P2;
    public float BgmSecondsAtStart => 70.46f;
    public bool SupportsMultiplayer => true;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TopP2LimitlessSynergySettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP2LimitlessSynergyAi()];

    private static readonly Vector3 NorthOmega = new(0f, 0f, -10f);

    private SimWorld world = null!;
    private SimParty party = null!;
    private TopP2LimitlessSynergyState state = null!;

    // Party Synergy left the two in each other's body: Omega-M's form is on Omega-F's actor.
    private SimEnemy? omegaM, omegaF;
    private SimEnemy? bladeM, bladeF, arrow, shield, meteor, cosmoM, cosmoF, opticalUnit;
    private SimTether? tetherM, tetherF;
    private TopEnmity? enmityF;

    public TopP2LimitlessSynergyState? LastState { get; private set; }

    // Edge-triggers BuildMidRunUpdateMessage -- see IMultiplayerReplayable.BuildMidRunUpdateMessage.
    private PartyRole? lastBroadcastBeyondDefenseTarget;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        state = new TopP2LimitlessSynergyState(world.Rng, party, settingsWindow.Overrides);
        LastState = state;
        lastBroadcastBeyondDefenseTarget = null;
        omegaM = omegaF = bladeM = bladeF = arrow = shield = meteor = cosmoM = cosmoF = opticalUnit = null;
        tetherM = tetherF = null;
        enmityF = null;
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP2LimitlessSynergyState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.64f, AutoAttackF);
        world.Events.Add(1.73f, () => omegaM?.Cast(ActionId.SyntheticShield));
        world.Events.Add(2.31f, () => omegaM?.SetModeAttributeFlags(0x11));
        world.Events.Add(3.67f, AutoAttackF);
        world.Events.Add(6.46f, () => TakeShieldForm(omegaM));
        world.Events.Add(6.70f, AutoAttackF);
        world.Events.Add(7.75f, SpawnClones);
        world.Events.Add(8.00f, () => omegaM?.Cast(ActionId.LimitlessSynergyM, animationLock: 2.1f));
        world.Events.Add(8.00f, () => omegaF?.Cast(ActionId.LimitlessSynergyF, animationLock: 2.1f));
        world.Events.Add(15.73f, () => world.Map.AddEffect(0x00020001, 0x01));
        world.Events.Add(15.82f, () => Each(clone => clone.PlayActionTimeline(ActionTimelineId.WarpEnd), bladeM, bladeF, arrow, shield, meteor));
        world.Events.Add(16.14f, TeleportBosses);
        world.Events.Add(16.54f, PlaceBosses);
        world.Events.Add(17.94f, () => omegaF?.AddStatus(StatusId.Invincibility));
        world.Events.Add(18.02f, () => omegaM?.Cast(ActionId.PassageOfArms, animationLock: 3.1f));
        world.Events.Add(18.02f, () => omegaF?.Cast(ActionId.LaserShower));
        world.Events.Add(18.22f, StretchTethers);
        world.Events.Add(18.30f, () => bladeM?.Cast(ActionId.BladedanceM, animationLock: 2.1f));
        world.Events.Add(18.30f, () => bladeF?.Cast(ActionId.BladedanceF, animationLock: 2.1f));
        world.Events.Add(18.30f, () => shield?.Cast(ActionId.SyntheticShield));
        world.Events.Add(18.40f, AimArrow);
        world.Events.Add(18.94f, () => shield?.SetModeAttributeFlags(0x11));
        world.Events.Add(19.08f, () => omegaM?.SetModelState(0x1F));
        world.Events.Add(19.46f, () => omegaM?.AddStatus(StatusId.OmegaBodyForm, stacks: 0x22A, overrideStacks: true));
        world.Events.Add(23.09f, () => TakeShieldForm(shield));
        world.Events.Add(26.44f, () => Bladedance(bladeM, tetherM, ActionId.BladedanceSwingM));
        world.Events.Add(26.44f, () => Bladedance(bladeF, tetherF, ActionId.BladedanceSwingF));
        world.Events.Add(31.25f, () => Each(clone => clone.PlayActionTimeline(ActionTimelineId.WarpStart), bladeM, bladeF));
        world.Events.Add(32.30f, MarkPrey);
        world.Events.Add(32.33f, () => meteor?.Cast(ActionId.OptimizedMeteor));
        world.Events.Add(32.46f, () => shield?.Cast(ActionId.BeyondDefense));
        world.Events.Add(33.44f, () => Each(clone => clone.Despawn(), bladeM, bladeF));
        world.Events.Add(35.39f, () => omegaM?.SetTargetable(false));
        world.Events.Add(35.77f, () => omegaF?.RemoveStatus(StatusId.Invincibility));
        world.Events.Add(35.86f, () => omegaM?.Cast(ActionId.DieM, animationLock: 2.1f));
        world.Events.Add(36.24f, () => arrow?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(36.55f, () => omegaM?.SetModelState(0x06));
        world.Events.Add(36.93f, () => omegaM?.AddStatus(StatusId.Superfluid, stacks: 493, overrideStacks: true));
        world.Events.Add(37.56f, BeyondDefense);
        world.Events.Add(37.91f, () => omegaM?.Cast(ActionId.SubjectSimulationFWarpDown, animationLock: 4.1f));
        world.Events.Add(38.07f, () => omegaM?.SetModelState(0x0B));
        world.Events.Add(38.69f, () => arrow?.Despawn());
        world.Events.Add(38.83f, () => Each(clone => clone.PlayActionTimeline(ActionTimelineId.WarpEnd), cosmoM, cosmoF));
        world.Events.Add(40.39f, DropMeteors);
        world.Events.Add(40.70f, PilePitch);
        world.Events.Add(43.55f, () => shield?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(43.90f, () => world.Map.AddEffect(0x00800040, 0x01));
        world.Events.Add(44.36f, () => cosmoM?.Cast(ActionId.CosmoMemoryM, animationLock: 3.1f));
        world.Events.Add(44.36f, () => cosmoF?.Cast(ActionId.CosmoMemoryF, animationLock: 3.1f));
        world.Events.Add(45.15f, () => meteor?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(45.93f, () => shield?.Despawn());
        world.Events.Add(47.53f, () => meteor?.Despawn());
        world.Events.Add(48.98f, () => world.Map.AddEffect(0x08000001, 0x01));
        world.Events.Add(49.43f, () => opticalUnit?.Cast(Actions.CosmoMemoryP2));
        world.Events.Add(52.14f, () => Each(clone => clone.PlayActionTimeline(ActionTimelineId.WarpStart), cosmoM, cosmoF));
        world.Events.Add(54.30f, () => Each(clone => clone.Despawn(), cosmoM, cosmoF));
        // The party has killed her by now: the enrage never comes.
        world.Events.Add(54.30f, () => omegaF?.CancelCast(CastCancelReason.Cancelled));

        if (world.Continued) world.Events.Delay(DelayWhenContinued);
        world.Events.Add(0f, SpawnBosses);
    }

    private void SpawnBosses()
    {
        omegaM = SpawnBoss(BNpcBaseId.OmegaF, new Vector3(0.8f, 0f, 0.2f));
        omegaM?.AddStatus(StatusId.OmegaM_D7E, stacks: 490, overrideStacks: true);
        omegaF = SpawnBoss(BNpcBaseId.OmegaM, Vector3.Zero);
        omegaF?.AddStatus(StatusId.OmegaF, stacks: 491, overrideStacks: true);
        if (omegaM is { } m) new TopEnmity(world, m, PartyRole.MainTank).Engage();
        if (omegaF is { } f) (enmityF = new TopEnmity(world, f, PartyRole.OffTank)).Engage();
        opticalUnit = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OpticalUnit, NameId: BNpcNameId.OpticalUnit, Level: Level, Targetable: false, EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.OpticalUnit, Placement: new Placement(new Vector3(0f, 0f, -45f), 0f)));
    }

    private SimEnemy? SpawnBoss(uint baseId, Vector3 position)
    {
        var boss = world.SpawnEnemy(new EnemySpawnConfig(
            InitialModeAttributeFlags: 0x10, BNpcBaseId: baseId, NameId: BNpcNameId.OmegaM_1DD3, Level: Level, Targetable: true,
            EnemyList: EnemyListMode.Always, Placement: new Placement(position, 0f)));
        boss?.SetModelState(0x0B);
        return boss;
    }

    private void SpawnClones()
    {
        bladeM = SpawnClone(ofM: true, TopP2LimitlessSynergyState.OnTheEdge(state.BladeM));
        bladeF = SpawnClone(ofM: false, TopP2LimitlessSynergyState.OnTheEdge(state.BladeF));
        arrow = SpawnClone(ofM: true, TopP2LimitlessSynergyState.OnTheEdge(TopP2LimitlessSynergyState.AtClock(state.ArrowClock)));
        shield = SpawnClone(ofM: true, TopP2LimitlessSynergyState.OnTheEdge(TopP2LimitlessSynergyState.AtClock(state.ShieldClock)));
        meteor = SpawnClone(ofM: false, TopP2LimitlessSynergyState.OnTheEdge(TopP2LimitlessSynergyState.AtClock(state.MeteorClock)));
        cosmoM = SpawnClone(ofM: true, new Placement(new Vector3(-4f, 0f, -14f), 0f));
        cosmoF = SpawnClone(ofM: false, new Placement(new Vector3(4f, 0f, -14f), 0f));
    }

    private SimEnemy? SpawnClone(bool ofM, Placement at) => world.SpawnEnemy(new EnemySpawnConfig(
        InitialModeAttributeFlags: OmegaAttack.SpawnAttributeFlags,
        BNpcBaseId: ofM ? BNpcBaseId.OmegaMClone : BNpcBaseId.OmegaFClone, NameId: ofM ? BNpcNameId.OmegaM : BNpcNameId.OmegaF,
        Level: Level, Targetable: false, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown,
        LayoutId: ofM ? BNpcLayoutId.OmegaMClone : BNpcLayoutId.OmegaFClone, Placement: at));

    private static void Each(Action<SimEnemy> act, params SimEnemy?[] clones)
    {
        foreach (var clone in clones)
            if (clone is not null) act(clone);
    }

    private static void TakeShieldForm(SimEnemy? enemy)
    {
        enemy?.SetModelState(0x04);
        enemy?.SetModeAttributeFlags(0x31);
    }

    private void AutoAttackF()
    {
        if (enmityF?.Tank() is { } tank) omegaF?.Cast(Actions.AutoAttackP2F, tank);
    }

    private void TeleportBosses()
    {
        omegaM?.KeepFacing(null);
        omegaF?.KeepFacing(null);
        omegaM?.Cast(ActionId.Teleport7b42, Vector3.Zero, animationLock: 1.1f);
        omegaF?.Cast(ActionId.Teleport7b43, NorthOmega, animationLock: 1.1f);
    }

    private void PlaceBosses()
    {
        omegaM?.SetPosition(new Placement(Vector3.Zero, 0f));
        omegaF?.SetPosition(new Placement(NorthOmega, 0f));
    }

    private void StretchTethers()
    {
        tetherM = world.Tether(bladeM, End.Passable(Alive(state.FirstTethers[0])), TetherId.Bladedance);
        tetherF = world.Tether(bladeF, End.Passable(Alive(state.FirstTethers[1])), TetherId.Bladedance);
    }

    private void AimArrow()
    {
        if (arrow is null) return;
        if (Alive(state.ArrowTarget) is { } target) arrow.SetRotation(arrow.Placement().Face(target.Position).Rotation);
        arrow.Cast(Actions.SagittariusArrow);
    }

    private static void Bladedance(SimEnemy? blade, SimTether? tether, uint swingId)
    {
        if (blade is not null && tether is { IsActive: true, B: { } holder })
            blade.CastFromHelper(Actions.Bladedance, holder);
        blade?.Cast(swingId, animationLock: 3.1f);
        tether?.Despawn();
    }

    private void MarkPrey()
    {
        foreach (var role in state.Prey)
        {
            if (party.Get(role) is not { } prey || !prey.IsAlive()) continue;
            prey.AttachLockonVfx(LockonId.OptimizedMeteor);
            prey.AddStatus(StatusId.Prey, duration: 8f);
        }
    }

    private void DropMeteors()
    {
        foreach (var role in state.Prey)
            if (party.Get(role) is { } prey && prey.IsAlive()) meteor?.CastFromHelper(Actions.OptimizedMeteor, prey);
    }

    private void BeyondDefense()
    {
        if (shield is null || PickBeyondDefenseTarget(shield.Position) is not { } target) return;
        state.BeyondDefenseTarget = ((ISimPartyMember)target).Role;
        var from = shield.Position;
        shield.Cast(Actions.BeyondDefense, target);
        var landing = target.Position + Vector3.Normalize(from - target.Position) * Geometry.BeyondDefenseReach;
        world.Events.Add(0.5f, () => shield.SetPosition(new Placement(landing, 0f).Face(target.Position)));
    }

    // One of the two nearest at random. A wish counts only while its seat is one of them.
    private SimCharacter? PickBeyondDefenseTarget(Vector3 from)
    {
        var nearest = party.Find.ClosestN(from, 2);
        if (nearest.Count == 0) return null;
        bool? Wish(SimCharacter member) => state.BeyondDefenseWishes.TryGetValue(((ISimPartyMember)member).Role, out var wish) ? wish : null;
        var pool = nearest.Where(m => Wish(m) == true).ToList();
        if (pool.Count == 0) pool = nearest.Where(m => Wish(m) != false).ToList();
        if (pool.Count == 0) pool = nearest.ToList();
        return pool.OrderBy(m => ((ISimPartyMember)m).Role).ElementAt(world.Rng.Next(pool.Count));
    }

    private void PilePitch()
    {
        if (shield is not null && party.Find.RandomClosestN(world.Rng, shield.Position, 2) is { } target)
            shield.Cast(Actions.PilePitch, target);
    }

    private SimCharacter? Alive(PartyRole role)
        => party.Get(role) is { } member && member.IsAlive() ? member : party.GetRandom(world.Rng);

    public MpMessage? BuildReplayStateMessage()
        => LastState is { } s ? new TopP2LimitlessSynergyAiReplayStateMessage(s.Blades, s.ArrowClock, s.ShieldClock) : null;

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not TopP2LimitlessSynergyAiReplayStateMessage msg) return null;
        if (TopP2LimitlessSynergyState.FromNetworkReplay(msg.Blades, msg.ArrowClock, msg.ShieldClock) is not { } shadowState) return null;
        ((IScenarioAi<TopP2LimitlessSynergyState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }

    public MpMessage? BuildMidRunUpdateMessage()
    {
        if (LastState?.BeyondDefenseTarget is not { } target || lastBroadcastBeyondDefenseTarget == target) return null;
        lastBroadcastBeyondDefenseTarget = target;
        return new TopP2LimitlessSynergyBeyondDefenseUpdateMessage(target);
    }

    public void ApplyMidRunUpdate(object shadowStateObj, MpMessage message)
    {
        if (shadowStateObj is TopP2LimitlessSynergyState shadowState && message is TopP2LimitlessSynergyBeyondDefenseUpdateMessage update)
            shadowState.BeyondDefenseTarget = update.BeyondDefenseTarget;
    }
}
