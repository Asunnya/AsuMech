using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Multiplayer;
using AsuMech.Scenarios.Dsr.P1Knights;
using AsuMech.Scenarios.Legacy;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using static AsuMech.Scenarios.Dsr.DsrConstants;

namespace AsuMech.Scenarios.Dsr.P4Rewind;

// From the eyes' fall to dark Thordan's arrival: P1's prison again, this time saving Haurchefant.
// The sim deals no damage, so Charibert and the spear always go down on time.
public sealed class DsrP4RewindScenario : IMultiplayerReplayable
{
    public string Name => "Rewind";
    public IPhase Phase => DsrZone.Rewind;
    public bool SupportsMultiplayer => true;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP4RewindAi(), new DsrP4RewindAi(DsrStrat.Oce), new DsrP4RewindAi(DsrStrat.Lpdu), new DsrP4RewindAi(DsrStrat.Kr)];

    private readonly DsrP4RewindSettingsWindow settingsWindow = new();
    public object SettingsOverrides => settingsWindow.Overrides;
    public void DrawSettings() => settingsWindow.Draw();

    public static readonly float[] BrightwingBaits = [19.81f, 24.85f, 29.88f, 34.92f];
    public const float HaurchefantArrives = 10.97f;
    public const float SpearHits = 13.92f;
    public const float RecoveryDownLands = 14.66f;
    public const float FirstShockwave = 15.73f;
    public const float PureOfHeartLands = 39.94f;
    public const float SpearBreaks = 53.69f;
    public const float LimitBreakReachesHim = 1.34f;
    private const float ShockwaveInterval = 1.07f;
    private const int Shockwaves = 27;
    private const float LimitBreakBars = 3f;
    private const float LimitBreakSeconds = 8f;
    private static readonly ushort[] TankLimitBreaks = [196, 863, 864, 1931];

    // Shares of Haurchefant's max HP.
    private const float ShockwaveShare = 0.15f;
    private const float SustainedShockwaveShare = 0.062f;
    private const float LimitBreakTaken = 0.2f;
    private const float PureOfHeartShare = 0.6f;
    // One single-target heal with the regen or shield it leaves.
    private const float HealShare = 0.2f;
    private const float WornDownBelow = 0.55f;
    private const float RecoveryDownSeconds = 60f;
    private const float PhaseTwoReturns = 6f;

    private const uint KnightMaxHp = 3337516;
    private const uint CharibertMaxHp = 2333424;
    private const uint ZephirinMaxHp = 6920000;
    private const uint HaurchefantMaxHp = 103800;
    private const uint SpearMaxHp = 548756;
    private const uint ThordanMaxHp = 7439000;
    private const byte EmpoweredKnight = 5;
    private const byte HoldingHisShield = 0x1B;
    private const byte OnHisFeet = 0x1C;

    private SimWorld world = null!;
    private DsrP4RewindState state = null!;
    private PlanarPrison prison = null!;
    private SimEnemy? adelphel;
    private SimEnemy? grinnaux;
    private SimEnemy? charibert;
    private SimEnemy? zephirin;
    private SimEnemy? haurchefant;
    private SimEnemy? spear;
    private SimEnemy? thordan;
    private float haurchefantHealth;
    private bool limitBreakUsed;
    private bool shieldedFromTheSpear;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        var waymarks = DsrWaymarks.Of(AiStrats, selectedAi);
        var damage = new DamageSolver(world.Party);
        state = new DsrP4RewindState(world.Rng, settingsWindow.Overrides, TanksPlayedByPeople());
        prison = new PlanarPrison(world, damage);
        adelphel = grinnaux = charibert = zephirin = haurchefant = spear = thordan = null;
        haurchefantHealth = 1f;
        limitBreakUsed = false;
        shieldedFromTheSpear = false;

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP4RewindState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, () => world.EnforceArenaBoundary(Geometry.ThordanArenaRadius, "Touched the death wall"));
        world.Events.Add(0f, () => world.PlaceWaymarks(waymarks.Arena));
        world.Events.Add(0.10f, () => world.Map.DirectorUpdate(ArenaDirector.MapChange, ArenaDirector.KnightsMap));
        world.Events.Add(0.35f, () => world.Map.DirectorUpdate(ArenaDirector.Layout, 0U, ArenaDirector.PrisonLayout));
        world.Events.Add(1.40f, SpawnKnights);
        world.Events.Add(1.69f, () => { zephirin?.PlayActionTimeline(TimelineId.KnightAppear); foreach (var k in new[] { adelphel, grinnaux, charibert }) k?.PlayActionTimeline(TimelineId.WarpEnd); });
        world.Events.Add(2.63f, () => Yells.ThisEndsHere.By(grinnaux));
        world.Events.Add(3.93f, PullEveryoneIntoThePrison);
        world.Events.Add(3.93f, () => zephirin?.NativeCast(ActionId.SpearOfTheFury, ActionType.Action, 0f, 9.7f, false, rotation: -MathF.PI / 2f));
        world.Events.Add(4.24f, prison.SpawnCircle);
        world.Events.Add(4.33f, () => prison.Imprison(grinnaux));
        world.Events.Add(4.37f, () => charibert?.SetTargetable(true));
        world.Events.Add(4.46f, () => charibert?.NativeCast(ActionId.PureOfHeart, ActionType.Action, 0f, 35.2f, false, targetId: charibert.GameObjectId));
        world.Events.Add(4.68f, () => adelphel?.ActorControl.SetModelState(EmpoweredKnight));
        world.Events.Add(4.73f, EmpowerCharibert);
        world.Events.Add(5.89f, prison.Lock);
        world.Events.Add(6.90f, () => prison.SetCircleState(1));
        world.Events.Add(6.91f, () => Yells.FinalCurtain.By(charibert));
        world.Events.Add(HaurchefantArrives, SpawnHaurchefant);
        world.Events.Add(11.10f, () => Yells.LookOut.By(haurchefant));
        world.Events.Add(12.95f, CoverForAPlayerWhoseActionsAreOff);
        world.Events.Add(13.03f, () => haurchefant?.SetTargetable(true));
        world.Events.Add(SpearHits, SpearReachesHaurchefant);
        world.Events.Add(SpearHits, () => Yells.Fall.By(zephirin));
        world.Events.Add(RecoveryDownLands, CutHaurchefantsHealing);
        for (var pulse = 0; pulse < Shockwaves; pulse++)
            world.Events.Add(FirstShockwave + pulse * ShockwaveInterval, Shockwave);
        foreach (var bait in BrightwingBaits)
            world.Events.Add(bait, () => prison.Brightwing(charibert));
        world.Events.Add(36.93f, prison.Release);
        world.Events.Add(37.00f, KnightsLeave);
        world.Events.Add(39.26f, () => prison.SetCircleState(0));
        world.Events.Add(39.76f, prison.DespawnCircle);
        world.Events.Add(PureOfHeartLands, PureOfHeart);
        world.Events.Add(41.93f, () => spear?.SetTargetable(haurchefantHealth > 0f));
        world.Events.Add(42.02f, () => { charibert?.SetTargetable(false); charibert?.PlayActionTimeline(TimelineId.KnightVanish); });
        world.Events.Add(43.10f, () => charibert?.Despawn());
        for (var second = 1; second < 10; second++)
        {
            var left = 1f - second * 0.1f;
            world.Events.Add(43f + second, () => spear?.SetHealth(SpearMaxHp, left));
        }
        world.Events.Add(44.65f, () => { if (haurchefantHealth > 0f) spear?.NativeCast(ActionId.Pierce, ActionType.Action, 0f, 10.7f, false, targetId: haurchefant?.GameObjectId); });
        world.Events.Add(SpearBreaks, BreakTheSpear);
        world.Events.Add(54.76f, () => haurchefant?.ActorControl.SetModelState(OnHisFeet));
        world.Events.Add(56.87f, () => Yells.YouAreUnharmed.By(haurchefant));
        world.Events.Add(59.90f, () => haurchefant?.FadeOut());
        world.Events.Add(64.80f, DespawnAll);
    }

    // Host and peer alike: each client fakes the gauge for its own player.
    public void RunInstanceEvents(SimWorld instanceWorld)
        => instanceWorld.Events.Add(0f, () => instanceWorld.Party.LimitBreak.Set(LimitBreakBars));

    public void Tick(float delta, float elapsed) => prison.Tick();

    // Whoever presses it, the limit break lands on its own tank first, and on Haurchefant with him.
    public void OnStatusAdded(StatusAdded added)
    {
        if (limitBreakUsed || added.Holder is not ISimPartyMember || !TankLimitBreaks.Contains(added.StatusId)) return;
        limitBreakUsed = true;
        world.Events.Add(LimitBreakReachesHim, () => ShieldHaurchefant(added.StatusId));
    }

    private void ShieldHaurchefant(ushort status)
    {
        // UNVERIFIED: it misses him before he has run in; nobody was ever that early.
        if (haurchefant == null) world.Announce("The tank limit break went off before Haurchefant was there.");
        else if (haurchefantHealth > 0f) haurchefant.AddStatus(status, LimitBreakSeconds);
    }

    private List<PartyRole> TanksPlayedByPeople()
        => new[] { PartyRole.MainTank, PartyRole.OffTank }.Where(r => world.Party.Get(r) is { } tank && !world.Party.IsBotDriven(tank)).ToList();

    // The local player's limit break does nothing while the sim's actions are off, so nothing is asked of them.
    private void CoverForAPlayerWhoseActionsAreOff()
    {
        if (limitBreakUsed || Natives.UserActions.Enabled) return;
        if (world.Party.Get(state.LimitBreakTank) is SimPlayer tank && tank.IsAlive() && !world.Party.IsBotDriven(tank))
            ShieldHaurchefant(TankLimitBreaks[0]);
    }

    private void SpawnKnights()
    {
        zephirin = SpawnNpc(BNpcBaseId.Zephirin, BNpcNameId.Zephirin, ZephirinMaxHp, new Placement(new Vector3(22f, 0f, 0f), -MathF.PI / 2f), EnemyListMode.Never);
        charibert = SpawnNpc(BNpcBaseId.Charibert, BNpcNameId.Charibert, CharibertMaxHp, new Placement(DsrP1KnightsState.CharibertSpot, MathF.PI / 2f), EnemyListMode.Always);
        adelphel = SpawnNpc(BNpcBaseId.Adelphel, BNpcNameId.Adelphel, KnightMaxHp, new Placement(new Vector3(-11f, 0f, 11f), 0f), EnemyListMode.Never);
        grinnaux = SpawnNpc(BNpcBaseId.Grinnaux, BNpcNameId.Grinnaux, KnightMaxHp, new Placement(DsrP1KnightsState.PrisonCentre, MathF.PI / 2f), EnemyListMode.Never);
    }

    private void PullEveryoneIntoThePrison()
    {
        PlayEffect(grinnaux, ActionId.PlanarPrison, 2.1f);
        PlayEffect(adelphel, ActionId.BrightwingedFlight, 1.1f, target: charibert?.GameObjectId);
    }

    private void EmpowerCharibert()
    {
        charibert?.AddStatus(StatusId.BrightwingedFortitude, 33f);
        charibert?.AddStatus(StatusId.BrightwingedFury, 33f);
    }

    private void SpawnHaurchefant()
    {
        haurchefant = SpawnNpc(BNpcBaseId.Haurchefant, BNpcNameId.Haurchefant, HaurchefantMaxHp, new Placement(Vector3.Zero, MathF.PI / 2f), EnemyListMode.Never);
        state.Haurchefant = haurchefant;
        if (haurchefant == null) return;
        haurchefant.Attacked += HealHaurchefant;
        haurchefant.ActorControl.SetModelState(HoldingHisShield);
        haurchefant.PlayActionTimeline(TimelineId.HaurchefantRunsIn);
    }

    private void SpearReachesHaurchefant()
    {
        PlayEffect(zephirin, ActionId.SpearOfTheFury, 1.1f, target: haurchefant?.GameObjectId);
        spear = SpawnNpc(BNpcBaseId.SpearOfTheFury, BNpcNameId.SpearOfTheFury, SpearMaxHp, new Placement(new Vector3(1f, 0f, 0f), -MathF.PI / 2f), EnemyListMode.OnlyWhenVisible);
    }

    // Under the limit break he can still be healed; without it nothing heals him any more.
    private void CutHaurchefantsHealing()
    {
        shieldedFromTheSpear = HasLimitBreak(haurchefant);
        haurchefant?.AddStatusParam(StatusId.HoldsTheSpear, 0x126);
        haurchefant?.AddStatus(shieldedFromTheSpear ? StatusId.HpRecoveryDownWeak : StatusId.HpRecoveryDownFull, RecoveryDownSeconds);
    }

    private void HealHaurchefant(SimCharacter by)
    {
        if (by is not ISimPartyMember { Role: PartyRole.RegenHealer or PartyRole.ShieldHealer }) return;
        if (haurchefantHealth <= 0f || haurchefant is not { } him || him.HasStatus(StatusId.HpRecoveryDownFull)) return;
        SetHaurchefantHealth(MathF.Min(1f, haurchefantHealth + HealShare));
    }

    private void Shockwave()
    {
        if (haurchefantHealth <= 0f) return;
        // A limit break that came too late still wears the spear down from its next shockwave.
        var sustained = shieldedFromTheSpear;
        shieldedFromTheSpear |= HasLimitBreak(haurchefant);
        PlayEffect(spear, sustained ? ActionId.SustainedShockwave : ActionId.Shockwave, 0.6f);
        HurtHaurchefant(sustained ? SustainedShockwaveShare * (HasLimitBreak(haurchefant) ? LimitBreakTaken : 1f) : ShockwaveShare);
    }

    private void PureOfHeart()
    {
        PlayEffect(charibert, ActionId.PureOfHeart, 2.1f);
        HurtHaurchefant(PureOfHeartShare * (HasLimitBreak(haurchefant) ? LimitBreakTaken : 1f));
    }

    private void HurtHaurchefant(float share)
    {
        if (haurchefantHealth <= 0f) return;
        SetHaurchefantHealth(MathF.Max(0f, haurchefantHealth - share));
        if (haurchefantHealth <= 0f) LoseHaurchefant();
    }

    private void SetHaurchefantHealth(float health)
    {
        haurchefantHealth = health;
        haurchefant?.SetHealth(HaurchefantMaxHp, health);
        if (health <= 0f || haurchefant == null) return;
        if (health >= WornDownBelow) haurchefant.RemoveStatus(StatusId.WornDown);
        else if (!haurchefant.HasStatus(StatusId.WornDown)) haurchefant.AddStatusParam(StatusId.WornDown, 0x127);
    }

    // The fight kills nobody for it: what is under way plays on, then it goes back to phase 2's Thordan.
    private void LoseHaurchefant()
    {
        world.Fail(haurchefant?.HasStatus(StatusId.HpRecoveryDownFull) == true
            ? "Haurchefant died: the tank limit break was not on him when the spear hit, so no heal reached him"
            : "Haurchefant died: he needs single-target heals until the spear breaks");
        state.Haurchefant = null;
        foreach (var status in new[] { StatusId.HoldsTheSpear, StatusId.HpRecoveryDownWeak, StatusId.HpRecoveryDownFull, StatusId.WornDown })
            haurchefant?.RemoveStatus(status);
        haurchefant?.AddStatusParam(StatusId.Fallen, 0x8B4);
        spear?.SetTargetable(false);
        world.Events.Add(2f, () => haurchefant?.SetTargetable(false));
        world.Events.Add(PhaseTwoReturns, BackToPhaseTwo);
    }

    private void BackToPhaseTwo()
    {
        world.Events.KeepWindow(world.Events.Elapsed, world.Events.Elapsed);
        prison.Release();
        DespawnAll();
        world.Map.DirectorUpdate(ArenaDirector.Layout, 0U, ArenaDirector.ThordanLayout);
        world.Map.DirectorUpdate(ArenaDirector.MapChange, ArenaDirector.ThordanMap);
        world.Map.SetWeather(DsrZone.Oppression);
        world.Events.Add(0.2f, () => thordan = SpawnNpc(BNpcBaseId.Thordan, BNpcNameId.Thordan, ThordanMaxHp, new Placement(Vector3.Zero, MathF.PI), EnemyListMode.Always));
        world.Events.Add(4f, DespawnAll);
    }

    private void KnightsLeave()
    {
        adelphel?.ActorControl.SetModelState(0);
        var leaving = new[] { zephirin, grinnaux, adelphel };
        foreach (var knight in leaving) knight?.PlayActionTimeline(TimelineId.KnightVanish);
        world.Events.Add(0.9f, () => { foreach (var knight in leaving) knight?.Despawn(); });
    }

    private void BreakTheSpear()
    {
        if (haurchefantHealth <= 0f) return;
        state.Haurchefant = null;
        spear?.ActorControl.CancelCast(ActionId.Pierce, CastCancelReason.Interrupted);
        spear?.SetHealth(SpearMaxHp, 0f);
        spear?.SetTargetable(false);
        PlayEffect(spear, ActionId.SpearBroken, 1.1f);
        spear?.FadeOut();
        foreach (var status in new[] { StatusId.HoldsTheSpear, StatusId.HpRecoveryDownWeak, StatusId.WornDown })
            haurchefant?.RemoveStatus(status);
        haurchefant?.SetTargetable(false);
    }

    private void DespawnAll()
    {
        state.Haurchefant = null;
        prison.Clear();
        foreach (var enemy in new[] { adelphel, grinnaux, charibert, zephirin, haurchefant, spear, thordan }) enemy?.Despawn();
    }

    private static bool HasLimitBreak(SimCharacter? character) => character != null && TankLimitBreaks.Any(status => character.HasStatus(status));

    private SimEnemy? SpawnNpc(uint baseId, uint nameId, uint maxHp, Placement placement, EnemyListMode enemyList) =>
        world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId,
            NameId: nameId,
            Level: Level,
            Targetable: false,
            EnemyList: enemyList,
            Placement: placement,
            IsHostile: baseId != BNpcBaseId.Haurchefant,
            NpcSpawnTemplate: BuildSpawnTemplate(baseId, nameId, maxHp)));

    private static void PlayEffect(SimEnemy? caster, uint actionId, float animationLock, GameObjectId? target = null) =>
        caster?.NativeActionEffect(actionId, animationLock, (ushort)actionId, 0, ActionType.Action, 0,
            position: caster.Position, animationTargetId: target ?? caster.GameObjectId);

    public MpMessage? BuildReplayStateMessage() => state is { } s ? new DsrP4RewindAiReplayStateMessage(s.LimitBreakTank) : null;

    // A healer can only target him as an ally.
    public byte[]? BuildSpawnTemplate(uint baseId, uint nameId, uint maxHp) => DsrNpcSpawn.Build(baseId, nameId, maxHp, hostile: baseId != BNpcBaseId.Haurchefant);

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not DsrP4RewindAiReplayStateMessage msg || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        if (DsrP4RewindState.FromNetworkReplay(msg.LimitBreakTank) is not { } shadowState) return null;
        ((IScenarioAi<DsrP4RewindState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }

    public void RefreshLiveHandles(object shadowState, IReadOnlyDictionary<int, SimEnemy> peerEnemies)
    {
        if (shadowState is DsrP4RewindState shadow) shadow.Haurchefant ??= peerEnemies.Values.FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.Haurchefant);
    }
}
