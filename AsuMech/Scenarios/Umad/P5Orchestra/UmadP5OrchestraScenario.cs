using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.EnemyActions;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;
using static AsuMech.Scenarios.Umad.UmadConstants;

namespace AsuMech.Scenarios.Umad.P5Orchestra;

// Flares on both tanks and Holies on three random others, then the tanks share one Flare while the
// three nearest Kefka take Holies. Whoever held enmity between the two is left with the big Flare
// and the other tank with a Holy only an invuln outlives; Fell Forces follow.
public abstract class UmadP5OrchestraScenario(bool isSecond) : IMultiplayerReplayable
{
    public abstract string Name { get; }
    public abstract float BgmSecondsAtStart { get; }

    public IPhase Phase => UmadZone.P5;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [UmadP5OrchestraAi.Standard, UmadP5OrchestraAi.Lpdu, UmadP5OrchestraAi.Yan, UmadP5OrchestraAi.Kr];

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly UmadP5OrchestraSettingsWindow settingsWindow = new();

    internal const float CastAt = 1.0f;
    internal const float FirstHitAt = 6.86f;
    internal const float SurpriseAt = 7.45f;
    internal const float SecondHitAt = 10.03f;
    internal const float SurpriseSeconds = 6f;
    internal static readonly float[] FellForcesAt = [18.16f, 21.28f, 24.41f];
    internal const int MaxFellForces = 3;

    private static readonly Placement Middle = new(Vector3.Zero, MathF.PI);

    private UmadP5OrchestraState state = null!;
    private SimWorld world = null!;
    private SimParty party = null!;
    private SimEnemy? kefka;
    private PartyRole enmity;

    public UmadP5OrchestraState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        state = new UmadP5OrchestraState(isSecond, world.Rng, party.PlayerRole, settingsWindow.Overrides);
        LastState = state;
        // The off tank comes out of the first Orchestra holding Kefka.
        enmity = isSecond ? PartyRole.OffTank : PartyRole.MainTank;

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UmadP5OrchestraState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnKefka);
        world.Events.Add(CastAt, () => kefka?.Cast(ActionId.MaddeningOrchestra, animationLock: 3.1f));
        world.Events.Add(FirstHitAt, FirstHit);
        world.Events.Add(SurpriseAt, SurpriseTheTanks);
        world.Events.Add(9.13f, () => kefka?.Cast(ActionId.MaddeningOrchestra_Second, animationLock: 3.1f));
        world.Events.Add(SecondHitAt, SecondHit);
        world.Events.Add(17.38f, SwingFellForces);
        world.Events.Add(FellForcesAt[0], () => FellForces(0));
        world.Events.Add(20.51f, SwingFellForces);
        world.Events.Add(FellForcesAt[1], () => FellForces(1));
        if (isSecond)
        {
            world.Events.Add(23.59f, SwingFellForces);
            world.Events.Add(FellForcesAt[2], () => FellForces(2));
        }
        world.Events.Add(isSecond ? 25.15f : 22.0f, () => kefka?.Despawn());
    }

    public void OnStatusLost(StatusLost lost)
    {
        if (lost.Reason != StatusLossReason.Expired) return;
        if (lost.StatusId == StatusId.SurpriseFlare) Hit(UmadActions.FlareDiffusion, lost.Holder);
        if (lost.StatusId == StatusId.SurpriseHoly) Hit(UmadActions.ChaoticHoly, lost.Holder);
    }

    private void SpawnKefka()
    {
        kefka = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KefkaP5,
            NameId: BNpcNameId.Kefka,
            Level: 100,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible,
            Placement: Middle,
            LayoutId: BNpcLayoutId.KefkaP5));
        if (kefka is not null) kefka.Provoked += TakeEnmity;
    }

    private void TakeEnmity(SimCharacter by)
    {
        if (by is ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } tank) enmity = tank.Role;
    }

    private SimCharacter? HoldingEnmity() => Alive(enmity) ?? Alive(OtherTank);

    private PartyRole OtherTank => enmity == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;

    private SimCharacter? Alive(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private void Hit(EnemyAction action, SimCharacter? target)
    {
        if (target is not null) kefka?.CastFromHelper(action, target, at: Middle);
    }

    private void FirstHit()
    {
        Hit(UmadActions.OrchestraFlare, Alive(PartyRole.MainTank));
        Hit(UmadActions.OrchestraFlare, Alive(PartyRole.OffTank));
        foreach (var role in state.FirstHolies) Hit(UmadActions.OrchestraHoly, Alive(role));
    }

    private void SurpriseTheTanks()
    {
        Alive(enmity)?.AddStatus(StatusId.SurpriseFlare, SurpriseSeconds);
        Alive(OtherTank)?.AddStatus(StatusId.SurpriseHoly, SurpriseSeconds);
    }

    private void SecondHit()
    {
        var nearest = party.ActiveMembers().Where(m => m.IsAlive())
            .OrderBy(m => m.Position.X * m.Position.X + m.Position.Z * m.Position.Z)
            .Take(UmadP5OrchestraState.HoliesPerHit).ToList();
        Hit(UmadActions.ChaoticFlare, HoldingEnmity());
        foreach (var member in nearest) Hit(UmadActions.OrchestraHoly, member);
    }

    private void SwingFellForces()
    {
        if (HoldingEnmity() is { } tank) kefka?.Cast(ActionId.FellForces, tank, animationLock: 1.1f);
    }

    private void FellForces(int swing)
    {
        var (healer, dps) = state.FellForces[swing];
        Hit(UmadActions.FellForcesTank, HoldingEnmity());
        Hit(UmadActions.FellForcesHealers, Alive(healer) ?? Alive(PartyRole.RegenHealer) ?? Alive(PartyRole.ShieldHealer));
        Hit(UmadActions.FellForcesDps, Alive(dps) ?? UmadP5OrchestraState.NonTanks.Where(r => r.IsDps()).Select(Alive).FirstOrDefault(m => m is not null));
    }

    public MpMessage? BuildReplayStateMessage()
        => LastState is { } s ? new UmadP5OrchestraAiReplayStateMessage(s.FirstHolies.ToArray()) : null;

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not UmadP5OrchestraAiReplayStateMessage msg || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        var shadowState = UmadP5OrchestraState.FromNetworkReplay(isSecond, msg.FirstHolies);
        if (shadowState == null) return null;
        ((IScenarioAi<UmadP5OrchestraState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }
}
