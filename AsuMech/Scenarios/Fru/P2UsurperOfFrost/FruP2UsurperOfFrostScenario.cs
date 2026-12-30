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
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState.DiamondDustRolls;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState.MirrorMirrorRolls;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState.LightRampantRolls;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState.IceVeilRolls;
using Actions = AsuMech.Scenarios.Fru.FruActions;

namespace AsuMech.Scenarios.Fru.P2UsurperOfFrost;

// The Usurper of Frost from her spawn to the Ice Veil's fall, on one clock that starts as she
// spawns while Fatebreaker falls. A practice plays one mechanic alone from where the phase has it.
public sealed class FruP2UsurperOfFrostScenario : ISectionedScenario, IMultiplayerReplayable
{
    public string Name => "Usurper of Frost";
    public IPhase Phase => FruZone.P2;
    public bool SupportsMultiplayer => true;
    // The strat reads each player's Lightsteeped stacks.
    public bool MirrorsHostStatuses => true;

    public IReadOnlyList<IScenarioAi> AiStrats { get; } =
        [FruP2UsurperOfFrostAi.Na(), FruP2UsurperOfFrostAi.JpMana(), FruP2UsurperOfFrostAi.EuLpdu(), FruP2UsurperOfFrostAi.Kr()];

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => Plays(P2Practice.LightRampant);
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => Plays(P2Practice.LightRampant) ? settingsWindow.Overrides.Validate().Problems : [];

    public IReadOnlyList<ScenarioSection> Sections { get; } = FruP2UsurperOfFrostPractice.All.Select(e => new ScenarioSection(e.Label, e.Covers)).ToList();

    public int SelectedSection
    {
        get => (int)settingsWindow.Overrides.Practice;
        set => settingsWindow.Overrides.Practice = (P2Practice)value;
    }

    public float BgmSecondsAtStart => Practiced.Start + (world is { Continued: true } ? ContinuedFrom : 0f);

    private readonly FruP2UsurperOfFrostSettingsWindow settingsWindow = new();
    private P2PracticeEntry Practiced => FruP2UsurperOfFrostPractice.Of(settingsWindow.Overrides.Practice);
    private bool Plays(P2Practice mechanic) => Practiced.Practice == P2Practice.WholePhase || Practiced.Practice == mechanic;

    // Her reach past touching hitboxes.
    private const float Reach = 2f;
    // She stops a little inside it, so a swing is not lost to where her last step ends.
    private const float ClosesTo = Reach - 0.25f;
    private const float WalkSpeed = 9f;
    // Fatebreaker falls 1.9s into this phase's clock, and a run carried on from P1 starts 3s after that.
    private const float ContinuedFrom = 4.94f;
    // An actor told to show before its model is drawn stays hidden.
    private const float DrawnAfter = 0.5f;

    // She swings every 3.03s while targetable with no cast bar up.
    private const int IceVeilAuraLook = 0xAB;
    private const ushort GaiaDrawsOnTheCrystalsTimeline = 0x1DE6;
    // The snowstorm and the ice that grows over her are effects of this animation, 20s long. UNVERIFIED that retail sends this row.
    private const ushort UsurperEncasedTimeline = 0xCA6;
    private const ushort UsurperBoundTimeline = 0xCA7;

    private static readonly float[] AutoAttacks =
    [
        22.55f, 25.57f, 78.31f, 86.37f, 89.39f, 95.45f, 98.48f, 107.51f, 110.53f, 113.56f, 116.58f, 124.63f, 127.70f, 132.72f, 135.72f, 164.94f, 172.91f, 175.95f,
    ];

    // Retail arms a puddle between 1.23s and 2s after it shows.
    private const float PuddleArmsAfterShowing = 1.5f;
    private const float HolyPuddleLastsAfterShowing = 14.1f;
    private const float NeedlesAfterStone = 2.03f;
    private const int ProteanBaits = 4;
    private const float PuddleShowsAfterHammer = 0.95f;
    private const float HammerPuddleFadesAfterShowing = 9.7f;
    private const float HammerPuddleLastsAfterShowing = 12.85f;
    private const float ChainsAt = 133.59f;
    // Curse chains stretched shorter than this snap. UNVERIFIED: retail's limit lies between 23 and 25.7.
    private const float CurseMinLength = 25f;
    private const float RayTetherSeconds = 5.16f;
    private const float PuddleShowsAfterRay = 0.53f;
    // UNVERIFIED: when it starts to hurt, and that it bleeds like P2's light puddles.
    private const float RayPuddleArmsAfterShowing = 1.5f;
    private const float RayPuddleFadesAfterShowing = 8.85f;
    private const float RayPuddleLastsAfterShowing = 12.07f;

    private static readonly Vector3 UsurperOpeningSpot = new(0, 0, 5);
    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];

    // Where Diamond Dust leaves the helpers, which cast from there until something moves them.
    private static readonly Placement[] HelperRests =
    [
        new(new(14.14f, 0, 14.14f), -2.79f), new(new(14.14f, 0, 14.14f), -2.07f),
        new(new(14.14f, 0, 14.14f), 2.83f), new(new(14.14f, 0, 14.14f), -1.06f),
        new(new(-14.14f, 0, 14.14f), 1.57f), new(new(-14.14f, 0, 14.14f), -3.10f),
        new(new(-14.14f, 0, 14.14f), 3.09f), new(new(-14.14f, 0, 14.14f), 2.19f),
    ];
    // The tower each of the first six helpers takes for Bright Hunger.
    private static readonly int[] HelperTowers = [0, 3, 1, 5, 2, 4];
    // Each tower's MapEffect slot, counted clockwise from the north one.
    private static readonly byte[] TowerSlotOffsets = [5, 3, 1, 4, 0, 2];
    private const int HammerHelper = 6;

    private SimWorld world = null!;
    private FruP2UsurperOfFrostState state = null!;
    private DiamondDustRolls diamondDust = null!;
    private MirrorMirrorRolls mirrorMirror = null!;
    private LightRampantRolls lightRampant = null!;
    private IceVeilRolls? iceVeil;
    // Polled by the multiplayer host; null until Run has rolled it.
    public FruP2UsurperOfFrostState? LastState { get; private set; }
    private SimEnemy? usurper, mirror, gaia, veil;
    private readonly SimEnemy?[] redMirrors = new SimEnemy?[2];
    private readonly SimEnemy?[] lights = new SimEnemy?[4];
    private readonly SimEnemy?[] darks = new SimEnemy?[4];
    private readonly Dictionary<SimEnemy, SimTether> veilTethers = [];
    private readonly List<SimTether> channels = [];
    private readonly SimCharacter?[] rayTargets = new SimCharacter?[4];
    private readonly FruPuddles rayPuddles = new(EObjId.HiemalRayPuddle, 4f);
    private PartyRole enmity;
    private bool free, onlyToAPerson;
    private readonly FruPuddles holyPuddles = new(EObjId.HolyPuddle, 6f);
    private readonly FruPuddles hammerPuddles = new(EObjId.HolyPuddle, 6f);
    private readonly List<SimEnemy?>[] orbs = [[], []];
    private readonly List<SimTether> links = [];
    private readonly List<PartyRole> loop = [];
    private readonly List<MapEffectTower> towers = [];
    private MapEffectTower? centerTower;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        var strat = selectedAi is { } idx && idx < AiStrats.Count ? (FruP2UsurperOfFrostAi)AiStrats[idx] : null;
        state = new FruP2UsurperOfFrostState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides, strat?.LightRampantChainRing);
        LastState = state;
        diamondDust = state.DiamondDust!;
        mirrorMirror = state.MirrorMirror!;
        lightRampant = state.LightRampant!;
        iceVeil = state.IceVeil;
        usurper = mirror = gaia = veil = null;
        Array.Clear(lights);
        Array.Clear(darks);
        veilTethers.Clear();
        channels.Clear();
        Array.Clear(rayTargets);
        rayPuddles.Clear();
        enmity = PartyRole.MainTank;
        free = onlyToAPerson = false;
        holyPuddles.Clear();
        hammerPuddles.Clear();
        foreach (var wave in orbs) wave.Clear();
        links.Clear();
        loop.Clear();
        towers.Clear();
        centerTower = null;
        strat?.Run(state, world);

        var appearsAt = world.Continued ? ContinuedFrom + DrawnAfter : TargetableAt;

        // Between these she closes on whoever holds her. From her dash for Mirror Image to her walk
        // to the Mirror, Mirror kick, and from her dash for Light Rampant on, she keeps her spot.
        At(appearsAt + 0.1f, () => Release(onlyToAPerson: false));
        At(24.6f, Root);
        At(95.47f, WalkToTheKick);
        At(97f, () => Release(onlyToAPerson: true));
        At(108f, () => Release(onlyToAPerson: false));
        At(126.5f, Root);
        foreach (var swing in AutoAttacks) At(swing, AutoAttack);

        // Quadruple Slap.
        At(0f, SpawnUsurperUnseen);
        At(appearsAt, () => world.Map.DirectorUpdate(0x80000027U, 0x3, 0x2U, UsurperBattleTalk, usurper?.EntityId ?? 0));
        At(appearsAt, Appear);
        At(FirstSlapAt, () => usurper?.SetModeAttributeFlags(0xF3));
        At(FirstSlapAt, () => Slap(Actions.QuadrupleSlap, marked: true));
        At(16.2f, () => usurper?.SetModelState(5));
        At(SecondSlapAt, () => Slap(Actions.QuadrupleSlapSecond, marked: false));
        At(20.3f, () => usurper?.SetModelState(0));
        At(22.55f, () => usurper?.SetModeAttributeFlags(0xF0));
        At(22.55f, () => usurper?.SetModelState(4));

        // Diamond Dust.
        At(23.98f, SpawnForDiamondDust);
        At(24.58f, () => usurper?.SetModelState(4));
        At(24.66f, () => DashStart(usurper, UsurperOpeningSpot));
        At(25.33f, () => DashArrive(usurper, UsurperOpeningSpot));
        At(25.65f, () => usurper?.TurnTo(MathF.PI));
        At(25.98f, () => usurper?.Cast(ActionId.MirrorImage, animationLock: 2.1f));
        At(31.03f, () => world.Map.AddEffect(MapEffect.DiamondDustStart, MapEffect.DiamondDust));
        At(31.08f, () => usurper?.VoiceLine(VoiceLineId.DiamondDust));
        At(31.08f, () => usurper?.Cast(Actions.DiamondDust));
        At(32.31f, ShowMirror);
        At(35.13f, () => world.Map.AddEffect(MapEffect.DiamondDustEnd, MapEffect.DiamondDust));
        At(38.63f, () => DropIcicles(0));
        At(38.65f, () => { if (!diamondDust.Axe) MirrorScytheKick(); });
        At(38.76f, () => mirror?.TurnTo(MathF.PI));
        At(38.93f, () => { if (diamondDust.Axe) MirrorAxeKick(); });
        At(39.11f, () => usurper?.SetTargetable(false));
        At(39.11f, MarkFrigidStones);
        At(39.2f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        At(39.91f, () => mirror?.SetModeAttributeFlags(0xF9));
        At(42.68f, () => DropIcicles(1));
        At(45.68f, HouseOfLightFromTheCentre);
        At(46.31f, () => mirror?.SetModeAttributeFlags(0xFC));
        At(46.68f, () => DropIcicles(2));
        At(47.28f, FrigidStones);
        At(48.46f, () => DashStart(mirror, diamondDust.MirrorPosition));
        At(49.13f, () => DashArrive(mirror, diamondDust.MirrorPosition));
        At(49.31f, () => usurper?.SetPosition(new Placement(Vector3.Zero, 0f)));
        At(49.44f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        At(49.58f, () => mirror?.Face(Vector3.Zero));
        At(49.78f, () => mirror?.Cast(ActionId.SinboundHolyCast, animationLock: 3.1f));
        At(51.58f, () => usurper?.Cast(Actions.HeavenlyStrike));
        At(54.63f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        for (var wave = 0; wave < HolyWaves; wave++)
        {
            var w = wave;
            var showsAt = HolyAt(w) + PuddleShowsAfterHoly;
            At(HolyAt(w) - FruPuddles.SnapshotBeforeHit, SnapshotHolyTargets);
            At(HolyAt(w), () => SinboundHoly(w));
            At(showsAt, () => holyPuddles.Show(world, w));
            At(PuddleFadesAt(w), () => holyPuddles.Fade(w));
            At(showsAt + HolyPuddleLastsAfterShowing, () => holyPuddles.Remove(w));
        }
        At(56.73f, () => usurper?.SetPosition(new Placement(diamondDust.GazePosition, 0f).Face(Vector3.Zero)));
        At(56.85f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        At(58.88f, TurnUsurperToLightAndMirrorToIce);
        At(64.03f, () => usurper?.CastFromHelper(Actions.ShiningArmor));
        At(64.03f, () => mirror?.CastFromHelper(ActionId.FrostArmor, animationLock: 2.1f));
        At(IceStart, () => mirror?.SetModeAttributeFlags(0xF0));
        At(IceStart, FreezeTheFloor);
        At(66.88f, () => mirror?.SetModeAttributeFlags(0xF3));
        At(66.98f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        At(66.98f, () => mirror?.VoiceLine(diamondDust.Stillness ? VoiceLineId.TwinStillness : VoiceLineId.TwinSilence));
        At(66.98f, () => mirror?.Cast(diamondDust.Stillness ? Actions.TwinStillnessFirst : Actions.TwinSilenceFirst));
        At(71.26f, () => mirror?.SetModelState(5));
        At(72.55f, () => mirror?.SetModeAttributeFlags(0xF0));
        At(72.63f, () => mirror?.Cast(diamondDust.Stillness ? Actions.TwinStillnessSecond : Actions.TwinSilenceSecond));
        At(73.52f, () => mirror?.SetModelState(0));
        At(75.6f, () => mirror?.SetVisibleInEnemyList(false));
        At(75.72f, () => mirror?.PlayActionTimeline(TimelineId.MirrorHide));
        At(76.15f, () => world.Map.AddEffect(MapEffect.ThawFloor, MapEffect.P2Platform));
        At(76.15f, () => usurper?.SetPosition(new Placement(Vector3.Zero, MathF.PI)));
        At(76.15f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        At(76.15f, () => usurper?.SetTargetable(true));

        // Mirror, Mirror.
        At(76.17f, SpawnForMirrorMirror);
        At(76.67f, () => mirror?.Despawn());
        At(76.77f, TurnToLight);
        At(78.4f, MarkRayTarget);
        At(78.4f, () => usurper?.Cast(ActionId.HallowedRayCast, animationLock: 1.1f));
        At(83.92f, HallowedRay);
        At(90.02f, () => usurper?.Cast(ActionId.MirrorMirror, animationLock: 2.1f));
        At(95f, ShowMirrors);
        At(101.19f, () => usurper?.VoiceLine(VoiceLineId.ScytheKick));
        At(101.19f, () => usurper?.Cast(Actions.ScytheKick));
        At(102.22f, () => usurper?.SetModeAttributeFlags(0xF9));
        At(107.17f, RedMirrorsKick);
        At(107.22f, () => usurper?.CastFromHelper(Actions.ReflectedScytheKick, at: new Placement(mirrorMirror.Blue, 0f)));
        At(107.93f, () => HouseOfLightFrom(mirrorMirror.Blue));
        At(107.93f, () => HouseOfLightFrom(usurper?.Position ?? mirrorMirror.BossSpot));
        At(108.55f, () => usurper?.SetModeAttributeFlags(0xFC));
        At(109.24f, () => world.Map.AddEffect(MapEffect.MirrorHide, MirrorSlot(mirrorMirror.BlueOctant)));
        At(117.90f, () => { foreach (var red in mirrorMirror.RedOctants) HouseOfLightFrom(Mirror(red)); });
        At(118.22f, () => usurper?.Cast(mirrorMirror.Pairs ? ActionId.BanishPairsCast : ActionId.BanishSpreadCast, animationLock: 3.1f));
        At(118.22f, () => usurper?.VoiceLine(VoiceLineId.Banish));
        At(119.27f, () => { foreach (var red in mirrorMirror.RedOctants) world.Map.AddEffect(MapEffect.MirrorHide, MirrorSlot(red)); });
        At(119.27f, DespawnRedMirrors);
        At(123.44f, BanishFromHer);

        // Light Rampant.
        At(124.84f, SpawnForLightRampant);
        At(125.44f, TurnToLight);
        At(126.57f, () => usurper?.Cast(ActionId.Unnamed, Vector3.Zero, animationLock: 1.1f));
        At(127.63f, () => usurper?.SetPosition(new Placement(Vector3.Zero, MathF.PI)));
        At(CastAt, () => usurper?.Cast(Actions.LightRampant));
        At(CastAt, () => usurper?.VoiceLine(VoiceLineId.LightRampant));
        At(ChainsAt, LoopTheChainedFromWhereTheyStand);
        At(ChainsAt, AssignDebuffs);
        At(ChainsAt, () => Chain(StatusId.ChainsOfEverlastingLight, TetherId.ChainsOfEverlastingLight, CursesAt - ChainsAt));
        At(135.84f, () => usurper?.SetTargetable(false));
        At(135.84f, ShowTowers);
        At(135.94f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        for (var wave = 0; wave < HammerWaves; wave++)
        {
            var w = wave;
            var showsAt = HammerAt(w) + PuddleShowsAfterHammer;
            At(HammerAt(w) - FruPuddles.SnapshotBeforeHit, SnapshotHammerTargets);
            At(HammerAt(w), () => LuminousHammer(w));
            At(showsAt, () => hammerPuddles.Show(world, w));
            At(showsAt + HammerPuddleFadesAfterShowing, () => hammerPuddles.Fade(w));
            At(showsAt + HammerPuddleLastsAfterShowing, () => hammerPuddles.Remove(w));
        }
        At(CursesAt, () => Chain(StatusId.CurseOfEverlastingLight, TetherId.CurseOfEverlastingLight, CursesEndAt - CursesAt)
            .ForEach(curse => curse.BreaksWhen(t => t.StretchLt(CurseMinLength))));
        At(TowerAt, BrightHunger);
        At(144.44f, () => SpawnOrbs(first: true));
        At(147.27f, () => SpawnOrbs(first: false));
        At(147.27f, () => Burst(first: true));
        At(PowerfulLightAt, PowerfulLight);
        At(150.24f, () => Burst(first: false));
        At(150.54f, ShowCenterTower);
        At(154.42f, () => RemoveOrbs(first: true));
        At(154.77f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        At(156.84f, () => usurper?.Cast(lightRampant.Pairs ? ActionId.BanishPairsCast : ActionId.BanishSpreadCast, animationLock: 3.1f));
        At(156.84f, () => usurper?.VoiceLine(VoiceLineId.Banish));
        At(157.6f, () => RemoveOrbs(first: false));
        At(158.64f, CenterTower);
        At(161.94f, BanishFromTheHelpers);
        At(164.92f, () => usurper?.SetTargetable(true));
        At(165.07f, () => usurper?.Cast(ActionId.HouseOfLightCast, animationLock: 3.1f));
        At(170.79f, HouseOfLightOnEveryone);

        At(176.37f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));

        // Ice Veil.
        At(177.26f, SpawnForIceVeil);
        At(177.52f, () => usurper?.TurnTo(0f));
        At(177.64f, () => BattleTalk(0x10, UsurperBattleTalk, usurper));
        At(AbsoluteZeroAt, () => usurper?.Cast(ActionId.AbsoluteZero, animationLock: 2.1f));
        At(185.19f, () => BattleTalk(0x11, RyneBattleTalk, usurper));
        At(189.23f, () => usurper?.SetTargetable(false));
        At(190.12f, () => usurper?.CastFromHelper(Actions.AbsoluteZero, at: new Placement(Vector3.Zero, 0f)));
        At(191.91f, () => usurper?.SetModelState(7));
        At(191.91f, () => usurper?.PlayActionTimeline(UsurperEncasedTimeline));
        At(191.91f, () => gaia?.SetModelState(4));
        At(192.1f, () => BattleTalk(0x12, RyneBattleTalk, usurper));
        At(192.45f, () => usurper?.CastFromHelper(Actions.SwellingFrost, at: new Placement(Vector3.Zero, 0f)));
        At(196.81f, () => BattleTalk(0x13, GaiaBattleTalk, gaia));
        At(200.83f, () => BattleTalk(0x14, GaiaBattleTalk, gaia));
        At(205.36f, () => world.Map.AddEffect(MapEffect.IceVeilArenaShow, MapEffect.IceVeilArena));
        At(205.36f, () => usurper?.AddStatus(StatusId.IceVeilAura, stacks: IceVeilAuraLook, overrideStacks: true));
        At(205.54f, () => BattleTalk(0x15, GaiaBattleTalk, gaia));
        At(CrystalsSpawnAt, SpawnCrystals);
        At(212.89f, () => Channel(gaia, veil, TetherId.GaiaToVeil));
        At(212.93f, () => BattleTalk(0x16, GaiaBattleTalk, gaia));
        At(213.05f, () => gaia?.PlayActionTimeline(GaiaDrawsOnTheCrystalsTimeline));
        At(213.8f, () => gaia?.SetModelState(5));
        At(CrystalsTetheredAt, TetherCrystalsToTheVeil);
        At(EndlessIceAgeAt, () => veil?.Cast(Actions.EndlessIceAge));
        foreach (var at in BlizzardAt) At(at, SinboundBlizzard);
        foreach (var at in StormAt) At(at, HiemalStorm);
        At(LightTethersAt, TetherLightsToNearest);
        for (var wave = 0; wave < HiemalRayAt.Length; wave++)
        {
            var w = wave;
            var showsAt = HiemalRayAt[w] + PuddleShowsAfterRay;
            At(HiemalRayAt[w], () => HiemalRay(w));
            At(showsAt, () => rayPuddles.Show(world, w));
            At(showsAt + RayPuddleFadesAfterShowing, () => rayPuddles.Fade(w));
            At(showsAt + RayPuddleLastsAfterShowing, () => rayPuddles.Remove(w));
        }
        for (var light = 0; light < 4; light++)
        {
            var l = light;
            if (iceVeil is not null) At(iceVeil.LightFallsAt(l), () => LightFalls(l));
        }
        At(LastLightFallsAt, DarknessChannelsIntoTheVeil);
        At(252.17f, () => gaia?.SetModelState(0));
        At(IcecrusherAt, Icecrusher);
        At(254.24f, () => gaia?.SetModelState(0x21));
        At(254.26f, () => world.Map.AddEffect(MapEffect.IceVeilArenaHide, MapEffect.IceVeilArena));
        At(254.26f, () => usurper?.RemoveStatus(StatusId.IceVeilAura));
        At(254.28f, () => usurper?.SetModelState(0x1F));
        At(254.37f, () => usurper?.PlayActionTimeline(UsurperBoundTimeline));
        At(254.36f, DespawnCrystals);
        At(VeilFallsAt, VeilFalls);

        world.Events.Advance(Practiced.Start);
        if (world.Continued) world.Events.Advance(ContinuedFrom);
    }

    // Counted from the clock, which Run has already moved to the practice's start.
    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        SwitchMusicAt(instanceWorld, CrystalsTetheredAt, BgmId.Intermission);
    }

    private void SwitchMusicAt(SimWorld instanceWorld, float time, ushort bgm)
    {
        if (FruP2UsurperOfFrostPractice.Covers(Practiced.Practice, time))
            instanceWorld.Events.Add(time - instanceWorld.Events.Elapsed, () => instanceWorld.SwitchBgm(bgm));
    }

    private void At(float time, Action action)
    {
        if (FruP2UsurperOfFrostPractice.Covers(state.Practice, time)) world.Events.Add(time, action);
    }

    // -- The Usurper --

    private void SpawnUsurperUnseen() => Spawned(world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.UsurperP2,
        NameId: BNpcNameId.Usurper,
        Level: Level,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Placement: new Placement(Vector3.Zero, 0f),
        InitialModeAttributeFlags: 0xF0,
        LayoutId: LayoutId.UsurperP2)));

    private void Spawned(SimEnemy? spawned)
    {
        usurper = spawned;
        if (usurper is not null) usurper.Provoked += TakeEnmity;
    }

    private void Appear()
    {
        if (usurper is not { } boss) return;
        boss.SetTargetable(true);
        boss.PlayActionTimeline(ActionTimelineId.WarpEnd);
        boss.SetTarget(Tank(), follow: false);
    }

    private void TakeEnmity(SimCharacter by)
    {
        if (by is not ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } tank) return;
        enmity = tank.Role;
        usurper?.SetTarget(by, follow: false);
        Chase();
    }

    private SimCharacter? Tank()
    {
        if (world.Party.Get(enmity) is { } holder && holder.IsAlive()) return holder;
        var other = enmity == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
        return world.Party.Get(other) is { } next && next.IsAlive() ? next : null;
    }

    private void Release(bool onlyToAPerson)
    {
        free = true;
        this.onlyToAPerson = onlyToAPerson;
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
        if (onlyToAPerson && world.Party.IsBotDriven(tank)) return;
        usurper.Follow(tank, WalkSpeed, ClosesTo);
    }

    // The strats bait the kick around one spot and have no step that drags her there, so she walks
    // to it herself. From there a person holding her drags her once they stand out of her reach.
    private void WalkToTheKick()
    {
        var spot = mirrorMirror.BossSpot;
        usurper?.MoveTo(spot, WalkSpeed, finalRotation: new Placement(spot, 0f).Face(Vector3.Zero).Rotation);
    }

    private void AutoAttack()
    {
        if (usurper is not { IsActive: true, Dead: false, Targetable: true, IsCasting: false } boss) return;
        if (Tank() is not { } tank) return;
        if (FlatDistance(boss.Position, tank.Position) > boss.HitboxRadius + tank.HitboxRadius + Reach) return;
        boss.Cast(Actions.UsurperAttack, tank);
    }

    private static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    // She is already in her light form where a practice picks the phase up past Diamond Dust.
    private void TurnToLight()
    {
        if (usurper is not { } boss) return;
        boss.SetModelState(4);
        if (!boss.HasStatus(TransfigurationStatus)) boss.AddStatusParam(TransfigurationStatus, UsurperLightTransformation);
    }

    // Retail's move to a spot: the actor turns to it and plays the unnamed action aimed there, the
    // server puts it on the spot ~0.67s later still facing the way it went, and it turns after.
    private static void DashStart(SimEnemy? who, Vector3 destination)
    {
        if (who is null) return;
        who.TurnTo(who.Placement().Face(destination).Rotation);
        who.Cast(ActionId.Unnamed, destination, animationLock: 1.1f);
    }

    private static void DashArrive(SimEnemy? who, Vector3 destination)
        => who?.SetPosition(new Placement(destination, who.Rotation));

    // -- Quadruple Slap --

    // UNVERIFIED that a Provoke between the slaps moves the second: every pull leaves both on one tank.
    private void Slap(EnemyAction action, bool marked)
    {
        if (usurper is not { } boss || Tank() is not { } tank) return;
        if (marked) tank.AttachLockonVfx(LockonId.QuadrupleSlap);
        boss.Cast(action, tank);
    }

    // -- Diamond Dust --

    private void SpawnForDiamondDust()
    {
        if (usurper is null)
            Spawned(world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.UsurperP2,
                NameId: BNpcNameId.Usurper,
                Level: Level,
                Targetable: true,
                Placement: new Placement(Vector3.Zero, 0f),
                InitialModeAttributeFlags: 0xF0,
                LayoutId: LayoutId.UsurperP2)));
        mirror = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.FrozenMirror,
            NameId: BNpcNameId.FrozenMirror,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(Vector3.Zero, 0f),
            InitialModeAttributeFlags: 0xFC,
            LayoutId: LayoutId.FrozenMirror));
    }

    private void ShowMirror()
    {
        mirror?.PlayActionTimeline(TimelineId.MirrorShow);
        mirror?.SetVisibleInEnemyList(true);
    }

    private void MarkFrigidStones()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (diamondDust.Marked(role) && world.Party.Get(role) is { } member && member.IsAlive())
                member.AttachLockonVfx(LockonId.FrigidStone);
    }

    private void MirrorScytheKick()
    {
        mirror?.VoiceLine(VoiceLineId.ScytheKick);
        mirror?.Cast(Actions.ScytheKick);
    }

    private void MirrorAxeKick()
    {
        mirror?.VoiceLine(VoiceLineId.AxeKick);
        mirror?.Cast(Actions.AxeKick);
    }

    private void DropIcicles(int wave)
    {
        foreach (var position in diamondDust.Icicles(wave))
            usurper?.CastFromHelper(Actions.IcicleImpact, position, at: new Placement(position, 0f).Face(Vector3.Zero));
    }

    // On the four nearest the Usurper's spot at the center.
    private void HouseOfLightFromTheCentre()
    {
        var baits = world.Party.ActiveMembers().OrderBy(m => m.Position.LengthSquared()).Take(4).ToList();
        foreach (var bait in baits)
            usurper?.CastFromHelper(Actions.HouseOfLightDiamondDust, at: new Placement(Vector3.Zero, 0f).Face(bait.Position));
    }

    private void FrigidStones()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (diamondDust.Marked(role) && world.Party.Get(role) is { } target && target.IsAlive())
                usurper?.CastFromHelper(Actions.FrigidStone, target.Position, at: new Placement(target.Position, 0f));
    }

    private void LeaveStarWhereFrigidStoneLanded(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != ActionId.FrigidStone) return;
        var star = resolved.Origin.Position;
        world.Events.Add(NeedlesAfterStone, () => FrigidNeedles(star));
    }

    // Each stone leaves a star: a circle and an eight-way cross, the cross's diagonals cast by a
    // helper turned 45°.
    private void FrigidNeedles(Vector3 star)
    {
        foreach (var (action, rotation) in new[] { (Actions.FrigidNeedleCross, -MathF.PI / 4f), (Actions.FrigidNeedleCross, 0f), (Actions.FrigidNeedleCircle, 0f) })
            usurper?.CastFromHelper(action, at: new Placement(star, rotation));
    }

    private void SnapshotHolyTargets()
    {
        foreach (var role in Healers)
            if (world.Party.Get(role) is { } healer && healer.IsAlive()) holyPuddles.Snapshot(healer);
    }

    // From the first icicle wave's spots.
    private void SinboundHoly(int wave)
    {
        var reflectionSpots = diamondDust.Icicles(0).ToList();
        for (var i = 0; i < Healers.Length; i++)
        {
            if (world.Party.Get(Healers[i]) is not { } healer || !healer.IsAlive()) continue;
            mirror?.CastFromHelper(Actions.SinboundHoly, healer, at: new Placement(reflectionSpots[i], 0f).Face(Vector3.Zero));
            holyPuddles.Drop(wave, healer, HolyAt(wave) + PuddleShowsAfterHoly + PuddleArmsAfterShowing);
        }
    }

    // The Usurper turns to light at the gaze spot, the Mirror to ice for the Twin cleaves.
    private void TurnUsurperToLightAndMirrorToIce()
    {
        mirror?.ActorControl.Transform(MirrorIceBNpcState);
        mirror?.AddStatusParam(TransfigurationStatus, MirrorIceTransformation);
        if (usurper is { } boss) world.Map.DirectorUpdate(0x80000027U, 0x4U, 0x2U, UsurperBattleTalk, boss.EntityId);
        usurper?.SetModeAttributeFlags(0xFC);
        usurper?.ActorControl.Transform(UsurperLightBNpcState);
        usurper?.AddStatusParam(TransfigurationStatus, UsurperLightTransformation);
    }

    // The player slides on their own, by Thin Ice's param; the strat slides the bots.
    private void FreezeTheFloor()
    {
        world.Map.AddEffect(MapEffect.FreezeFloor, MapEffect.P2Platform);
        foreach (var member in world.Party.ActiveMembers())
            member.AddStatusParam(StatusId.ThinIce, ThinIceSlideParam, IceEnd - IceStart);
    }

    // -- Mirror, Mirror --

    private void SpawnForMirrorMirror()
    {
        if (usurper is not null) return;
        Spawned(world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UsurperP2,
            NameId: BNpcNameId.Usurper,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            ModelCharaId: ModelCharaId.UsurperLight,
            InitialModeAttributeFlags: 0xFC,
            LayoutId: LayoutId.UsurperP2)));
    }

    private static Vector3 Mirror(int octant) => Point(octant, MirrorRadius);

    private static byte MirrorSlot(int octant) => (byte)(MapEffect.FirstMirror + octant);

    private void MarkRayTarget()
    {
        if (world.Party.Get(mirrorMirror.RayTarget) is { } target && target.IsAlive())
            target.AttachLockonVfx(LockonId.HallowedRay);
    }

    private void HallowedRay()
    {
        if (usurper is null || world.Party.Get(mirrorMirror.RayTarget) is not { } target || !target.IsAlive()) return;
        usurper.Cast(Actions.HallowedRay, target);
    }

    private void ShowMirrors()
    {
        world.Map.AddEffect(MapEffect.MirrorBlue, MirrorSlot(mirrorMirror.BlueOctant));
        for (var i = 0; i < redMirrors.Length; i++)
        {
            var red = mirrorMirror.RedOctants[i];
            world.Map.AddEffect(MapEffect.MirrorRed, MirrorSlot(red));
            redMirrors[i] = SpawnRedMirror(red);
        }
    }

    // The mirror itself is scenery in its MapEffect slot; the BNpc only casts. UNVERIFIED that retail
    // lists it: it is listed here so its cast bar times the move to the mirrors.
    private SimEnemy? SpawnRedMirror(int octant) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.RedMirror,
        NameId: BNpcNameId.RedMirror,
        Level: Level,
        EnemyList: EnemyListMode.Always,
        Placement: new Placement(Mirror(octant), 0f).Face(Vector3.Zero)));

    private void DespawnRedMirrors()
    {
        foreach (var red in redMirrors) red?.Despawn();
        Array.Clear(redMirrors);
    }

    private void RedMirrorsKick()
    {
        foreach (var red in mirrorMirror.RedOctants) world.Map.AddEffect(MapEffect.MirrorRedKicking, MirrorSlot(red));
        foreach (var red in redMirrors) red?.Cast(Actions.ReflectedScytheKickCast);
    }

    // On the four nearest the source.
    private void HouseOfLightFrom(Vector3 source)
    {
        var baits = world.Party.ActiveMembers().OrderBy(m => Vector3.DistanceSquared(m.Position, source)).Take(ProteanBaits).ToList();
        foreach (var bait in baits)
            usurper?.CastFromHelper(Actions.HouseOfLightDiamondDust, at: new Placement(source, 0f).Face(bait.Position));
    }

    // Pairs go on all supports or all DPS; spreads on everyone.
    private void BanishFromHer()
    {
        if (usurper is null) return;
        var targets = (mirrorMirror.Pairs
            ? world.Party.ActiveMembers().Where(m => m is ISimPartyMember p && p.Role.IsDps() != mirrorMirror.SupportPairs)
            : world.Party.ActiveMembers()).ToList();
        foreach (var target in targets)
            usurper.CastFromHelper(mirrorMirror.Pairs ? Actions.BanishPairs : Actions.BanishSpread, target, at: new Placement(usurper.Position, 0f));
    }

    // -- Light Rampant --

    private void SpawnForLightRampant()
    {
        if (usurper is not null) return;
        Spawned(world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UsurperP2,
            NameId: BNpcNameId.Usurper,
            Level: Level,
            Targetable: true,
            Placement: new Placement(new Vector3(8.66f, 0, 10.06f), -2.43f),
            ModelCharaId: ModelCharaId.UsurperLight,
            InitialModeAttributeFlags: 0xFC,
            LayoutId: LayoutId.UsurperP2)));
    }

    private void AssignDebuffs()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            if (lightRampant.InitialStacks(role) is > 0 and var stacks && usurper is not null)
                member.AddStatus(StatusId.Lightsteeped, 36f, stacks, overrideStacks: true)?.ShownAsFrom(usurper);
            if (lightRampant.BaitsHammer(role)) member.AttachLockonVfx(LockonId.LuminousHammer);
        }
        foreach (var role in WeightOfLightPair())
            world.Party.Get(role)?.AddStatus(StatusId.WeightOfLight, 16f);
    }

    // From the chained player nearest one hammer target, each links to the nearest not yet linked; the curses keep that loop.
    private void LoopTheChainedFromWhereTheyStand()
    {
        loop.Clear();
        var unlinked = lightRampant.Chained.Where(role => world.Party.Get(role) is not null).ToList();
        var from = world.Party.Get(lightRampant.ChainStartsBeside)?.Position ?? Vector3.Zero;
        while (unlinked.Count > 0)
        {
            var nearest = unlinked.MinBy(role => FlatDistance(world.Party.Get(role)!.Position, from));
            loop.Add(nearest);
            unlinked.Remove(nearest);
            from = world.Party.Get(nearest)!.Position;
        }
    }

    // The rolled slot and whichever loop neighbour the strat's ring puts after it, else the next one linked.
    private IEnumerable<PartyRole> WeightOfLightPair()
    {
        var first = lightRampant.Slot(lightRampant.WeightSlot);
        var at = loop.IndexOf(first);
        if (at < 0 || loop.Count < 2) return [];
        var before = loop[(at + loop.Count - 1) % loop.Count];
        return [first, before == lightRampant.Slot((lightRampant.WeightSlot + 1) % 6) ? before : loop[(at + 1) % loop.Count]];
    }

    private List<SimTether> Chain(ushort statusId, ushort tetherId, float duration)
    {
        var chain = new List<SimTether>();
        for (var i = 0; i < loop.Count; i++)
        {
            var from = world.Party.Get(loop[i]);
            from?.AddStatus(statusId, duration);
            chain.Add(world.Tether(from, world.Party.Get(loop[(i + 1) % loop.Count]), tetherId, duration));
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
            member.RemoveStatus(StatusId.ChainsOfEverlastingLight);
            member.RemoveStatus(StatusId.CurseOfEverlastingLight);
        }
        usurper?.CastFromHelper(Actions.RefulgentFate, at: HelperRests[0]);
    }

    private static byte TowerSlot(int tower) => (byte)(MapEffect.LightRampantNorthTower + TowerSlotOffsets[tower]);

    private void ShowTowers()
    {
        for (var i = 0; i < 6; i++)
        {
            world.Map.AddEffect(MapEffect.TowerShow, TowerSlot(i));
            world.Map.AddEffect(MapEffect.TowerBase, (byte)(MapEffect.LightRampantNorthTowerBase + TowerSlotOffsets[i]));
            towers.Add(new MapEffectTower(world.Map, TowerSlot(i), Tower(i), TowerRadius, [MapEffect.TowerOccupied[0]], MapEffect.TowerEmpty));
        }
    }

    private void SnapshotHammerTargets()
    {
        foreach (var role in lightRampant.HammerBaiters)
            if (world.Party.Get(role) is { } target && target.IsAlive()) hammerPuddles.Snapshot(target);
    }

    private void LuminousHammer(int wave)
    {
        var i = HammerHelper;
        foreach (var role in lightRampant.HammerBaiters)
        {
            if (world.Party.Get(role) is not { } target || !target.IsAlive()) continue;
            usurper?.CastFromHelper(Actions.LuminousHammer, target, at: HelperRests[i++]);
            hammerPuddles.Drop(wave, target, HammerAt(wave) + PuddleShowsAfterHammer + PuddleArmsAfterShowing);
        }
    }

    private void BrightHunger()
    {
        towers.Clear();
        for (var i = 0; i < 6; i++) world.Map.AddEffect(MapEffect.TowerHide, TowerSlot(i));
        for (var h = 0; h < 6; h++)
        {
            var tower = Tower(HelperTowers[h]);
            usurper?.CastFromHelper(Actions.BrightHunger, tower, at: new Placement(tower, 0f));
        }
    }

    private void SpawnOrbs(bool first)
    {
        foreach (var position in lightRampant.Orbs(first))
            orbs[first ? 0 : 1].Add(world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.HolyLight,
                NameId: BNpcNameId.HolyLight,
                Level: Level,
                Placement: new Placement(position, 0f),
                LayoutId: LayoutId.HolyLight)));
    }

    private void Burst(bool first)
    {
        foreach (var orb in orbs[first ? 0 : 1]) orb?.Cast(Actions.Burst);
    }

    private void RemoveOrbs(bool first)
    {
        foreach (var orb in orbs[first ? 0 : 1]) orb?.Despawn();
        orbs[first ? 0 : 1].Clear();
    }

    private void PowerfulLight()
    {
        var i = HammerHelper;
        foreach (var role in WeightOfLightPair())
            if (world.Party.Get(role) is { } target && target.IsAlive())
                usurper?.CastFromHelper(Actions.PowerfulLight, target, at: HelperRests[i++]);
    }

    private void ShowCenterTower()
    {
        world.Map.AddEffect(MapEffect.TowerShow, MapEffect.LightRampantCenterTower);
        world.Map.AddEffect(MapEffect.TowerBase, MapEffect.LightRampantCenterTowerBase);
        // UNVERIFIED what retail shows as players leave it: pulls only show it filling.
        centerTower = new MapEffectTower(world.Map, MapEffect.LightRampantCenterTower, Vector3.Zero, TowerRadius, MapEffect.TowerOccupied, null);
    }

    private void CenterTower()
    {
        centerTower = null;
        world.Map.AddEffect(MapEffect.TowerHide, MapEffect.LightRampantCenterTower);
        usurper?.CastFromHelper(Actions.BrightHungerCenter, Vector3.Zero, at: new Placement(Vector3.Zero, 0f));
    }

    // Pairs go on all supports or all DPS; spreads on everyone.
    private void BanishFromTheHelpers()
    {
        var targets = (lightRampant.Pairs
            ? world.Party.ActiveMembers().Where(m => m is ISimPartyMember p && p.Role.IsDps() != lightRampant.SupportPairs)
            : world.Party.ActiveMembers()).ToList();
        var i = HelperRests.Length - targets.Count;
        foreach (var target in targets)
            usurper?.CastFromHelper(lightRampant.Pairs ? Actions.BanishPairs : Actions.BanishSpread, target, at: BanishFrom(i++));
    }

    // The spot the Bright Hungers left each helper on.
    private static Placement BanishFrom(int helper) => helper switch
    {
        < 6 => new Placement(Tower(HelperTowers[helper]), 0f),
        7 => new Placement(Vector3.Zero, 0f),
        _ => HelperRests[helper],
    };

    private void HouseOfLightOnEveryone()
    {
        foreach (var target in world.Party.ActiveMembers().ToList())
            usurper?.CastFromHelper(Actions.HouseOfLight, at: new Placement(Vector3.Zero, 0f).Face(target.Position));
    }

    // -- Ice Veil --

    // She is still in her light form where a practice picks the phase up here.
    private void SpawnForIceVeil()
    {
        if (usurper is null)
            Spawned(world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.UsurperP2,
                NameId: BNpcNameId.Usurper,
                Level: Level,
                Targetable: true,
                Placement: new Placement(Vector3.Zero, 0f),
                ModelCharaId: ModelCharaId.UsurperLight,
                InitialModeAttributeFlags: 0xFC,
                LayoutId: LayoutId.UsurperP2,
                Statuses: [new SpawnStatus(TransfigurationStatus, UsurperLightTransformation)],
                ModelState: 4)));
        // UNVERIFIED that the Vision's gear is the intermission Gaia's.
        gaia = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.GaiaIntermission,
            NameId: BNpcNameId.GaiaIntermission,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Placement: new Placement(new Vector3(0, 0, 10), MathF.PI),
            IsHostile: false,
            Appearance: Appearance.VisionOfGaia));
    }

    private void SpawnCrystals()
    {
        for (var i = 0; i < 4; i++)
        {
            lights[i] = Crystal(BNpcBaseId.CrystalOfLight, BNpcNameId.CrystalOfLight, LightCrystal(i));
            darks[i] = Crystal(BNpcBaseId.CrystalOfDarkness, BNpcNameId.CrystalOfDarkness, DarkCrystal(i));
        }
        veil = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.IceVeil,
            NameId: BNpcNameId.IceVeil,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Placement: new Placement(Vector3.Zero, 0f)));
    }

    private SimEnemy Crystal(uint baseId, uint nameId, Vector3 at)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId,
            NameId: nameId,
            Level: Level,
            Targetable: true,
            Placement: new Placement(at, 0f).Face(2 * at)));

    private static IEnumerable<SimEnemy> Living(IEnumerable<SimEnemy?> crystals)
        => crystals.OfType<SimEnemy>().Where(c => c.IsAlive());

    private void TetherCrystalsToTheVeil()
    {
        if (veil is null) return;
        foreach (var crystal in Living(lights.Concat(darks)))
            veilTethers[crystal] = world.Tether(crystal, veil, TetherId.CrystalToVeil);
        veil.SetTargetable(true);
        veil.SetVisibleInEnemyList(true);
        veil.AddStatus(StatusId.Invincibility);
    }

    private SimCharacter? NearestTo(Vector3 at)
        => world.Party.ActiveMembers().MinBy(m => Vector3.DistanceSquared(m.Position, at));

    private void SinboundBlizzard()
    {
        foreach (var dark in Living(darks))
            if (NearestTo(dark.Position) is { } target)
                dark.CastFromHelper(Actions.SinboundBlizzard, at: new Placement(dark.Position, 0f).Face(target.Position));
    }

    private void HiemalStorm()
    {
        foreach (var light in Living(lights))
            if (NearestTo(light.Position) is { } target)
                light.CastFromHelper(Actions.HiemalStorm, target.Position, at: new Placement(target.Position, 0f));
    }

    private void TetherLightsToNearest()
    {
        for (var i = 0; i < 4; i++)
        {
            rayTargets[i] = null;
            if (lights[i] is not { } light || !light.IsAlive() || NearestTo(light.Position) is not { } target) continue;
            rayTargets[i] = target;
            world.Tether(light, target, TetherId.CrystalOfLightToPlayer, RayTetherSeconds);
        }
    }

    private void HiemalRay(int wave)
    {
        for (var i = 0; i < 4; i++)
            if (lights[i] is { } light && light.IsAlive() && rayTargets[i] is { } target && target.IsAlive())
            {
                light.CastFromHelper(Actions.HiemalRay, target, at: new Placement(light.Position, 0f));
                rayPuddles.Drop(wave, target, HiemalRayAt[wave] + PuddleShowsAfterRay + RayPuddleArmsAfterShowing);
            }
    }

    private void LightFalls(int i)
    {
        if (lights[i] is not { } light || !light.IsAlive() || light.HasStatus(StatusId.VulnerabilityDown)) return;
        light.SetHpFraction(0f);
        light.Defeat(corpseFadeDelay: 3f);
        if (veilTethers.Remove(light, out var tether)) tether.Despawn();
    }

    // With a Crystal of Light still up, the Veil stays invincible and Endless Ice Age goes off.
    private void DarknessChannelsIntoTheVeil()
    {
        if (veil is null || Living(lights).Any()) return;
        foreach (var tether in veilTethers.Values) tether.Despawn();
        veilTethers.Clear();
        var (northeast, southeast, southwest, northwest) = (darks[0], darks[1], darks[2], darks[3]);
        Channel(northeast, southeast, TetherId.DarknessChannel);
        Channel(southeast, gaia, TetherId.DarknessChannel);
        Channel(northwest, southwest, TetherId.DarknessChannel);
        Channel(southwest, gaia, TetherId.DarknessChannel);
        GaiaYells(18313, "My power surges!");
        veil.RemoveStatus(StatusId.Invincibility);
        veil.AddStatus(StatusId.VulnerabilityDown);
    }

    private void Channel(SimEnemy? from, SimEnemy? to, ushort tetherId)
    {
        if (from is not null && to is not null) channels.Add(world.Tether(from, to, tetherId));
    }

    private void ReleaseTheChannels()
    {
        foreach (var channel in channels) channel.Despawn();
        channels.Clear();
    }

    private void GaiaYells(uint yellRow, string english)
    {
        var text = Natives.Data.NpcYell(yellRow) ?? english;
        world.NpcSay(Natives.Data.BNpcName(BNpcNameId.GaiaIntermission) ?? "Gaia", text.Replace('\n', ' '));
        gaia?.Yell(text, 4f);
    }

    private bool VeilBreakable => veil is { } v && v.IsAlive() && !v.HasStatus(StatusId.Invincibility);

    private void Icecrusher()
    {
        if (!VeilBreakable) return;
        ReleaseTheChannels();
        gaia?.VoiceLine(VoiceLineId.GaiaIcecrusher);
        gaia?.Cast(ActionId.Icecrusher, veil, animationLock: 2.1f);
        veil?.SetHpFraction(0.25f);
    }

    private void DespawnCrystals()
    {
        if (!VeilBreakable) return;
        foreach (var crystal in Living(lights.Concat(darks))) crystal.Despawn();
    }

    private void VeilFalls()
    {
        if (!VeilBreakable || veil is null) return;
        veil.SetHpFraction(0f);
        // Its break is scenery, and Run to end waits for the actor to be gone before P3 starts.
        veil.Defeat(corpseFadeDelay: 0f);
        world.Announce("The Eternal Ice Fragment is saved.");
    }

    private void WarnOfAnUnbreakableLight(StatusAdded added)
    {
        if (added.StatusId == StatusId.VulnerabilityDown && added.PreviousStacks == 0
            && added.Holder is SimEnemy { BNpcBaseId: BNpcBaseId.CrystalOfLight })
            world.Announce("Sinbound Blizzard hit a Crystal of Light: it can no longer be destroyed.");
    }

    private void DrainTheCrystalsAndTheVeil(float elapsed)
    {
        if (iceVeil is null) return;
        for (var i = 0; i < 4; i++)
            if (lights[i] is { } light && light.IsAlive() && !light.HasStatus(StatusId.VulnerabilityDown))
                light.SetHpFraction(Remaining(elapsed, CrystalsTetheredAt, iceVeil.LightFallsAt(i)));
        if (VeilBreakable)
            veil!.SetHpFraction(elapsed < IcecrusherAt
                ? 0.5f + 0.5f * Remaining(elapsed, LastLightFallsAt, IcecrusherAt)
                : 0.25f * Remaining(elapsed, IcecrusherAt, VeilFallsAt));
    }

    private static float Remaining(float now, float from, float to) => Math.Clamp((to - now) / (to - from), 0f, 1f);

    private void BattleTalk(uint line, uint speaker, SimEnemy? who)
    {
        if (who is not null) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, speaker, who.EntityId);
    }

    private void PunishUnsoakedTowers(ActionResolved resolved)
        => Towers.ResolveTower(world, resolved, ActionId.BrightHunger, Actions.InescapableIllumination,
            minSoakers: resolved.Action == Actions.BrightHungerCenter ? 4 : 1);

    public void OnActionResolved(ActionResolved resolved)
    {
        LeaveStarWhereFrigidStoneLanded(resolved);
        PunishUnsoakedTowers(resolved);
    }

    public void OnTetherEnded(TetherEnded ended) => BreakChainsOnSnappedLink(ended);
    public void OnStatusAdded(StatusAdded added)
    {
        Lightsteeped.ExplodeFifthStack(world, added);
        WarnOfAnUnbreakableLight(added);
    }

    public void Tick(float delta, float elapsed)
    {
        foreach (var tower in towers) tower.Tick(world.Party);
        centerTower?.Tick(world.Party);
        holyPuddles.BleedWhoeverStandsIn(world, elapsed, "stepped in a Sinbound Holy puddle");
        hammerPuddles.BleedWhoeverStandsIn(world, elapsed, "stepped in a Luminous Hammer puddle");
        rayPuddles.BleedWhoeverStandsIn(world, elapsed, "stood in a Hiemal Ray puddle (move off it after each ray)");
        DrainTheCrystalsAndTheVeil(elapsed);
    }

    public MpMessage? BuildReplayStateMessage()
        => LastState is not { } s ? null : new FruP2UsurperOfFrostAiReplayStateMessage((int)s.Practice,
            s.DiamondDust is { } d ? new(d.FirstIcicle, d.SupportsMarked, d.Axe, d.MirrorOctant, d.Stillness, d.GazeOctant) : null,
            s.MirrorMirror is { } m ? new(m.BlueOctant, m.FirstRedOctant, m.RayTarget, m.Pairs) : null,
            s.LightRampant is { } l ? new(Enumerable.Range(0, 8).Select(l.Slot).ToArray(), l.NorthOrbsFirst, l.Pairs, l.PreFormation) : null,
            s.IceVeil?.FallOrder.ToArray());

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not FruP2UsurperOfFrostAiReplayStateMessage msg || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        if (!Enum.IsDefined((P2Practice)msg.Practice)) return null;
        var practice = (P2Practice)msg.Practice;
        var diamondDustRolls = msg.DiamondDust is { } d ? DiamondDustRolls.FromNetworkReplay(d.FirstIcicle, d.SupportsMarked, d.Axe, d.MirrorOctant, d.Stillness, d.GazeOctant) : null;
        var mirrorMirrorRolls = msg.MirrorMirror is { } m ? MirrorMirrorRolls.FromNetworkReplay(m.BlueOctant, m.FirstRedOctant, m.RayTarget, m.Pairs) : null;
        var lightRampantRolls = msg.LightRampant is { } l ? LightRampantRolls.FromNetworkReplay(l.Slots, l.NorthOrbsFirst, l.Pairs, l.PreFormation) : null;
        var iceVeilRolls = IceVeilRolls.FromNetworkReplay(msg.IceVeilFallOrder);
        var shadowState = new FruP2UsurperOfFrostState(practice, diamondDustRolls, mirrorMirrorRolls, lightRampantRolls, iceVeilRolls);
        if (shadowState.Plays(P2Practice.DiamondDust) != diamondDustRolls is not null || shadowState.Plays(P2Practice.MirrorMirror) != mirrorMirrorRolls is not null
            || shadowState.Plays(P2Practice.LightRampant) != lightRampantRolls is not null
            || shadowState.Plays(P2Practice.IceVeil) != iceVeilRolls is not null) return null;
        ((IScenarioAi<FruP2UsurperOfFrostState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }
}
