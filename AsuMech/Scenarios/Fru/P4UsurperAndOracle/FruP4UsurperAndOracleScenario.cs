using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.EnemyActions;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Map;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P4UsurperAndOracle.FruP4UsurperAndOracleState;
using static AsuMech.Scenarios.Fru.P4UsurperAndOracle.FruP4UsurperAndOracleState.CrystallizeTimeRolls;
using static AsuMech.Scenarios.Fru.P4UsurperAndOracle.FruP4UsurperAndOracleState.DarklitDragonsongRolls;
using Actions = AsuMech.Scenarios.Fru.FruActions;

namespace AsuMech.Scenarios.Fru.P4UsurperAndOracle;

// The Usurper and the Oracle from the Usurper's return to their enrage, on one clock that
// starts as she spawns. A practice plays one mechanic alone from where the phase has it.
//
// Simplification: the Great Wyrm is gone from Crystallize Time on.
public sealed class FruP4UsurperAndOracleScenario : ISectionedScenario, IMultiplayerReplayable
{
    public string Name => "Usurper and Oracle";
    public IPhase Phase => FruZone.P4;
    public bool SupportsMultiplayer => true;
    // The Crystallize Time strat reacts to the Wyrmclaw and Wyrmfang it sees going, and the Stun holds everyone.
    public bool MirrorsHostStatuses => true;

    public IReadOnlyList<IScenarioAi> AiStrats { get; } =
    [
        FruP4UsurperAndOracleAi.Na(playerBaitsSomberDance: false), FruP4UsurperAndOracleAi.Na(playerBaitsSomberDance: true),
        FruP4UsurperAndOracleAi.Jp(),
        FruP4UsurperAndOracleAi.EuLpdu(playerBaitsSomberDance: false), FruP4UsurperAndOracleAi.EuLpdu(playerBaitsSomberDance: true), FruP4UsurperAndOracleAi.Kr(),
    ];

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => Practiced.Practice != FruP4Practice.Materialization;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;

    public IReadOnlyList<ScenarioSection> Sections { get; } = FruP4UsurperAndOraclePractice.All.Select(e => new ScenarioSection(e.Label, e.Covers)).ToList();

    public int SelectedSection
    {
        get => (int)settingsWindow.Overrides.Practice;
        set => settingsWindow.Overrides.Practice = (FruP4Practice)value;
    }

    // Retail's track starts 8.2s into the phase.
    public float BgmSecondsAtStart => MathF.Max(0f, Practiced.Start - 8.2f);

    private readonly FruP4UsurperAndOracleSettingsWindow settingsWindow = new();
    private P4PracticeEntry Practiced => FruP4UsurperAndOraclePractice.Of(settingsWindow.Overrides.Practice);

    // Her reach past touching hitboxes.
    private const float Reach = 2f;
    // She stops a little inside it, so a swing is not lost to where her last step ends.
    private const float ClosesTo = Reach - 0.25f;
    private const float WalkSpeed = 9f;

    // Only the Usurper swings, and only while targetable with no cast bar up.
    private static readonly float[] UsurperAutoAttacks = [27f, 30.03f, 33.06f, 67.97f];
    private static readonly EnemyAction RootedAttack = Actions.UsurperDragonAttack with
    {
        Cast = Actions.UsurperDragonAttack.Cast with { FaceTarget = false },
    };

    // Curse chains stretched shorter than this snap. UNVERIFIED: retail's limit lies between 9.4 and 9.8.
    private const float CurseMinLength = 9.5f;
    // It takes every one of these and breaks on any other hit.
    private static readonly uint[] FragmentSurvives =
    [
        ActionId.DarklitDragonsong, ActionId.HallowedWingsLeft, ActionId.HallowedWingsRight,
        ActionId.CrystallizeTimeOracle, ActionId.Maelstrom, ActionId.TidalLightFirst, ActionId.TidalLightRest, ActionId.Quietus,
        ActionId.HallowedWingsKnockback,
    ];

    private static readonly Vector3 OracleCenterSpot = new(0, 0, 5);
    private static readonly Vector3 UsurperAkhMornSpot = new(-3.55f, 0, 0);
    private static readonly Vector3 OracleAkhMornSpot = new(3.53f, 0, 0);
    private static readonly Vector3 UsurperCrystallizeSpot = new(0, 0, 5);

    private const float PuddleLifetime = 17.8f;
    private const float PuddleGrace = 1f;
    private const float PuddleRadius = 1f;
    private const float PuddleDelay = 0.9f;
    private const float PuddleFadeOut = 3.3f;
    // Each puddle's Arg2 index counts from here in drop order, east before west.
    private const uint PuddleArg2Base = 0x50;
    // The ModelScale row the heads spawn at, and the Activate state that shrinks them at their
    // first catch.
    private const byte DragonSpawnScale = 8;
    private const uint DragonShrunkState = 4;

    private SimWorld world = null!;
    private FruP4UsurperAndOracleState state = null!;
    private DarklitDragonsongRolls darklit = null!;
    private CrystallizeTimeRolls crystallize = null!;
    // Polled by the multiplayer host; null until Run has rolled it. Its Crystallize Time rolls
    // aliasing `crystallize` is what lets BuildMidRunUpdateMessage see the puddles as they drop.
    public FruP4UsurperAndOracleState? LastState { get; private set; }
    // Edge-triggers BuildMidRunUpdateMessage.
    private List<DragonPuddleState> sentPuddles = [];
    private IScenarioAi<FruP4UsurperAndOracleState>? ai;
    private SimEnemy? usurper, oracle, wyrm, fragment, gaia, ryne;
    private PartyRole enmity;
    private bool free;
    private readonly List<Vector3> akhRhaiPuddles = [];
    private readonly List<SimTether> links = [];
    private bool fragmentBroken;
    private readonly List<MapEffectTower> towers = [];
    private readonly SimEnemy?[] hourglasses = new SimEnemy?[6];
    private readonly SimEnemy?[] dragons = new SimEnemy?[2];
    private readonly int[] dragonCatches = new int[2];
    private readonly float[] dragonReadyAt = new float[2];
    private readonly PartyRole?[] lastCatcher = new PartyRole?[2];
    private readonly List<SimTether> speedTethers = [];
    private readonly Dictionary<PartyRole, (float DroppedAt, SimEventObject? Visual)> puddles = new();
    private readonly Dictionary<PartyRole, Vector3> returns = new();

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP4UsurperAndOracleState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        LastState = state;
        darklit = state.DarklitDragonsong!;
        crystallize = state.CrystallizeTime!;
        usurper = oracle = wyrm = fragment = gaia = ryne = null;
        enmity = PartyRole.MainTank;
        free = false;
        links.Clear();
        fragmentBroken = false;
        towers.Clear();
        akhRhaiPuddles.Clear();
        sentPuddles = [];
        Array.Clear(hourglasses);
        Array.Clear(dragons);
        Array.Clear(dragonCatches);
        Array.Clear(lastCatcher);
        Array.Fill(dragonReadyAt, DragonsMoveAt + DragonHitCooldown);
        speedTethers.Clear();
        puddles.Clear();
        returns.Clear();
        ai = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<FruP4UsurperAndOracleState>)AiStrats[idx] : null;
        ai?.Run(state, world);

        world.Events.Add(Practiced.Start, SpawnActors);

        // The Usurper closes on whoever holds her from the moment she can be targeted until her
        // jump to the centre before Darklit Dragonsong. There she stands facing north, swinging
        // without turning, until just before her jump for Akh Morn. The Oracle never walks after anyone.
        At(FruP4Practice.Materialization, TargetableAt, Release);
        // A practice seats the party at the south entrance, so she waits on her side until it stacks for Akh Rhai.
        if (!state.Plays(FruP4Practice.Materialization)) At(FruP4Practice.DarklitDragonsong, 24.06f, Release);
        At(FruP4Practice.DarklitDragonsong, 32.26f, Root);
        At(FruP4Practice.DarklitDragonsong, 67.9f, Release);
        At(FruP4Practice.DarklitDragonsong, 69f, Root);
        foreach (var swing in UsurperAutoAttacks) At(FruP4Practice.DarklitDragonsong, swing, AutoAttack);

        // Materialization.
        At(FruP4Practice.Materialization, 1.6f, () => BattleTalk(usurper, 0x1C, UsurperBattleTalk));
        At(FruP4Practice.Materialization, TargetableAt, Appear);
        At(FruP4Practice.Materialization, 9.7f, () => BattleTalk(usurper, 0x1D, UsurperBattleTalk));
        At(FruP4Practice.Materialization, MaterializationAt, () => usurper?.Cast(ActionId.Materialization));
        At(FruP4Practice.Materialization, 16f, () => world.Map.AddEffect(MapEffect.FragmentOfFateShow, MapEffect.FragmentOfFate));
        At(FruP4Practice.Materialization, FragmentAt, () => fragment = world.SpawnEnemy(FruP4Actors.Fragment()));
        At(FruP4Practice.Materialization, 17f, () => gaia?.PlayActionTimeline(TimelineId.VisionAppear));
        At(FruP4Practice.Materialization, 17f, () => ryne?.PlayActionTimeline(TimelineId.VisionAppear));

        // Akh Rhai, Darklit Dragonsong, Path of Light, Spirit Taker, Hallowed Wings, Somber Dance,
        // Akh Morn, Morn Afah.
        At(FruP4Practice.DarklitDragonsong, DarklitDragonsongStartsAt, SpawnOracle);
        At(FruP4Practice.DarklitDragonsong, 18.46f, () => oracle?.SetTarget(world.Party.Get(PartyRole.OffTank), follow: false));
        At(FruP4Practice.DarklitDragonsong, 18.86f, () => BattleTalk(usurper, 0x5, UsurperBattleTalk));
        At(FruP4Practice.DarklitDragonsong, 18.96f, () => usurper?.ActorControl.Transform(UsurperDragonBNpcState));
        At(FruP4Practice.DarklitDragonsong, 18.96f, () => usurper?.AddStatusParam(TransfigurationStatus, UsurperDragonTransformation));
        At(FruP4Practice.DarklitDragonsong, 18.96f, () => usurper?.SetModelState(4));
        At(FruP4Practice.DarklitDragonsong, 19.36f, SpawnGreatWyrm);
        At(FruP4Practice.DarklitDragonsong, 19.86f, () => wyrm?.SetTarget(world.Party.Get(PartyRole.OffTank), follow: false));
        At(FruP4Practice.DarklitDragonsong, 24.06f, AkhRhai);
        At(FruP4Practice.DarklitDragonsong, 24.06f, DrachenArmor);
        At(FruP4Practice.DarklitDragonsong, 24.06f, EdgeOfOblivion);
        for (var hit = 0; hit < 10; hit++)
            At(FruP4Practice.DarklitDragonsong, 26.61f + hit * 0.59f, RepeatAkhRhai);
        At(FruP4Practice.DarklitDragonsong, 30.06f, () => oracle?.PlayActionTimeline(TimelineId.OracleShow));
        At(FruP4Practice.DarklitDragonsong, 30.06f, () => oracle?.SetTargetable(true));
        At(FruP4Practice.DarklitDragonsong, 32.26f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        At(FruP4Practice.DarklitDragonsong, 32.26f, () => oracle?.Face(OracleCenterSpot));
        At(FruP4Practice.DarklitDragonsong, 32.26f, () => oracle?.Cast(ActionId.OracleReposition, animationLock: 1.1f));
        At(FruP4Practice.DarklitDragonsong, 32.86f, () => usurper?.SetPosition(new Placement(Vector3.Zero, MathF.PI)));
        At(FruP4Practice.DarklitDragonsong, 32.86f, () => wyrm?.SetPosition(Vector3.Zero));
        At(FruP4Practice.DarklitDragonsong, 32.86f, () => oracle?.SetPosition(OracleCenterSpot));
        At(FruP4Practice.DarklitDragonsong, 33.46f, () => oracle?.SetRotation(0f));
        At(FruP4Practice.DarklitDragonsong, 33.46f, () => BattleTalk(usurper, 0x6, UsurperBattleTalk));
        At(FruP4Practice.DarklitDragonsong, 33.46f, () => MarkWaters(LockonId.Stack));
        At(FruP4Practice.DarklitDragonsong, 33.56f, () => usurper?.Cast(Actions.DarklitDragonsong));
        At(FruP4Practice.DarklitDragonsong, 33.56f, () => oracle?.Cast(ActionId.DarklitDragonsongOracle, animationLock: 3.1f));
        At(FruP4Practice.DarklitDragonsong, 35.46f, () => gaia?.PlayActionTimeline(TimelineId.GaiaDarklit));
        At(FruP4Practice.DarklitDragonsong, 35.46f, () => ryne?.PlayActionTimeline(TimelineId.RyneDarklit));
        At(FruP4Practice.DarklitDragonsong, 36.66f, () => gaia?.SetModelState(0x1F));
        At(FruP4Practice.DarklitDragonsong, 36.66f, () => ryne?.SetModelState(0x05));
        At(FruP4Practice.DarklitDragonsong, 38.56f, () => Waters().ForEach(m => m.AddStatus(StatusId.DarkWaterWaiting, DarkWaterAt - 38.56f)));
        At(FruP4Practice.DarklitDragonsong, 38.56f, () => Waters().ForEach(m => m.AddStatus(StatusId.DarkWaterMarkerDelay, 35.1f - 21.1f)));
        At(FruP4Practice.DarklitDragonsong, ChainsAt, () => world.Party.ActiveMembers().ToList().ForEach(m => m.AddStatus(StatusId.Lightsteeped, 12f, 3, overrideStacks: true)));
        At(FruP4Practice.DarklitDragonsong, ChainsAt, () => Chain(StatusId.RefulgentChain, TetherId.ChainsOfEverlastingLight, CursesAt - ChainsAt));
        At(FruP4Practice.DarklitDragonsong, 41.56f, ShowTowers);
        At(FruP4Practice.DarklitDragonsong, 41.56f, () => BattleTalk(gaia, 0x7, BNpcNameId.Gaia));
        At(FruP4Practice.DarklitDragonsong, 41.66f, () => usurper?.Cast(ActionId.PathOfLightCast, animationLock: 2.1f));
        At(FruP4Practice.DarklitDragonsong, CursesAt, () => Chain(StatusId.RefulgentFate, TetherId.CurseOfEverlastingLight, CursesEndAt - CursesAt)
            .ForEach(curse => curse.BreaksWhen(t => t.StretchLt(CurseMinLength))));
        At(FruP4Practice.DarklitDragonsong, 46.56f, () => BattleTalk(ryne, 0x8, BNpcNameId.Ryne));
        At(FruP4Practice.DarklitDragonsong, TowersAt, BrightHunger);
        At(FruP4Practice.DarklitDragonsong, 49.66f, () => oracle?.Cast(ActionId.SpiritTakerCast, animationLock: 0.2f));
        At(FruP4Practice.DarklitDragonsong, 50.51f, PathOfLight);
        At(FruP4Practice.DarklitDragonsong, 52.46f, () => BattleTalk(gaia, 0x9, BNpcNameId.Gaia));
        At(FruP4Practice.DarklitDragonsong, 52.56f, () => MarkWaters(LockonId.WaterCountdown));
        At(FruP4Practice.DarklitDragonsong, 52.76f, HallowedWings);
        At(FruP4Practice.DarklitDragonsong, 53.06f, DarklitSpiritTaker);
        At(FruP4Practice.DarklitDragonsong, 55.86f, () => oracle?.Cast(ActionId.SomberDanceCast, animationLock: 0.2f));
        At(FruP4Practice.DarklitDragonsong, DarkWaterAt, DarkWater);
        At(FruP4Practice.DarklitDragonsong, 61.26f, () => SomberDance(Actions.SomberDanceFar, farthest: true));
        At(FruP4Practice.DarklitDragonsong, 62.86f, EdgeOfOblivion);
        At(FruP4Practice.DarklitDragonsong, 64.46f, () => SomberDance(Actions.SomberDanceNear, farthest: false));
        At(FruP4Practice.DarklitDragonsong, 69.01f, () => usurper?.Face(UsurperAkhMornSpot));
        At(FruP4Practice.DarklitDragonsong, 69.01f, () => oracle?.Face(OracleAkhMornSpot));
        At(FruP4Practice.DarklitDragonsong, 69.01f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        At(FruP4Practice.DarklitDragonsong, 69.01f, () => oracle?.Cast(ActionId.OracleReposition, animationLock: 1.1f));
        At(FruP4Practice.DarklitDragonsong, 69.66f, () => usurper?.SetPosition(UsurperAkhMornSpot));
        At(FruP4Practice.DarklitDragonsong, 69.66f, () => oracle?.SetPosition(OracleAkhMornSpot));
        At(FruP4Practice.DarklitDragonsong, 69.86f, () => wyrm?.SetPosition(new Placement(UsurperAkhMornSpot, -0.6f)));
        At(FruP4Practice.DarklitDragonsong, 70.11f, () => oracle?.SetRotation(MathF.PI / 4));
        At(FruP4Practice.DarklitDragonsong, 70.26f, () => usurper?.SetRotation(-MathF.PI / 4));
        At(FruP4Practice.DarklitDragonsong, 70.26f, () => BattleTalk(usurper, 0x35, BNpcNameId.UsurperAndOracle));
        At(FruP4Practice.DarklitDragonsong, 70.36f, () => usurper?.Cast(ActionId.AkhMornUsurper, animationLock: 4.1f));
        At(FruP4Practice.DarklitDragonsong, 70.36f, () => usurper?.VoiceLine(VoiceLineId.AkhMorn));
        At(FruP4Practice.DarklitDragonsong, 70.36f, () => oracle?.Cast(ActionId.AkhMornOracle, animationLock: 4.1f));
        for (var hit = 0; hit < 4; hit++)
            At(FruP4Practice.DarklitDragonsong, 75.21f + 1.05f * hit, AkhMorn);
        At(FruP4Practice.DarklitDragonsong, 78.51f, () => usurper?.Cast(ActionId.MornAfahUsurper, animationLock: 6.1f));
        At(FruP4Practice.DarklitDragonsong, 78.51f, () => oracle?.Cast(ActionId.MornAfahOracle, animationLock: 6.1f));
        At(FruP4Practice.DarklitDragonsong, 85.46f, MornAfah);

        // Crystallize Time, Akh Morn, Morn Afah.
        At(FruP4Practice.CrystallizeTime, 88.83f, () => TurnToward(usurper, UsurperCrystallizeSpot));
        At(FruP4Practice.CrystallizeTime, 88.83f, () => TurnToward(oracle, Vector3.Zero));
        At(FruP4Practice.CrystallizeTime, 88.83f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        At(FruP4Practice.CrystallizeTime, 88.83f, () => oracle?.Cast(ActionId.OracleReposition, animationLock: 1.1f));
        At(FruP4Practice.CrystallizeTime, 89.43f, () => MoveFacingTravel(usurper, UsurperCrystallizeSpot));
        At(FruP4Practice.CrystallizeTime, 89.43f, () => MoveFacingTravel(oracle, Vector3.Zero));
        // UNVERIFIED: what retail does with the Great Wyrm from here on.
        At(FruP4Practice.CrystallizeTime, 89.43f, () => wyrm?.Despawn());
        At(FruP4Practice.CrystallizeTime, 89.9f, () => usurper?.SetRotation(0f));
        At(FruP4Practice.CrystallizeTime, 89.9f, () => oracle?.SetRotation(MathF.PI));

        At(FruP4Practice.CrystallizeTime, 89.97f, () => world.Map.SetWeather(WeatherId.TimeStop, 0f));
        At(FruP4Practice.CrystallizeTime, 89.97f, () => world.Map.AddEffect(MapEffect.FreezeFloor, MapEffect.OracleStage));
        At(FruP4Practice.CrystallizeTime, 89.97f, () => OracleBattleTalk(0xE));
        At(FruP4Practice.CrystallizeTime, 89.97f, () => usurper?.SetTarget(Tank(), follow: false));
        At(FruP4Practice.CrystallizeTime, 89.97f, () => oracle?.SetTarget(world.Party.Get(PartyRole.OffTank), follow: false));
        At(FruP4Practice.CrystallizeTime, 90.07f, () => usurper?.Cast(Actions.CrystallizeTimeUsurper));
        At(FruP4Practice.CrystallizeTime, 90.07f, () => oracle?.Cast(Actions.CrystallizeTimeOracle));
        At(FruP4Practice.CrystallizeTime, 95.07f, () => OracleBattleTalk(0xF));
        At(FruP4Practice.CrystallizeTime, DebuffsAt - 0.1f, SpawnHourglasses);
        At(FruP4Practice.CrystallizeTime, DebuffsAt, AssignDebuffs);
        At(FruP4Practice.CrystallizeTime, 100.87f, () => usurper?.AddStatus(StatusId.UsurperReturnWaiting, 28.8f - 11.8f, sourceObject: WaveReturnSource(second: false)));
        At(FruP4Practice.CrystallizeTime, 100.87f, () => usurper?.AddStatus(StatusId.UsurperReturnWaiting, 34.8f - 11.8f, sourceObject: WaveReturnSource(second: true)));
        At(FruP4Practice.CrystallizeTime, 100.87f, () => SetHourglassScenery(MapEffect.RelativityHourglassShow, 0, 1, 2, 3, 4, 5));
        At(FruP4Practice.CrystallizeTime, 101.07f, EdgeOfOblivion);
        At(FruP4Practice.CrystallizeTime, 103.17f, () => usurper?.SetTargetable(false));
        At(FruP4Practice.CrystallizeTime, 103.17f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        At(FruP4Practice.CrystallizeTime, 104.17f, TetherHourglasses);
        At(FruP4Practice.CrystallizeTime, 104.17f, () => oracle?.SetTargetable(false));
        At(FruP4Practice.CrystallizeTime, 104.27f, () => oracle?.Cast(ActionId.Speed, animationLock: 3.1f));
        At(FruP4Practice.CrystallizeTime, DragonsSpawnAt, SpawnDragons);
        At(FruP4Practice.CrystallizeTime, 105.97f, () => SetHourglassScenery(MapEffect.RelativityHourglassFlowing, 0, 1, 2, 3, 4, 5));
        At(FruP4Practice.CrystallizeTime, 108.97f, () => SetHourglassScenery(MapEffect.RelativityHourglassDraining, crystallize.HourglassPair(0)));
        At(FruP4Practice.CrystallizeTime, 109.77f, () => speedTethers.ForEach(t => t.Despawn()));
        At(FruP4Practice.CrystallizeTime, 109.87f, SpeedUpAndSlowDownHourglasses);
        At(FruP4Practice.CrystallizeTime, 110.72f, () => Maelstrom(0));
        At(FruP4Practice.CrystallizeTime, 110.97f, () => SetHourglassScenery(MapEffect.RelativityHourglassDraining, crystallize.HourglassPair(1)));
        At(FruP4Practice.CrystallizeTime, 112.87f, () => SetHourglassScenery(MapEffect.RelativityHourglassDraining, crystallize.HourglassPair(2)));
        At(FruP4Practice.CrystallizeTime, 112.87f, () => oracle?.PlayActionTimeline(TimelineId.OracleHide));
        At(FruP4Practice.CrystallizeTime, 112.97f, () => CastOnHolders(CrystallizeDebuff.BlueWater, Actions.DarkWater));
        At(FruP4Practice.CrystallizeTime, 114.87f, () => usurper?.SetPosition(Vector3.Zero));
        At(FruP4Practice.CrystallizeTime, 114.87f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        At(FruP4Practice.CrystallizeTime, 114.97f, Fireworks);
        At(FruP4Practice.CrystallizeTime, 116.12f, () => Maelstrom(1));
        At(FruP4Practice.CrystallizeTime, 117.07f, () => TurnToward(usurper, crystallize.WaveOrigin(false, 0)));
        At(FruP4Practice.CrystallizeTime, 117.07f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        At(FruP4Practice.CrystallizeTime, 117.77f, () => MoveFacingTravel(usurper, crystallize.WaveOrigin(false, 0)));
        At(FruP4Practice.CrystallizeTime, 117.87f, () => usurper?.AddStatus(StatusId.UsurperReturn, 23f, sourceObject: WaveReturnSource(second: false)));
        At(FruP4Practice.CrystallizeTime, 117.87f, () => CastOnHolders(CrystallizeDebuff.BlueDarkness, Actions.UnholyDarkness));
        At(FruP4Practice.CrystallizeTime, 118.27f, () => usurper?.SetRotation(WaveRotation(second: false)));
        At(FruP4Practice.CrystallizeTime, 118.27f, () => world.PlaceGroundVfx(VfxId.TidalLightOrigin, crystallize.WaveOrigin(false, 0)));
        At(FruP4Practice.CrystallizeTime, 118.37f, () => TidalLight(second: false));
        At(FruP4Practice.CrystallizeTime, 121.2f, () => Maelstrom(2));
        At(FruP4Practice.CrystallizeTime, 123.47f, () => TurnToward(usurper, crystallize.WaveOrigin(true, 0)));
        At(FruP4Practice.CrystallizeTime, 123.47f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        At(FruP4Practice.CrystallizeTime, 123.87f, () => usurper?.AddStatus(StatusId.UsurperReturn, 22f, sourceObject: WaveReturnSource(second: true)));
        At(FruP4Practice.CrystallizeTime, 124.17f, () => MoveFacingTravel(usurper, crystallize.WaveOrigin(true, 0)));
        At(FruP4Practice.CrystallizeTime, 124.67f, () => usurper?.SetRotation(WaveRotation(second: true)));
        At(FruP4Practice.CrystallizeTime, 124.67f, () => world.PlaceGroundVfx(VfxId.TidalLightOrigin, crystallize.WaveOrigin(true, 0)));
        At(FruP4Practice.CrystallizeTime, 124.77f, () => TidalLight(second: true));
        At(FruP4Practice.CrystallizeTime, 131.97f, Quietus);
        At(FruP4Practice.CrystallizeTime, 131.97f, () => oracle?.SetPosition(new Placement(new Vector3(0, 0, 5), 0f)));
        At(FruP4Practice.CrystallizeTime, 132.07f, () => oracle?.PlayActionTimeline(TimelineId.OracleShow));
        At(FruP4Practice.CrystallizeTime, ReturnSavedAt, SaveReturns);
        At(FruP4Practice.CrystallizeTime, 134.17f, () => oracle?.Cast(ActionId.SpiritTakerCast, animationLock: 0.2f));
        At(FruP4Practice.CrystallizeTime, 135.27f, () => TurnToward(usurper, Vector3.Zero));
        At(FruP4Practice.CrystallizeTime, 135.27f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        At(FruP4Practice.CrystallizeTime, 135.97f, () => MoveFacingTravel(usurper, Vector3.Zero));
        At(FruP4Practice.CrystallizeTime, 136.47f, () => usurper?.SetRotation(0f));
        At(FruP4Practice.CrystallizeTime, 136.57f, () => usurper?.Cast(ActionId.HallowedWingsCast, animationLock: 1.4f));
        At(FruP4Practice.CrystallizeTime, 137.57f, CrystallizeSpiritTaker);
        At(FruP4Practice.CrystallizeTime, StunAt, () => world.Party.ActiveMembers().ToList().ForEach(m => m.AddStatus(StatusId.Stun, StunEndsAt - StunAt)));
        At(FruP4Practice.CrystallizeTime, 141.87f, Rewind);
        At(FruP4Practice.CrystallizeTime, 142.67f, () => PositionUsurperForWaves(second: false));
        At(FruP4Practice.CrystallizeTime, 142.77f, () => usurper?.Cast(Actions.HallowedWingsKnockback));
        At(FruP4Practice.CrystallizeTime, 145.37f, () => usurper?.Cast(Actions.HallowedWingsSwap));
        At(FruP4Practice.CrystallizeTime, 145.67f, VanishHungryHeads);
        At(FruP4Practice.CrystallizeTime, 147.04f, () => PositionUsurperForWaves(second: true));
        At(FruP4Practice.CrystallizeTime, 147.24f, () => usurper?.Cast(Actions.HallowedWingsKnockback));
        At(FruP4Practice.CrystallizeTime, 149.77f, PunishHungryHeads);
        At(FruP4Practice.CrystallizeTime, 151.57f, () => world.Map.SetWeather(WeatherId.Oracle, 0f));
        At(FruP4Practice.CrystallizeTime, 151.57f, () => world.Map.AddEffect(MapEffect.ThawFloor, MapEffect.OracleStage));
        At(FruP4Practice.CrystallizeTime, 151.57f, () => SetHourglassScenery(MapEffect.HourglassHide, 0, 1, 2, 3, 4, 5));
        At(FruP4Practice.CrystallizeTime, 151.77f, RemoveHourglasses);
        At(FruP4Practice.CrystallizeTime, 151.77f, () => TurnToward(usurper, new Vector3(-3.55f, 0, 0)));
        At(FruP4Practice.CrystallizeTime, 151.77f, () => TurnToward(oracle, new Vector3(3.53f, 0, 0)));
        At(FruP4Practice.CrystallizeTime, 151.77f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        At(FruP4Practice.CrystallizeTime, 151.77f, () => oracle?.Cast(ActionId.OracleReposition, animationLock: 1.1f));
        At(FruP4Practice.CrystallizeTime, 152.37f, () => MoveFacingTravel(usurper, new Vector3(-3.55f, 0, 0)));
        At(FruP4Practice.CrystallizeTime, 152.37f, () => MoveFacingTravel(oracle, new Vector3(3.53f, 0, 0)));
        At(FruP4Practice.CrystallizeTime, 152.87f, () => oracle?.SetRotation(MathF.PI / 4));
        At(FruP4Practice.CrystallizeTime, 152.97f, () => usurper?.SetRotation(-MathF.PI / 4));
        At(FruP4Practice.CrystallizeTime, 153.07f, () => usurper?.SetTargetable(true));
        At(FruP4Practice.CrystallizeTime, 153.07f, () => oracle?.SetTargetable(true));
        At(FruP4Practice.CrystallizeTime, 153.07f, () => usurper?.Cast(ActionId.AkhMornUsurper, animationLock: 4.1f));
        At(FruP4Practice.CrystallizeTime, 153.07f, () => usurper?.VoiceLine(VoiceLineId.AkhMorn));
        At(FruP4Practice.CrystallizeTime, 153.07f, () => oracle?.Cast(ActionId.AkhMornOracle, animationLock: 4.1f));
        for (var hit = 0; hit < 4; hit++)
            At(FruP4Practice.CrystallizeTime, 157.92f + 1.07f * hit, AkhMorn);
        At(FruP4Practice.CrystallizeTime, 160.22f, EdgeOfOblivion);
        At(FruP4Practice.CrystallizeTime, 161.2f, () => usurper?.Cast(ActionId.MornAfahUsurper, animationLock: 6.1f));
        At(FruP4Practice.CrystallizeTime, 161.2f, () => oracle?.Cast(ActionId.MornAfahOracle, animationLock: 6.1f));
        At(FruP4Practice.CrystallizeTime, 168.07f, MornAfah);
        // The enrage runs its whole bar, and the two go down before it lands.
        At(FruP4Practice.WholePhase, 170.38f, () => usurper?.Cast(ActionId.AbsoluteZeroEnrage));
        At(FruP4Practice.WholePhase, 170.38f, () => oracle?.Cast(ActionId.MemorysEndEnrage));
        At(FruP4Practice.WholePhase, 180.13f, () => usurper?.CancelCast(CastCancelReason.Cancelled));
        At(FruP4Practice.WholePhase, 180.13f, () => oracle?.CancelCast(CastCancelReason.Cancelled));
        At(FruP4Practice.WholePhase, 180.13f, () => usurper?.SetTargetable(false));
        At(FruP4Practice.WholePhase, 180.13f, () => oracle?.SetTargetable(false));
        At(FruP4Practice.WholePhase, 180.22f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        At(FruP4Practice.WholePhase, 180.22f, () => oracle?.PlayActionTimeline(TimelineId.OracleHide));
        At(FruP4Practice.WholePhase, 183.43f, () => usurper?.SetPosition(new Placement(new Vector3(-5.5f, 0, 0), 0f)));
        At(FruP4Practice.WholePhase, 183.43f, () => oracle?.SetPosition(new Placement(new Vector3(5.5f, 0, 0), 0f)));
        At(FruP4Practice.WholePhase, 183.66f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        At(FruP4Practice.WholePhase, 183.66f, () => oracle?.PlayActionTimeline(TimelineId.OracleShow));
        At(FruP4Practice.WholePhase, 185.76f, () => BattleTalk(usurper, 0x36, UsurperBattleTalk));
        At(FruP4Practice.WholePhase, 188.88f, () => usurper?.Cast(ActionId.UsurperFarewell, animationLock: 1.1f));

        world.Events.Advance(Practiced.Start);
    }

    private void At(FruP4Practice mechanic, float time, Action action)
    {
        if (state.Plays(mechanic)) world.Events.Add(time, action);
    }

    // -- The two bosses --

    // TODO: the Fragment's HP bar empties when it's hit; a spawned enemy's HP can't be set.
    private void SpawnActors()
    {
        if (state.Plays(FruP4Practice.Materialization))
        {
            usurper = world.SpawnEnemy(FruP4Actors.Usurper(shown: false, north: state.UsurperNorth));
            gaia = world.SpawnEnemy(FruP4Actors.VisionOfGaia(shown: false));
            ryne = world.SpawnEnemy(FruP4Actors.VisionOfRyne(shown: false));
        }
        else if (state.Plays(FruP4Practice.DarklitDragonsong))
        {
            usurper = world.SpawnEnemy(FruP4Actors.Usurper(shown: true, north: state.UsurperNorth));
            fragment = world.SpawnEnemy(FruP4Actors.Fragment());
            gaia = world.SpawnEnemy(FruP4Actors.VisionOfGaia(shown: true));
            ryne = world.SpawnEnemy(FruP4Actors.VisionOfRyne(shown: true));
        }
        else SpawnActorsAsDarklitDragonsongLeavesThem();
        if (usurper is { } boss) boss.Provoked += TakeEnmity;
    }

    private void SpawnOracle() => oracle = world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.OracleP4,
        NameId: BNpcNameId.Oracle,
        Level: Level,
        EnemyList: EnemyListMode.OnlyWhenVisible,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Placement: new Placement(new Vector3(3.54f, 0, 0), MathF.PI / 4),
        LayoutId: LayoutId.OracleP4,
        Appearance: Appearance.Oracle));

    private void SpawnActorsAsDarklitDragonsongLeavesThem()
    {
        usurper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UsurperP4,
            NameId: BNpcNameId.Usurper,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Placement: new Placement(UsurperAkhMornSpot, -MathF.PI / 4),
            InitialModeAttributeFlags: 0xFC,
            LayoutId: LayoutId.UsurperP4,
            Statuses: [new(TransfigurationStatus, UsurperDragonTransformation)],
            ModelState: 0x4));
        oracle = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OracleP4,
            NameId: BNpcNameId.Oracle,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.OnlyWhenVisible,
            Placement: new Placement(OracleAkhMornSpot, MathF.PI / 4),
            LayoutId: LayoutId.OracleP4,
            Appearance: Appearance.Oracle));
        fragment = world.SpawnEnemy(FruP4Actors.Fragment());
        SpawnVision(BNpcBaseId.VisionOfGaia, BNpcNameId.Gaia, Appearance.VisionOfGaia, new Placement(new Vector3(-0.71f, 0, -16), 1.22f),
            0x4020B, LayoutId.VisionOfGaia, 0x1F);
        SpawnVision(BNpcBaseId.VisionOfRyne, BNpcNameId.Ryne, Appearance.VisionOfRyne, new Placement(new Vector3(0.71f, 0, -16), -0.84f),
            0x4020A, LayoutId.VisionOfRyne, 0x05);
    }

    // Spawned as they stand once shown: retail's DisplayFlags less the hidden-until-shown bit, and
    // the ModelState their show timeline leaves them in.
    private void SpawnVision(uint bnpcBaseId, uint nameId, NpcAppearance appearance, Placement placement, uint displayFlags, uint layoutId,
        byte modelState) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: bnpcBaseId,
        NameId: nameId,
        Level: Level,
        EnemyList: EnemyListMode.Never,
        Placement: placement,
        DisplayFlags: displayFlags,
        LayoutId: layoutId,
        IsHostile: false,
        Appearance: appearance,
        Statuses: [new(StatusId.Levitation, 200)],
        ModelState: modelState));

    private void Appear()
    {
        if (usurper is not { } boss) return;
        boss.SetTargetable(true);
        boss.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }

    private void TakeEnmity(SimCharacter by)
    {
        if (by is not ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } tank) return;
        enmity = tank.Role;
        if (usurper is { Targetable: true } boss) boss.SetTarget(by, follow: false);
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
        usurper?.SetTarget(Tank(), follow: false);
        Chase();
    }

    private void Root()
    {
        free = false;
        usurper?.Follow(null);
    }

    private void Chase()
    {
        if (!free || usurper is null || Tank() is not { } tank) return;
        usurper.Follow(tank, WalkSpeed, ClosesTo);
    }

    private void AutoAttack()
    {
        if (usurper is not { IsActive: true, Dead: false, Targetable: true, IsCasting: false } boss) return;
        if (Tank() is not { } tank) return;
        if (FlatDistance(boss.Position, tank.Position) > boss.HitboxRadius + tank.HitboxRadius + Reach) return;
        boss.Cast(free ? Actions.UsurperDragonAttack : RootedAttack, tank);
    }

    private static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    private void BreakFragmentOnAvoidableHit(ActionResolved resolved)
    {
        if (fragmentBroken || fragment is null || !resolved.NpcHits.Contains(fragment) || FragmentSurvives.Contains(resolved.Action.ActionId)) return;
        fragmentBroken = true;
        world.Fail($"{Natives.Data.ActionName(resolved.Action.ActionId)} hit the Fragment of Fate");
    }

    // -- Darklit Dragonsong --

    // On the Usurper, as retail spawns it.
    private void SpawnGreatWyrm() => wyrm = world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.GreatWyrm,
        NameId: BNpcNameId.GreatWyrm,
        Level: Level,
        EnemyList: EnemyListMode.Never,
        Placement: new Placement(usurper?.Position ?? FruP4Actors.UsurperSpawn(state.UsurperNorth).Position, state.UsurperNorth ? 1.16f : 1.99f)));

    private void BattleTalk(SimEnemy? speaker, uint line, uint nameId)
    {
        if (speaker is not null) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, nameId, speaker.EntityId);
    }

    private void EdgeOfOblivion()
    {
        fragment?.Cast(Actions.EdgeOfOblivion);
        fragment?.CastFromHelper(Actions.EdgeOfOblivionAnimation);
    }

    private void DrachenArmor() => usurper?.CastFromHelper(ActionId.DrachenArmor, animationLock: 2.1f);

    private List<SimCharacter> Waters()
        => darklit.Waters.Select(world.Party.Get).OfType<SimCharacter>().Where(m => m.IsAlive()).ToList();

    private void MarkWaters(uint lockonId) => Waters().ForEach(m => m.AttachLockonVfx(lockonId));

    private void AkhRhai()
    {
        foreach (var member in world.Party.ActiveMembers().ToList())
        {
            var position = member.Position;
            akhRhaiPuddles.Add(position);
            usurper?.CastFromHelper(ActionId.AkhRhaiCast, position, at: new Placement(position, 0f), animationLock: 3.1f);
        }
    }

    private void RepeatAkhRhai()
    {
        foreach (var position in akhRhaiPuddles)
            usurper?.CastFromHelper(Actions.AkhRhai, position, at: new Placement(position, 0f));
    }

    private List<SimTether> Chain(ushort statusId, ushort tetherId, float duration)
    {
        var chain = new List<SimTether>();
        for (var i = 0; i < 4; i++)
        {
            var (from, to) = darklit.ChainLink(i);
            world.Party.Get(from)?.AddStatus(statusId, duration);
            chain.Add(world.Tether(world.Party.Get(from), world.Party.Get(to), tetherId, duration));
        }
        links.AddRange(chain);
        return chain;
    }

    private void BreakChainsOnSnappedLink(TetherEnded ended)
    {
        if (ended.Reason != TetherEndReason.Expired && links.Contains(ended.Tether)) BreakChains();
    }

    // Clearing every link and debuff first keeps Refulgent Fate's own deaths from breaking them again.
    private void BreakChains()
    {
        foreach (var link in links) link.Despawn();
        links.Clear();
        foreach (var member in world.Party.AllMembers())
        {
            member.RemoveStatus(StatusId.RefulgentChain);
            member.RemoveStatus(StatusId.RefulgentFate);
        }
        usurper?.CastFromHelper(Actions.RefulgentFate);
    }

    private static Vector3 Tower(int index) => new(0, 0, index == 0 ? -8f : 8f);

    private void ShowTowers()
    {
        for (var i = 0; i < 2; i++)
        {
            var slot = (byte)(MapEffect.DarklitFirstTower + i);
            world.Map.AddEffect(MapEffect.TowerShow, slot);
            world.Map.AddEffect(MapEffect.TowerBase, (byte)(MapEffect.DarklitFirstTowerBase + i));
            towers.Add(new MapEffectTower(world.Map, slot, Tower(i), TowerRadius, MapEffect.TowerOccupied[..2], MapEffect.DarklitTowerEmpty));
        }
    }

    private void BrightHunger()
    {
        towers.Clear();
        for (var i = 0; i < 2; i++)
        {
            world.Map.AddEffect(MapEffect.TowerHide, (byte)(MapEffect.DarklitFirstTower + i));
            usurper?.CastFromHelper(Actions.BrightHungerDarklit, Tower(i), at: new Placement(Tower(i), 0f));
        }
    }

    // Path of Light's four cones go to whoever stands nearest the center.
    private void PathOfLight()
    {
        foreach (var bait in world.Party.ActiveMembers().OrderBy(m => m.Position.LengthSquared()).Take(4).ToList())
            usurper?.CastFromHelper(Actions.PathOfLight, at: new Placement(Vector3.Zero, 0f).Face(bait.Position));
    }

    // Aimed at a point behind the north-facing Usurper on the wing's side: the sheet's 80y rect runs
    // north from there over that half of the arena.
    private void HallowedWings()
    {
        if (darklit.EastWing) usurper?.Cast(Actions.HallowedWingsRight, new Vector3(20, 0, 40));
        else usurper?.Cast(Actions.HallowedWingsLeft, new Vector3(-20, 0, 40));
    }

    private void DarklitSpiritTaker()
    {
        if (oracle is not { } boss || world.Party.Get(darklit.SpiritTakerTarget) is not { } target || !target.IsAlive()) return;
        boss.Cast(Actions.SpiritTaker, target);
        JumpTowards(target.Position, 0.67f);
    }

    private void JumpTowards(Vector3 position, float delay)
    {
        if (oracle is not { } boss) return;
        var landing = OracleJump.Landing(boss.Position, position);
        world.Events.Add(delay, () => boss.SetPosition(landing));
    }

    private void DarkWater()
    {
        foreach (var holder in Waters())
            oracle?.CastFromHelper(Actions.DarkWater, holder, at: new Placement(holder.Position, 0f));
    }

    private void SomberDance(EnemyAction action, bool farthest)
    {
        if (oracle is not { } boss) return;
        var byDistance = world.Party.ActiveMembers().OrderBy(m => Vector3.DistanceSquared(m.Position, boss.Position)).ToList();
        if (byDistance.Count == 0) return;
        var target = farthest ? byDistance[^1] : byDistance[0];
        boss.Cast(action, target);
        JumpTowards(target.Position, 1.1f);
    }

    private void AkhMorn()
    {
        CastAkhMorn(usurper, Actions.AkhMornUsurperHit, PartyRole.MainTank);
        CastAkhMorn(oracle, Actions.AkhMornOracleHit, PartyRole.OffTank);
    }

    private void CastAkhMorn(SimEnemy? caster, EnemyAction action, PartyRole role)
    {
        if (world.Party.Get(role) is not { } tank || !tank.IsAlive()) return;
        caster?.CastFromHelper(action, tank, at: new Placement(tank.Position, 0f));
    }

    private void MornAfah()
    {
        if (world.Party.Get(PartyRole.MainTank) is { } mainTank && mainTank.IsAlive())
            usurper?.CastFromHelper(Actions.MornAfah, mainTank, at: mainTank.Placement());
    }

    // -- Crystallize Time --

    private void OracleBattleTalk(uint line)
    {
        if (oracle is { } boss) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, BNpcNameId.Oracle, boss.EntityId);
    }

    // Retail's two instances come from two of its helpers; any two distinct sources keep them apart.
    private GameObjectId WaveReturnSource(bool second) => second ? usurper?.GameObjectId ?? default : default;

    // TODO: retail also shows an actor-bound clock (VFX 1001, d1049_stlp_b0k1) over each player
    // until their Return is saved; there's no way to attach a VFX sheet row to an actor.
    private void AssignDebuffs()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            var debuff = crystallize.Debuff(role);
            var cleanseBy = debuff == CrystallizeDebuff.RedIce ? RedIceCleanseBy : CleanseBy;
            member.AddStatus(IsRed(debuff) ? StatusId.Wyrmclaw : StatusId.Wyrmfang, cleanseBy - DebuffsAt);
            var (spell, at) = debuff switch
            {
                CrystallizeDebuff.RedAero => (StatusId.DarkAeroWaiting, 114.97f),
                CrystallizeDebuff.BlueEruption => (StatusId.DarkEruptionWaiting, 114.97f),
                CrystallizeDebuff.BlueWater => (StatusId.DarkWaterWaiting, 112.97f),
                CrystallizeDebuff.BlueDarkness => (StatusId.UnholyDarknessWaiting, 117.87f),
                _ => (StatusId.DarkBlizzardWaiting, 114.97f),
            };
            member.AddStatus(spell, at - DebuffsAt);
            member.AddStatus(StatusId.CrystallizeReturnWaiting, ReturnSavedAt - DebuffsAt);
            member.AddStatus(StatusId.RelativityClock, 37f);
        }
        foreach (var role in crystallize.Quietus)
            world.Party.Get(role)?.AddStatus(StatusId.QuietusWaiting, 131.97f - DebuffsAt);
    }

    // The hourglass itself is scenery in its MapEffect slot; the BNpc only casts and holds tethers.
    private void SpawnHourglasses()
    {
        for (var i = 0; i < hourglasses.Length; i++)
            hourglasses[i] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.SorrowsHourglassP4,
                NameId: BNpcNameId.SorrowsHourglass,
                Level: Level,
                Placement: new Placement(Hourglass(i), MathF.Atan2(-Hourglass(i).X, -Hourglass(i).Z)),
                LayoutId: LayoutId.CrystallizeHourglass));
    }

    private void SetHourglassScenery(uint state, params int[] indexes)
    {
        foreach (var i in indexes) world.Map.AddEffect(state, (byte)(MapEffect.CrystallizeFirstHourglass + i));
    }

    private void TetherHourglasses()
    {
        foreach (var i in crystallize.HourglassPair(0)) speedTethers.Add(world.Tether(hourglasses[i], oracle, TetherId.Quicken));
        foreach (var i in crystallize.HourglassPair(2)) speedTethers.Add(world.Tether(hourglasses[i], oracle, TetherId.Slow));
    }

    private void SpeedUpAndSlowDownHourglasses()
    {
        foreach (var i in crystallize.HourglassPair(0)) oracle?.CastFromHelper(Actions.Quicken, hourglasses[i]);
        foreach (var i in crystallize.HourglassPair(2)) oracle?.CastFromHelper(Actions.Slow, hourglasses[i]);
    }

    private void Maelstrom(int wave)
    {
        SetHourglassScenery(MapEffect.RelativityHourglassEmptying, crystallize.HourglassPair(wave));
        foreach (var i in crystallize.HourglassPair(wave)) hourglasses[i]?.Cast(Actions.Maelstrom);
    }

    private void RemoveHourglasses()
    {
        foreach (var hourglass in hourglasses) hourglass?.Despawn();
    }

    private void CastOnHolders(CrystallizeDebuff debuff, EnemyAction action)
    {
        foreach (var role in crystallize.Holders(debuff))
            if (world.Party.Get(role) is { } holder && holder.IsAlive())
                oracle?.CastFromHelper(action, holder);
    }

    private void Fireworks()
    {
        CastOnHolders(CrystallizeDebuff.RedAero, Actions.DarkAero);
        CastOnHolders(CrystallizeDebuff.BlueEruption, Actions.DarkEruption);
        CastOnHolders(CrystallizeDebuff.RedIce, Actions.DarkBlizzard);
        CastOnHolders(CrystallizeDebuff.BlueIce, Actions.DarkBlizzard);
    }

    // Retail kills its holder alone, with no action.
    private static void KillUncleansed(StatusLost lost)
    {
        if (lost is { StatusId: StatusId.Wyrmclaw or StatusId.Wyrmfang, Reason: StatusLossReason.Expired })
            lost.Holder.DieOfStatus(lost.StatusId, "not cleansed");
    }

    private void PositionUsurperForWaves(bool second)
        => usurper?.SetPosition(new Placement(crystallize.WaveOrigin(second, 0), WaveRotation(second)));

    private float WaveRotation(bool second)
    {
        var direction = crystallize.WaveDirection(second);
        return MathF.Atan2(direction.X, direction.Z);
    }

    // Retail turns a boss to where it goes in one packet, moves it there facing that way, then turns
    // it on the spot.
    private static void TurnToward(SimEnemy? boss, Vector3 point)
    {
        if (boss is null) return;
        var travel = point - boss.Position;
        boss.SetRotation(MathF.Atan2(travel.X, travel.Z));
    }

    private static void MoveFacingTravel(SimEnemy? boss, Vector3 to)
    {
        if (boss is null) return;
        var travel = to - boss.Position;
        boss.SetPosition(new Placement(to, MathF.Atan2(travel.X, travel.Z)));
    }

    // Four strips 10y deep, 2s apart.
    private void TidalLight(bool second)
    {
        usurper?.Cast(ActionId.TidalLightCast, animationLock: 2.1f);
        var direction = crystallize.WaveDirection(second);
        for (var step = 0; step < 4; step++)
        {
            var strip = new Placement(crystallize.WaveOrigin(second, step), MathF.Atan2(direction.X, direction.Z));
            if (step == 0) usurper?.CastFromHelper(Actions.TidalLightFirst, at: strip);
            else world.Events.Add(1.1f + 2f * step, () => usurper?.CastFromHelper(Actions.TidalLightRest, at: strip));
        }
    }

    private void Quietus()
    {
        foreach (var role in crystallize.Quietus)
            if (world.Party.Get(role) is { } carrier)
                oracle?.CastFromHelper(Actions.Quietus, at: carrier.Placement());
    }

    private void SaveReturns()
    {
        foreach (var member in world.Party.ActiveMembers().ToList())
        {
            if (member is not ISimPartyMember slot) continue;
            returns[slot.Role] = member.Position;
            member.AddStatus(StatusId.Return, StunAt - ReturnSavedAt);
            world.PlaceGroundVfx(VfxId.ReturnMarker, member.Position);
        }
    }

    private void CrystallizeSpiritTaker()
    {
        if (oracle is not { } boss || world.Party.Get(crystallize.SpiritTakerTarget) is not { } target || !target.IsAlive()) return;
        TurnToward(boss, target.Position);
        boss.Cast(Actions.SpiritTaker, target);
        var landing = OracleJump.Landing(boss.Position, target.Position);
        world.Events.Add(0.7f, () => boss.SetPosition(landing));
    }

    private void Rewind()
    {
        foreach (var (role, position) in returns)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                member.CarryTo(position, TimelineId.Rewind);
    }

    private void SpawnDragons()
    {
        for (var side = 0; side < 2; side++)
        {
            var west = side == 0;
            dragons[side] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.DrachenWanderer,
                NameId: BNpcNameId.DrachenWanderer,
                Level: Level,
                Placement: new Placement(new Vector3(west ? -2 : 2, 0, -13), west ? -MathF.PI / 2 : MathF.PI / 2),
                LayoutId: LayoutId.DrachenWanderer,
                ModelScale: DragonSpawnScale));
        }
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        BreakFragmentOnAvoidableHit(resolved);
        // UNVERIFIED: no pull leaves a Darklit tower unsoaked; Light Rampant's punishment.
        Towers.ResolveTower(world, resolved, ActionId.BrightHunger, Actions.InescapableIllumination, minSoakers: 2);
    }
    public void OnTetherEnded(TetherEnded ended) => BreakChainsOnSnappedLink(ended);
    public void OnStatusAdded(StatusAdded added) => Lightsteeped.ExplodeFifthStack(world, added);
    public void OnStatusLost(StatusLost lost) => KillUncleansed(lost);

    public void Tick(float delta, float elapsed)
    {
        var now = world.Events.Elapsed;
        foreach (var tower in towers) tower.Tick(world.Party);
        if (state.Plays(FruP4Practice.CrystallizeTime))
        {
            if (now >= DragonsMoveAt)
                for (var side = 0; side < 2; side++) TickDragon(side, now);
            TickPuddles(now);
        }
        ai?.Tick(state, world, delta);
    }


    // A head flies its half circle, catching the first player it touches without stopping, and
    // vanishes after its second catch. Whoever it just caught has to step out of it before it can
    // catch again. A head that reaches the south still hungry catches no one more.
    private void TickDragon(int side, float elapsed)
    {
        if (dragons[side] is not { } head || dragonCatches[side] >= 2 || elapsed >= DragonsReachSouthAt) return;
        var position = head.Position;
        head.MoveTo(DragonPosition(side, elapsed + 0.5f), DragonSpeed);
        var contact = dragonCatches[side] == 0 ? DragonInitialContactRadius : DragonContactRadius;
        if (lastCatcher[side] is { } previous
            && (world.Party.Get(previous) is not { } catcher || !catcher.IsAlive() || Vector3.Distance(catcher.Position, position) > DragonInitialContactRadius))
            lastCatcher[side] = null;
        if (elapsed < dragonReadyAt[side]) return;
        var target = world.Party.ActiveMembers()
            .Where(m => m is ISimPartyMember slot && slot.Role != lastCatcher[side])
            .Where(m => Vector3.Distance(m.Position, position) <= contact)
            .MinBy(m => Vector3.DistanceSquared(m.Position, position));
        if (target is not ISimPartyMember caught) return;
        lastCatcher[side] = caught.Role;
        dragonReadyAt[side] = elapsed + DragonHitCooldown;
        head.CastFromHelper(Actions.LongingOfTheLost, target, at: new Placement(position, head.Rotation));
        var puddleIndex = PuddleArg2Base + (uint)(dragonCatches[side] * 2 + (side == 0 ? 1 : 0));
        world.Events.Add(PuddleDelay, () => DropPuddle(caught.Role, position, elapsed + PuddleDelay, puddleIndex));
        if (dragonCatches[side] == 0) head.Activate(DragonShrunkState);
        if (++dragonCatches[side] < 2) return;
        head.Cast(ActionId.DrachenWandererDisappear, animationLock: 4.1f);
        world.Events.Add(4.2f, head.Despawn);
    }

    private bool IsHungry(int side) => dragons[side] is not null && dragonCatches[side] < 2;

    // UNVERIFIED: where a hungry head goes after the south; retail shows it only as it vanishes, back
    // in the north.
    private void VanishHungryHeads()
    {
        for (var side = 0; side < 2; side++)
            if (IsHungry(side) && dragons[side] is { } head)
            {
                head.Cast(ActionId.DrachenWandererDisappear, animationLock: 4.1f);
                world.Events.Add(4.2f, head.Despawn);
            }
    }

    private void PunishHungryHeads()
    {
        var hungry = IsHungry(0) ? dragons[0] : IsHungry(1) ? dragons[1] : null;
        hungry?.CastFromHelper(Actions.JoylessDragonsong, at: new Placement(Vector3.Zero, 0f));
    }

    private void DropPuddle(PartyRole catcher, Vector3 position, float elapsed, uint arg2Index)
    {
        var visual = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.DragonPuddle,
            Placement = new Placement(position, 0f),
            EventId = DirectorEventId,
            TargetableStatus = 5,
            Arg2 = arg2Index << 16 | 3,
        });
        puddles[catcher] = (elapsed, visual);
        crystallize.AddDragonPuddle(catcher, position);
    }

    // A puddle cleanses Wyrmfang off the first player to step in it, but never its own catcher's;
    // stepped in without Wyrmfang, it's simply spent.
    private void TickPuddles(float elapsed)
    {
        foreach (var (catcher, puddle) in puddles.ToList())
        {
            if (elapsed - puddle.DroppedAt >= PuddleLifetime)
            {
                RemovePuddle(catcher, puddle.Visual);
                continue;
            }
            if (elapsed - puddle.DroppedAt < PuddleGrace) continue;
            var position = crystallize.DragonPuddles[catcher];
            var stepper = world.Party.ActiveMembers()
                .FirstOrDefault(m => m is ISimPartyMember slot && slot.Role != catcher && Vector3.Distance(m.Position, position) <= PuddleRadius);
            if (stepper is null) continue;
            stepper.RemoveStatus(StatusId.Wyrmfang);
            puddle.Visual?.DirectorEObjMod(7);
            world.Events.Add(PuddleFadeOut, () => puddle.Visual?.Despawn());
            puddles.Remove(catcher);
            crystallize.RemoveDragonPuddle(catcher);
        }
    }

    private void RemovePuddle(PartyRole catcher, SimEventObject? visual)
    {
        visual?.Despawn();
        puddles.Remove(catcher);
        crystallize.RemoveDragonPuddle(catcher);
    }

    private sealed record Replay(FruP4UsurperAndOracleState State, IScenarioAi<FruP4UsurperAndOracleState> Ai, SimWorld World);

    // Darklit Dragonsong's rolls go out once the strat has picked who baits Somber Dance.
    public MpMessage? BuildReplayStateMessage()
    {
        if (LastState is not { } s) return null;
        FruP4DarklitDragonsongRolls? darklitRolls = null;
        if (s.DarklitDragonsong is { } d)
        {
            if (d.SomberTank is not { } somberTank) return null;
            darklitRolls = new(d.LineupOrder.ToArray(), d.TetherWaterIndex, d.FreeWaterIndex, d.EastWing, somberTank, d.LightPartyAkhMorn);
        }
        return new FruP4UsurperAndOracleAiReplayStateMessage((int)s.Practice, darklitRolls,
            s.CrystallizeTime is { } c ? new(Enum.GetValues<PartyRole>().Select(c.Debuff).ToArray(), c.SlowNorthwest, c.Corner, c.LightPartyAkhMorn) : null, s.UsurperNorth);
    }

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not FruP4UsurperAndOracleAiReplayStateMessage msg || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        if (!Enum.IsDefined((FruP4Practice)msg.Practice)) return null;
        var darklitRolls = msg.DarklitDragonsong is { } d
            ? DarklitDragonsongRolls.FromNetworkReplay(d.LineupOrder, d.TetherWaterIndex, d.FreeWaterIndex, d.EastWing, d.SomberTank, d.LightPartyAkhMorn, msg.UsurperNorth) : null;
        var crystallizeRolls = msg.CrystallizeTime is { } c ? CrystallizeTimeRolls.FromNetworkReplay(c.Debuffs, c.SlowNorthwest, c.Corner, c.LightPartyAkhMorn) : null;
        var shadowState = new FruP4UsurperAndOracleState((FruP4Practice)msg.Practice, msg.UsurperNorth, darklitRolls, crystallizeRolls);
        if (shadowState.Plays(FruP4Practice.DarklitDragonsong) != darklitRolls is not null
            || shadowState.Plays(FruP4Practice.CrystallizeTime) != crystallizeRolls is not null) return null;
        var replayAi = (IScenarioAi<FruP4UsurperAndOracleState>)AiStrats[aiIndex];
        replayAi.Run(shadowState, replayWorld);
        return new Replay(shadowState, replayAi, replayWorld);
    }

    public MpMessage? BuildMidRunUpdateMessage()
    {
        if (LastState?.CrystallizeTime is not { } s) return null;
        var current = s.DragonPuddles.OrderBy(p => p.Key).Select(p => new DragonPuddleState(p.Key, p.Value.X, p.Value.Y, p.Value.Z)).ToList();
        if (current.SequenceEqual(sentPuddles)) return null;
        sentPuddles = current;
        return new FruP4CrystallizeTimeDragonPuddlesUpdateMessage(current);
    }

    public void ApplyMidRunUpdate(object shadowState, MpMessage message)
    {
        if (shadowState is not Replay { State.CrystallizeTime: { } shadow } || message is not FruP4CrystallizeTimeDragonPuddlesUpdateMessage update) return;
        var dropped = new Dictionary<PartyRole, Vector3>();
        foreach (var puddle in NetGuard.Cap(update.Puddles, 8))
            if (Enum.IsDefined(puddle.Catcher) && NetGuard.TryPosition(puddle.X, puddle.Y, puddle.Z, out var position))
                dropped[puddle.Catcher] = position;
        foreach (var catcher in shadow.DragonPuddles.Keys.Where(c => !dropped.ContainsKey(c)).ToList()) shadow.RemoveDragonPuddle(catcher);
        foreach (var (catcher, position) in dropped) shadow.AddDragonPuddle(catcher, position);
    }

    // The strat reacts every frame to what it sees, which the scenario's own Tick drives on the host.
    public void TickReplay(object shadowState, float deltaSeconds)
    {
        if (shadowState is Replay replay) replay.Ai.Tick(replay.State, replay.World, deltaSeconds);
    }
}
