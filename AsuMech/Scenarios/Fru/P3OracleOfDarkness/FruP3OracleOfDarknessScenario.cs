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
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P3OracleOfDarkness.FruP3OracleOfDarknessState;
using static AsuMech.Scenarios.Fru.P3OracleOfDarkness.FruP3OracleOfDarknessState.UltimateRelativityRolls;
using static AsuMech.Scenarios.Fru.P3OracleOfDarkness.FruP3OracleOfDarknessState.ApocalypseRolls;
using Actions = AsuMech.Scenarios.Fru.FruActions;

namespace AsuMech.Scenarios.Fru.P3OracleOfDarkness;

// The Oracle of Darkness from the Ice Veil's fall to Memory's End, on one clock that starts as the
// Veil breaks. A practice plays one mechanic alone from where the phase has it.
public sealed class FruP3OracleOfDarknessScenario : ISectionedScenario, IMultiplayerReplayable
{
    public string Name => "Oracle of Darkness";
    public IPhase Phase => Practiced.Start > 0f ? FruZone.P3 : FruZone.P3Opening;
    public bool SupportsMultiplayer => true;
    // The Stun holds everyone.
    public bool MirrorsHostStatuses => true;

    public IReadOnlyList<IScenarioAi> AiStrats { get; } =
        [FruP3OracleOfDarknessAi.Na(), FruP3OracleOfDarknessAi.JpMana(), FruP3OracleOfDarknessAi.EuLpdu(), FruP3OracleOfDarknessAi.Kr()];

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;

    public IReadOnlyList<ScenarioSection> Sections { get; } = FruP3OracleOfDarknessPractice.All.Select(e => new ScenarioSection(e.Label, e.Covers)).ToList();

    public int SelectedSection
    {
        get => (int)settingsWindow.Overrides.Practice;
        set => settingsWindow.Overrides.Practice = (FruP3Practice)value;
    }

    // Her music starts just before the Veil falls.
    public float BgmSecondsAtStart => Practiced.Start + 0.9f + (world is { Continued: true } ? ContinuedFrom : 0f);

    private readonly FruP3OracleOfDarknessSettingsWindow settingsWindow = new();
    private FruP3PracticeEntry Practiced => FruP3OracleOfDarknessPractice.Of(settingsWindow.Overrides.Practice);

    // Her reach past touching hitboxes.
    private const float Reach = 2f;
    // She stops a little inside it, so a swing is not lost to where her last step ends.
    private const float ClosesTo = Reach - 0.25f;
    // UNVERIFIED: her own pace was never observed; every pull's tank kept her where she stood.
    private const float WalkSpeed = 6f;
    private const float HandOverSeconds = 0.5f;
    private const ushort LeavingTimeline = 0xC8D;
    private const byte UsurperBoundModelState = 0x1F;
    private const ushort UsurperBoundTimeline = 0xCA7;
    private const float DrawnAfter = 0.5f;
    private const ushort UsurperLeavingTimeline = 0x11E5;
    // One scene over the three of them, 15s long and started together: the Usurper reaches out and the
    // purple burst goes off as Junction hits, Gaia fades, and the Oracle steps out of the portal where
    // she stood. UNVERIFIED that these are the rows retail sends: matched by length and by when Gaia
    // and the Oracle hide and show.
    private const float JunctionSceneAt = 10.33f;
    private const ushort UsurperJunctionTimeline = 0xCA8;
    private const ushort GaiaJunctionTimeline = 0x11DE;
    private const ushort OracleJunctionTimeline = 0x11D3;
    private const byte GaiaModelState = 0x21;
    // The Ice Veil falls at this phase's time 0, and a run carried on from P2 starts this long after that.
    private const float ContinuedFrom = 2.72f;

    private static readonly float[] AutoAttacks = [96.21f, 104.24f, 112.28f, 115.32f, 120.37f, 128.41f, 135.48f, 164.69f, 172.74f];

    private static readonly Vector3 OracleEntrance = new(0, 0, 10);
    // Darkest Dance lands her this far out towards its target; UNVERIFIED for a target nearer than that.
    private const float DanceLandingDistance = 11f;

    private const uint LightBeatState = 4;
    // Bit n plays the light SGB's timeline n: shine_front_a1, front_a2, off, front_a3, right_a1,
    // right_a2, rleft_a1, rleft_a2. A spoke light curls toward its own right or left.
    private const uint CenterLightMask = 0x1;
    private const uint ClockwiseSpokeLightMask = 0x10;
    private const uint ClockwiseLastSpokeLightMask = 0x20;
    private const uint CounterclockwiseSpokeLightMask = 0x40;
    private const uint CounterclockwiseLastSpokeLightMask = 0x80;
    private const uint LightArg2Base = 0x40;

    private SimWorld world = null!;
    private FruP3OracleOfDarknessState state = null!;
    private UltimateRelativityRolls relativity = null!;
    private ApocalypseRolls apocalypse = null!;
    // Polled by the multiplayer host; null until Run has rolled it.
    public FruP3OracleOfDarknessState? LastState { get; private set; }
    private SimEnemy? oracle, usurper, gaia;
    private PartyRole enmity;
    private bool free;
    private readonly SimEnemy?[] hourglasses = new SimEnemy?[8];
    private readonly Vector3[] laserDirections = new Vector3[8];
    private readonly List<SimTether> speedTethers = [];
    private readonly Dictionary<PartyRole, Vector3> returns = new();
    private readonly List<SimEventObject?> centerLights = [];
    private readonly SimEventObject?[] spokeLights = new SimEventObject?[8];
    private Vector3 danceLanding;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP3OracleOfDarknessState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        LastState = state;
        relativity = state.UltimateRelativity!;
        apocalypse = state.Apocalypse!;
        oracle = usurper = gaia = null;
        enmity = PartyRole.MainTank;
        free = false;
        Array.Clear(hourglasses);
        speedTethers.Clear();
        returns.Clear();
        centerLights.Clear();
        Array.Clear(spokeLights);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP3OracleOfDarknessState>)AiStrats[idx]).Run(state, world);

        // She keeps the centre through Ultimate Relativity and from Spirit Taker to Darkest Dance;
        // between and after, she closes on whoever holds her.
        At(96f, Release);
        At(136.19f, Root);
        At(162.5f, Release);
        foreach (var swing in AutoAttacks) At(swing, AutoAttack);

        // The Oracle of Darkness takes the stage.
        var drawnAt = (world.Continued ? ContinuedFrom : 0f) + DrawnAfter;
        At(0f, SpawnUsurperAndGaia);
        At(0f, SpawnOracleUnseen);
        At(0f, () => world.Map.AddEffect(MapEffect.StageShow, MapEffect.IceVeilBreaking));
        // Retail poses the two P2 leaves standing. Here they have only just spawned: a pose given in
        // the spawn itself does not show, and one sent before the model is drawn is lost.
        At(drawnAt, () => gaia?.SetModelState(GaiaModelState));
        At(drawnAt, () => usurper?.SetModelState(UsurperBoundModelState));
        At(drawnAt + 0.09f, () => usurper?.PlayActionTimeline(UsurperBoundTimeline));
        At(2.25f, () => BattleTalk(0x17, GaiaBattleTalk, gaia));
        At(5.14f, () => world.Map.AddEffect(MapEffect.StageHide, MapEffect.IceVeilBreaking));
        At(8.29f, () => BattleTalk(0x18, UsurperBattleTalk, usurper));
        At(JunctionSceneAt, PlayTheJunctionScene);
        At(12.32f, () => usurper?.SetModelState(0));
        At(12.42f, () => usurper?.CastFromHelper(Actions.Junction, at: new Placement(Vector3.Zero, 0f)));
        At(15.31f, () => BattleTalk(0x19, GaiaBattleTalk, gaia));
        At(23.35f, () => BattleTalk(0x1A, BNpcNameId.Oracle, oracle));
        At(24.45f, () => usurper?.PlayActionTimeline(UsurperLeavingTimeline));
        At(26.02f, UsurperAndGaiaLeave);
        At(26.64f, TheStageTurnsToTheOracles);
        At(26.68f, OracleAppears);
        At(HellsJudgmentAt, () => oracle?.Cast(Actions.HellsJudgment));
        At(30.75f, EveryoneIsLeftOnOneHp);
        At(30.37f, () => BattleTalk(0x1B, BNpcNameId.Oracle, oracle));
        At(OracleTakesTheCentreAt, JumpToTheCentre);
        At(34.58f, LandOnTheCentre);
        At(34.9f, ThePartyIsHealedUp);

        // Ultimate Relativity.
        if (state.Practice == FruP3Practice.UltimateRelativity)
            At(Practiced.Start, () => SpawnOracle(new Placement(OracleEntrance, MathF.PI)));
        At(34.94f, StopTime);
        At(34.94f, () => BattleTalk(0xC, BNpcNameId.Oracle, oracle));
        At(CastAt, () => oracle?.Cast(Actions.UltimateRelativity));
        At(39.99f, () => BattleTalk(0xD, BNpcNameId.Oracle, oracle));
        At(AssignAt, AssignDebuffs);
        At(AssignAt, SpawnHourglasses);
        At(49.1f, TetherHourglasses);
        At(53.88f, () => SetHourglasses(MapEffect.RelativityHourglassFlowing, _ => true));
        At(54.73f, SpeedUpAndSlowDownHourglasses);
        for (var wave = 0; wave < 3; wave++)
        {
            var w = wave;
            At(HourglassFlowAt(w), () => SetHourglasses(MapEffect.RelativityHourglassDraining, clock => Wave(clock) == w));
            At(FireAt(w), () => ResolveFire(w));
            At(LaserStartAt(w), () => StartLasers(w));
            if (w < 2) At(ReturnAt(earlyReturn: w == 0), () => SaveReturns(earlyReturn: w == 0));
            At(LaserHitAt(w, 0), () => FireFirstLasers(w));
            for (var shot = 1; shot < LaserShots; shot++)
            {
                var s = shot;
                At(LaserHitAt(w, s), () => SweepLasers(w, s));
            }
        }
        At(StunAt, () => world.Party.ActiveMembers().ToList().ForEach(m => m.AddStatus(StatusId.Stun, StunEndAt - StunAt)));
        At(RewindAt, Rewind);
        At(FinalAt, ResolveReturnDebuffs);
        At(89.84f, () => oracle?.Cast(ActionId.ShellCrusherCast, animationLock: 0.2f));
        At(ShellCrusherAt, ShellCrusher);
        At(96.19f, () => oracle?.VoiceLine(VoiceLineId.ShockwavePulsar));
        At(96.15f, () => SetHourglasses(MapEffect.HourglassHide, _ => true));
        At(96.21f, RemoveHourglasses);
        At(96.21f, TimeFlowsAgain);
        At(96.29f, () => oracle?.Cast(Actions.ShockwavePulsar));

        // Apocalypse.
        if (state.Practice == FruP3Practice.Apocalypse)
        {
            At(Practiced.Start, PickUpAtApocalypse);
            At(109.12f, Release);
        }
        At(BlackHaloAt, BlackHalo);
        At(116.79f, () => oracle?.VoiceLine(VoiceLineId.SpellInWaitingRefrain));
        At(116.79f, () => oracle?.Cast(ActionId.SpellInWaitingRefrain, animationLock: 3.1f));
        At(119.56f, () => oracle?.AddStatus(StatusId.SpellInWaitingRefrain, sourceObject: oracle.GameObjectId));
        At(121.84f, () => MarkWaterHolders(LockonId.Stack, 1, 2, 3));
        At(121.93f, () => oracle?.Cast(ActionId.DarkWaterCast, animationLock: 3.1f));
        At(WaterTargetedAt, TargetWaterHolders);
        At(WaterAppliedAt, ApplyDarkWater);
        At(127.67f, () => oracle?.RemoveStatus(StatusId.SpellInWaitingRefrain, oracle.GameObjectId));
        At(129.98f, () => BattleTalk(0xB, BNpcNameId.Oracle, oracle));
        At(130.07f, () => oracle?.Cast(ActionId.ApocalypseCast, animationLock: 2.1f));
        At(130.57f, SpawnLights);
        At(WaterMarkerAt(1), () => MarkWaterHolders(LockonId.WaterCountdown, 1));
        At(134.81f, () => world.Map.AddEffect(MapEffect.OracleFloorApocalypse, MapEffect.OracleFloor));
        At(136.19f, () => oracle?.Cast(ActionId.SpiritTakerCast, animationLock: 0.2f));
        for (var beat = 0; beat < LightBeatCount; beat++)
        {
            var b = beat;
            At(LightBeatAt(b), () => BeatLights(b));
        }
        At(WaterAt(1), () => DarkWater(1));
        At(SpiritTakerAt, SpiritTaker);
        At(142.4f, JumpToTheCentre);
        At(143.07f, LandOnTheCentre);
        At(145.66f, () => world.Party.ActiveMembers().ToList().ForEach(m => m.AttachLockonVfx(LockonId.Spread)));
        At(145.75f, () => oracle?.Cast(ActionId.DarkEruptionCast, animationLock: 3.1f));
        for (var wave = 0; wave < WaveCount; wave++)
        {
            var w = wave;
            At(WaveAt(w), () => Explode(w));
        }
        At(WaterMarkerAt(2), () => MarkWaterHolders(LockonId.WaterCountdown, 2));
        At(DarkEruptionAt, DarkEruption);
        At(153.43f, () => oracle?.Cast(ActionId.DarkestDanceCast, animationLock: 0.2f));
        At(WaterAt(2), () => DarkWater(2));
        At(DarkestDanceAt, DarkestDance);
        At(DanceLandsAt, () => oracle?.SetPosition(danceLanding));
        At(159.95f, () => world.Map.AddEffect(MapEffect.OracleFloorAfterApocalypse, MapEffect.OracleFloor));
        At(160.2f, RemoveLights);
        At(WaterMarkerAt(3), () => MarkWaterHolders(LockonId.WaterCountdown, 3));
        At(161.47f, () => oracle?.Cast(Actions.DarkestDanceKnockback));
        At(WaterAt(3), () => DarkWater(3));
        At(165.71f, () => oracle?.VoiceLine(VoiceLineId.ShockwavePulsar));
        At(165.81f, () => oracle?.Cast(Actions.ShockwavePulsar));
        At(174.48f, () => oracle?.Cast(ActionId.MemorysEnd, animationLock: 0.6f));
        At(184.45f, () => oracle?.CastFromHelper(Actions.MemorysEnd));
        At(187.97f, () => oracle?.PlayActionTimeline(LeavingTimeline));
        At(188.02f, () => oracle?.SetTargetable(false));

        At(FruP3OracleOfDarknessPractice.RunEnd(state.Practice) - HandOverSeconds, () => { });

        world.Events.Advance(Practiced.Start);
        if (world.Continued) world.Events.Advance(ContinuedFrom);
    }

    private void At(float time, Action action)
    {
        if (FruP3OracleOfDarknessPractice.Covers(state.Practice, time)) world.Events.Add(time, action);
    }

    // -- The Oracle --

    private void BattleTalk(uint line, uint speaker, SimEnemy? who)
    {
        if (who is not null) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, speaker, who.EntityId);
    }

    private void Spawned(SimEnemy? spawned)
    {
        oracle = spawned;
        if (oracle is not null) oracle.Provoked += TakeEnmity;
    }

    private void TakeEnmity(SimCharacter by)
    {
        if (by is not ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } tank) return;
        enmity = tank.Role;
        if (!free) return;
        oracle?.SetTarget(by, follow: false);
        Chase();
    }

    private SimCharacter? Tank()
    {
        if (world.Party.Get(enmity) is { } holder && holder.IsAlive()) return holder;
        var other = enmity == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
        return world.Party.Get(other) is { } next && next.IsAlive() ? next : null;
    }

    private void Release()
    {
        free = true;
        oracle?.SetTarget(Tank(), follow: false);
        Chase();
    }

    private void Root()
    {
        free = false;
        oracle?.Follow(null);
    }

    private void Chase()
    {
        if (!free || oracle is null || Tank() is not { } tank) return;
        oracle.Follow(tank, WalkSpeed, ClosesTo);
    }

    private void AutoAttack()
    {
        if (oracle is not { IsActive: true, Dead: false, Targetable: true, IsCasting: false } boss) return;
        if (Tank() is not { } tank) return;
        if (FlatDistance(boss.Position, tank.Position) > boss.HitboxRadius + tank.HitboxRadius + Reach) return;
        boss.Cast(Actions.OracleAttack, tank);
    }

    private static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    // Retail's move to a spot: she turns to it and plays the unnamed action, the server puts her on
    // the spot ~0.67s later, and she turns north after.
    private void JumpToTheCentre()
    {
        if (oracle is not { } boss) return;
        if (FlatDistance(boss.Position, Vector3.Zero) > 0.1f) boss.TurnTo(boss.Placement().Face(Vector3.Zero).Rotation);
        boss.Cast(ActionId.OracleReposition, animationLock: 1.1f);
    }

    private void LandOnTheCentre() => oracle?.SetPosition(new Placement(Vector3.Zero, MathF.PI));

    // -- The Oracle of Darkness takes the stage --

    // The Usurper stands as Absolute Zero left her; UNVERIFIED what model state 7 shows.
    private void SpawnUsurperAndGaia()
    {
        usurper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UsurperP2,
            NameId: BNpcNameId.Usurper,
            Level: Level,
            Placement: new Placement(Vector3.Zero, 0f),
            ModelCharaId: ModelCharaId.UsurperLight,
            InitialModeAttributeFlags: 0xFC,
            LayoutId: LayoutId.UsurperP2,
            Statuses: [new SpawnStatus(TransfigurationStatus, UsurperLightTransformation)]));
        usurper.SetTargetable(false);
        // UNVERIFIED that the Vision's gear is the intermission Gaia's.
        gaia = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.GaiaIntermission,
            NameId: BNpcNameId.GaiaIntermission,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Placement: new Placement(OracleEntrance, MathF.PI),
            IsHostile: false,
            Appearance: Appearance.VisionOfGaia));
    }

    private void SpawnOracleUnseen() => Spawned(world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.OracleP3,
        NameId: BNpcNameId.Oracle,
        Level: Level,
        Visibility: SpawnVisibility.HiddenUntilShown,
        EnemyList: EnemyListMode.Manual,
        Placement: new Placement(OracleEntrance, MathF.PI),
        LayoutId: LayoutId.OracleP3,
        Appearance: Appearance.Oracle)));

    private void SpawnOracle(Placement placement) => Spawned(world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.OracleP3,
        NameId: BNpcNameId.Oracle,
        Level: Level,
        Targetable: true,
        EnemyList: EnemyListMode.Always,
        Placement: placement,
        LayoutId: LayoutId.OracleP3,
        Appearance: Appearance.Oracle)));

    private void PlayTheJunctionScene()
    {
        usurper?.PlayActionTimeline(UsurperJunctionTimeline);
        gaia?.PlayActionTimeline(GaiaJunctionTimeline);
        oracle?.PlayActionTimeline(OracleJunctionTimeline);
    }

    private void UsurperAndGaiaLeave()
    {
        gaia?.Despawn();
        gaia = null;
        usurper?.Despawn();
        usurper = null;
    }

    private void EveryoneIsLeftOnOneHp()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive())) member.SetHealth(1);
    }

    // UNVERIFIED timing: the sim has no healing, so the party is simply full again as Ultimate Relativity starts.
    private void ThePartyIsHealedUp()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive())) member.SetHealth(member.MaxHealth);
    }

    // UNVERIFIED that the weather turns here: retail switches the stage's map effects at this moment.
    private void TheStageTurnsToTheOracles()
    {
        world.Map.AddEffect(MapEffect.StageHide, MapEffect.P2Platform);
        world.Map.AddEffect(MapEffect.StageShow, MapEffect.OracleStage);
        world.Map.AddEffect(MapEffect.StageShow, MapEffect.OracleFloor);
        world.Map.SetWeather(WeatherId.Oracle);
    }

    private void OracleAppears()
    {
        if (oracle is not { } boss) return;
        boss.SetTargetable(true);
        boss.SetVisibleInEnemyList(true);
    }

    // -- Ultimate Relativity --

    private void StopTime()
    {
        world.Map.SetWeather(WeatherId.TimeStop, 0f);
        world.Map.AddEffect(MapEffect.FreezeFloor, MapEffect.OracleStage);
    }

    // UNVERIFIED that the weather turns back here: retail thaws the stage at this moment.
    private void TimeFlowsAgain()
    {
        world.Map.SetWeather(WeatherId.Oracle);
        world.Map.AddEffect(MapEffect.ThawFloor, MapEffect.OracleStage);
    }

    private void AssignDebuffs()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            if (role == relativity.IceHolder) member.AddStatus(StatusId.DarkBlizzardWaiting, FireAt(1) - AssignAt);
            else member.AddStatus(StatusId.DarkFireWaiting, FireAt(FireWave(relativity.Debuff(role))) - AssignAt);
            var finalDebuff = relativity.Shadoweye(role) ? StatusId.ShadoweyeWaiting
                : relativity.DarkWater(role) ? StatusId.DarkWaterWaiting : StatusId.DarkEruptionWaiting;
            member.AddStatus(finalDebuff, FinalAt - AssignAt);
            member.AddStatus(StatusId.ReturnWaiting, ReturnAt(relativity.EarlyReturn(role)) - AssignAt);
            member.AddStatus(StatusId.RelativityClock, 42f);
        }
        for (var wave = 0; wave < 3; wave++)
            world.Party.Get(relativity.Darkness(wave))?.AddStatus(StatusId.UnholyDarknessWaiting, FireAt(wave) - AssignAt);
    }

    private void SpawnHourglasses()
    {
        for (var clock = 0; clock < 8; clock++)
        {
            hourglasses[clock] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.SorrowsHourglassP3,
                NameId: BNpcNameId.DelightsHourglass,
                Level: Level,
                EnemyList: EnemyListMode.Always,
                Placement: new Placement(relativity.Hourglass(clock), Facing(-relativity.Direction(clock))),
                LayoutId: LayoutId.RelativityHourglass));
        }
        SetHourglasses(MapEffect.RelativityHourglassShow, _ => true);
    }

    private void RemoveHourglasses()
    {
        foreach (var hourglass in hourglasses) hourglass?.Despawn();
        Array.Clear(hourglasses);
    }

    private void SetHourglasses(uint effect, Func<int, bool> clocks)
    {
        for (var clock = 0; clock < 8; clock++)
            if (clocks(clock)) world.Map.AddEffect(effect, relativity.HourglassSlot(clock));
    }

    private static float Facing(Vector3 direction) => MathF.Atan2(direction.X, direction.Z);

    private static bool Quickened(int clock) => Wave(clock) == 0;
    private static bool Slowed(int clock) => Wave(clock) == 2;

    private void TetherHourglasses()
    {
        oracle?.Cast(ActionId.Speed, animationLock: 3.1f);
        for (var clock = 0; clock < 8; clock++)
            if (Quickened(clock) || Slowed(clock))
                speedTethers.Add(world.Tether(hourglasses[clock], oracle, Quickened(clock) ? TetherId.Quicken : TetherId.Slow));
    }

    private void SpeedUpAndSlowDownHourglasses()
    {
        speedTethers.ForEach(tether => tether.Despawn());
        speedTethers.Clear();
        for (var clock = 0; clock < 8; clock++)
            if (Quickened(clock) || Slowed(clock))
                oracle?.CastFromHelper(Quickened(clock) ? Actions.Quicken : Actions.Slow, hourglasses[clock]);
    }

    private void ResolveFire(int wave)
    {
        foreach (var role in Enum.GetValues<PartyRole>().Where(role => relativity.HasFire(role, wave)))
            CastOn(Actions.DarkFire, role);
        if (wave == 1) CastOn(Actions.DarkBlizzard, relativity.IceHolder);
        CastOn(Actions.UnholyDarkness, relativity.Darkness(wave));
    }

    private void CastOn(EnemyAction action, PartyRole role)
    {
        if (world.Party.Get(role) is { } target && target.IsAlive()) oracle?.CastFromHelper(action, target);
    }

    private void StartLasers(int wave)
    {
        for (var clock = 0; clock < 8; clock++)
        {
            if (Wave(clock) != wave) continue;
            var param = relativity.Clockwise(clock) ? HourglassClockwiseParam : HourglassCounterclockwiseParam;
            hourglasses[clock]?.AddStatusParam(StatusId.HourglassRotation, param, 4f);
            hourglasses[clock]?.Cast(ActionId.SinboundMeltdownCast, animationLock: 0.2f);
        }
        SetHourglasses(MapEffect.RelativityHourglassEmptying, clock => Wave(clock) == wave);
    }

    // The first shot goes at whoever stands nearest the hourglass; the rest sweep on from there.
    private void FireFirstLasers(int wave)
    {
        for (var clock = 0; clock < 8; clock++)
        {
            if (Wave(clock) != wave) continue;
            var origin = relativity.Hourglass(clock);
            var bait = world.Party.ActiveMembers().MinBy(m => Vector3.DistanceSquared(m.Position, origin));
            var offset = bait is null ? Vector3.Zero : bait.Position - origin;
            laserDirections[clock] = offset.LengthSquared() > 0.0001f ? Vector3.Normalize(offset) : -relativity.Direction(clock);
            hourglasses[clock]?.CastFromHelper(Actions.SinboundMeltdownFirst, at: new Placement(origin, Facing(laserDirections[clock])));
        }
    }

    private void SweepLasers(int wave, int shot)
    {
        for (var clock = 0; clock < 8; clock++)
            if (Wave(clock) == wave)
                hourglasses[clock]?.CastFromHelper(Actions.SinboundMeltdownRest, at: new Placement(relativity.Hourglass(clock), SweepFacing(clock, shot)));
    }

    private float SweepFacing(int clock, int shot)
    {
        var angle = (relativity.Clockwise(clock) ? 1 : -1) * shot * MathF.PI / 12f;
        var d = laserDirections[clock];
        return Facing(new Vector3(d.X * MathF.Cos(angle) - d.Z * MathF.Sin(angle), 0f, d.X * MathF.Sin(angle) + d.Z * MathF.Cos(angle)));
    }

    private void SaveReturns(bool earlyReturn)
    {
        foreach (var role in Enum.GetValues<PartyRole>().Where(role => relativity.EarlyReturn(role) == earlyReturn))
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            returns[role] = member.Position;
            member.AddStatus(StatusId.Return, StunAt - ReturnAt(earlyReturn));
            world.PlaceGroundVfx(VfxId.ReturnMarker, member.Position);
        }
    }

    // Players keep the facing they have now, not the one they had when the Return was saved.
    private void Rewind()
    {
        foreach (var (role, position) in returns)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                member.CarryTo(position, TimelineId.Rewind);
    }

    private void ResolveReturnDebuffs()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (!relativity.Shadoweye(role))
                CastOn(relativity.DarkWater(role) ? Actions.DarkWater : Actions.DarkEruption, role);
            else if (world.Party.Get(role) is { } holder && holder.IsAlive())
                oracle?.CastFromHelper(Actions.Shadoweye, at: holder.Placement());
        }
    }

    private void ShellCrusher()
    {
        if (world.Party.Get(relativity.ShellCrusherTarget) is { } target && target.IsAlive()) oracle?.Cast(Actions.ShellCrusher, target);
    }

    // -- Apocalypse --

    // She is already on the centre where a practice picks the phase up here, and holds it until
    // Black Halo is out: a tank who starts the tab at the edge would otherwise pull her across the party.
    private void PickUpAtApocalypse()
    {
        SpawnOracle(new Placement(Vector3.Zero, MathF.PI));
        oracle?.SetTarget(Tank(), follow: false);
    }

    private void BlackHalo()
    {
        if (oracle is not { } boss || Tank() is not { } tank) return;
        tank.AttachLockonVfx(LockonId.BlackHalo);
        boss.Cast(Actions.BlackHalo, tank);
    }

    private void MarkWaterHolders(uint lockonId, params int[] durations)
    {
        foreach (var duration in durations)
            foreach (var role in apocalypse.WaterHolders(duration))
                if (world.Party.Get(role) is { } member && member.IsAlive()) member.AttachLockonVfx(lockonId);
    }

    private void TargetWaterHolders()
    {
        foreach (var holder in Enumerable.Range(1, 3).SelectMany(apocalypse.WaterHolders).Select(world.Party.Get))
            if (holder is not null && holder.IsAlive())
                oracle?.CastFromHelper(ActionId.DarkWaterTarget, holder, animationLock: 1.1f);
    }

    private void ApplyDarkWater()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (apocalypse.WaterDuration(role) is > 0 and var duration && world.Party.Get(role) is { } member && member.IsAlive())
            {
                member.AddStatus(StatusId.DarkWaterWaiting, WaterAt(duration) - WaterAppliedAt);
                member.AddStatus(StatusId.DarkWaterMarkerDelay, WaterMarkerAt(duration) - WaterAppliedAt);
            }
    }

    // Center lights face the first spokes; UNVERIFIED for Rotation 1.
    private void SpawnLights()
    {
        var centerRotation = -apocalypse.Rotation * MathF.PI / 4;
        centerLights.Clear();
        centerLights.Add(SpawnLight(0, new Placement(Vector3.Zero, centerRotation)));
        centerLights.Add(SpawnLight(1, new Placement(Vector3.Zero, centerRotation + MathF.PI)));
        var spokeTangent = apocalypse.Clockwise ? MathF.PI / 2 : -MathF.PI / 2;
        for (var spoke = 0; spoke < spokeLights.Length; spoke++)
            spokeLights[spoke] = SpawnLight(2 + spoke, new Placement(SpokePosition(spoke), spokeTangent - spoke * MathF.PI / 4));
    }

    private SimEventObject? SpawnLight(int index, Placement placement) => world.SpawnEventObject(new EventObjectSpawnConfig
    {
        EObjId = EObjId.ApocalypseLight,
        Placement = placement,
        EventId = DirectorEventId,
        TargetableStatus = 5,
        TimelineState = 4,
        Arg2 = (LightArg2Base + (uint)index) << 16 | 3,
    });

    private void BeatLights(int beat)
    {
        if (beat < 2)
            foreach (var light in centerLights) light?.PlayBeat(LightBeatState, CenterLightMask);
        var last = beat == LightBeatCount - 1;
        var mask = apocalypse.Clockwise
            ? last ? ClockwiseLastSpokeLightMask : ClockwiseSpokeLightMask
            : last ? CounterclockwiseLastSpokeLightMask : CounterclockwiseSpokeLightMask;
        foreach (var step in LitSteps(beat))
        {
            spokeLights[apocalypse.Spoke(step)]?.PlayBeat(LightBeatState, mask);
            spokeLights[(apocalypse.Spoke(step) + 4) % 8]?.PlayBeat(LightBeatState, mask);
        }
    }

    private void RemoveLights()
    {
        foreach (var light in centerLights.Concat(spokeLights)) light?.Despawn();
        centerLights.Clear();
        Array.Clear(spokeLights);
    }

    private void DarkWater(int duration)
    {
        foreach (var holder in apocalypse.WaterHolders(duration).Select(world.Party.Get))
            if (holder is not null && holder.IsAlive())
                oracle?.CastFromHelper(Actions.DarkWater, holder);
    }

    private void SpiritTaker()
    {
        if (oracle is not { } boss || world.Party.Get(apocalypse.SpiritTakerTarget) is not { } target || !target.IsAlive()) return;
        boss.Cast(Actions.SpiritTaker, target);
        var landing = OracleJump.Landing(boss.Position, target.Position);
        world.Events.Add(0.7f, () => boss.SetPosition(landing));
    }

    private void Explode(int wave)
    {
        foreach (var position in apocalypse.Explosions(wave))
            oracle?.CastFromHelper(Actions.Apocalypse, at: new Placement(position, 0f));
    }

    // Retail casts the targeted helper actions from where the Oracle stands.
    private void DarkEruption()
    {
        foreach (var member in world.Party.ActiveMembers().ToList())
            oracle?.CastFromHelper(Actions.DarkEruption, member);
    }

    private void DarkestDance()
    {
        if (oracle is not { } boss) return;
        var target = world.Party.ActiveMembers().MaxBy(m => Vector3.DistanceSquared(m.Position, boss.Position));
        if (target is null) return;
        boss.Cast(Actions.DarkestDance, target);
        var offset = target.Position - boss.Position;
        danceLanding = offset.LengthSquared() > 0.0001f ? boss.Position + Vector3.Normalize(offset) * DanceLandingDistance : boss.Position;
    }

    public MpMessage? BuildReplayStateMessage()
        => LastState is not { } s ? null : new FruP3OracleOfDarknessAiReplayStateMessage((int)s.Practice,
            s.UltimateRelativity is { } r ? new(Enum.GetValues<PartyRole>().Select(r.Debuff).ToArray(), r.DpsIce, r.North, r.ClockwiseMask) : null,
            s.Apocalypse is { } a ? new(a.WaterDurations.ToArray(), a.Rotation, a.Clockwise) : null);

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not FruP3OracleOfDarknessAiReplayStateMessage msg || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        if (!Enum.IsDefined((FruP3Practice)msg.Practice)) return null;
        var practice = (FruP3Practice)msg.Practice;
        var relativityRolls = msg.UltimateRelativity is { } r ? UltimateRelativityRolls.FromNetworkReplay(r.Debuffs, r.DpsIce, r.North, r.ClockwiseMask) : null;
        var apocalypseRolls = msg.Apocalypse is { } a ? ApocalypseRolls.FromNetworkReplay(a.WaterDurations, a.Rotation, a.Clockwise) : null;
        var shadowState = new FruP3OracleOfDarknessState(practice, relativityRolls, apocalypseRolls);
        if (shadowState.Plays(FruP3Practice.UltimateRelativity) != relativityRolls is not null
            || shadowState.Plays(FruP3Practice.Apocalypse) != apocalypseRolls is not null) return null;
        ((IScenarioAi<FruP3OracleOfDarknessState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }
}
