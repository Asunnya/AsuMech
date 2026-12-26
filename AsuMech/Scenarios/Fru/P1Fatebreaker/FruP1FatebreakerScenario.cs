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
using static AsuMech.Scenarios.Fru.P1Fatebreaker.FruP1FatebreakerState;
using static AsuMech.Scenarios.Fru.P1Fatebreaker.FruP1FatebreakerState.FallOfFaithRolls;
using static AsuMech.Scenarios.Fru.P1Fatebreaker.FruP1FatebreakerState.UtopianSkyRolls;
using Actions = AsuMech.Scenarios.Fru.FruActions;

namespace AsuMech.Scenarios.Fru.P1Fatebreaker;

// Fatebreaker from the pull to his fall, on one clock that starts 3s before the opening Cyclonic
// Break. A practice plays one mechanic alone from where the phase has it. His HP is not simulated:
// he falls when the clear did.
//
// Simplifications: the seconds of auto-attacks before the opening cast are left out, and Fated
// Burn Mark's blast when its holder dies is not modelled.
public sealed class FruP1FatebreakerScenario : ISectionedScenario, IMultiplayerReplayable
{
    public string Name => "Fatebreaker";
    public IPhase Phase => FruZone.P1;
    public bool SupportsMultiplayer => false;

    public IReadOnlyList<IScenarioAi> AiStrats { get; } = [FruP1FatebreakerAi.Na(), FruP1FatebreakerAi.EuLpdu()];

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => Plays(P1Practice.TurnOfTheHeavens) || Plays(P1Practice.FallOfFaith);
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;

    public IReadOnlyList<ScenarioSection> Sections { get; } = FruP1FatebreakerPractice.All.Select(e => new ScenarioSection(e.Label, e.Covers)).ToList();

    public int SelectedSection
    {
        get => (int)settingsWindow.Overrides.Practice;
        set => settingsWindow.Overrides.Practice = (P1Practice)value;
    }

    public float BgmSecondsAtStart => Practiced.Start;

    private readonly FruP1FatebreakerSettingsWindow settingsWindow = new();
    private P1PracticeEntry Practiced => FruP1FatebreakerPractice.Of(settingsWindow.Overrides.Practice);
    private bool Plays(P1Practice mechanic) => FruP1FatebreakerPractice.Plays(Practiced.Practice, mechanic);

    // His reach past touching hitboxes.
    private const float Reach = 2f;
    // He stops a little inside it, so a swing is not lost to where his last step ends.
    private const float ClosesTo = Reach - 0.25f;
    private const float WalkSpeed = 9f;
    private const float RecentreSeconds = 0.67f;

    // He swings every 3.03s while targetable with no cast bar up.
    private static readonly float[] UtopianSkyAutoAttacks = [1.93f, 22.38f, 25.42f];
    private static readonly float[] TurnOfTheHeavensAutoAttacks = [77.04f, 85.07f];
    private static readonly float[] FallOfFaithAutoAttacks = [88.1f, 111.38f, 119.45f, 128.4f, 141.65f, 144.72f];

    private static readonly Placement Centre = new(Vector3.Zero, MathF.PI);
    private static readonly Placement HeavensSpot = new(new Vector3(0, 0, -7.5f), 0f);
    private static readonly Placement WestStrikeSpot = new(new Vector3(-20, 0, 0), MathF.PI / 2);
    private static readonly Placement NorthStrikeSpot = new(new Vector3(0, 0, -20), 0f);
    private static readonly Vector3[] BoundOfFaithSpots = [new(-14.14f, 0, 14.14f), new(14.14f, 0, 14.14f)];
    private static readonly int[] WestHalfOctants = [0, 7, 6, 5];
    private const float HaloRadius = 15f;
    private const float BoundTethersAt = 60.49f;
    private const float BoundFettersAt = 71.14f;

    private static readonly Vector3[] FaithImageSpots = [new(-14.14f, 0, -14.14f), new(0, 0, -20), new(14.14f, 0, -14.14f)];
    // A centred line: retail's own cast from the middle hits the whole north-south strip.
    private static readonly Placement CentreLine = new(new Vector3(0, 0, -40), 0f);
    private const float TetherBeforeFaithCast = 0.09f;
    private const float FettersAfterResolve = 0.66f;
    private const float ChargeAfterResolve = 2.71f;
    private const float BowShockAfterHit = 0.31f;
    public const float Clear = 156.52f;

    private SimWorld world = null!;
    private FruP1FatebreakerState state = null!;
    private UtopianSkyRolls utopianSky = null!;
    private TurnOfTheHeavensRolls turnOfTheHeavens = null!;
    private FallOfFaithRolls fallOfFaith = null!;
    // Polled by the multiplayer host; null until Run has rolled it.
    public FruP1FatebreakerState? LastState { get; private set; }
    private SimEnemy? fatebreaker;
    private PartyRole enmity;
    private bool free;
    private readonly List<SimEnemy> skyImages = [];
    private bool skyImagesInFog;
    private SimEnemy? cyclonicImage, heavensImage, westImage, northImage;
    private readonly List<SimEnemy> boundImages = [];
    private readonly List<(SimEnemy Halo, bool Flame)> halos = [];
    private readonly SimEnemy?[] faithCasters = new SimEnemy?[4];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP1FatebreakerState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        LastState = state;
        utopianSky = state.UtopianSky!;
        turnOfTheHeavens = state.TurnOfTheHeavens!;
        fallOfFaith = state.FallOfFaith!;
        fatebreaker = cyclonicImage = heavensImage = westImage = northImage = null;
        // A practice past the first Powder Mark Trail picks him up on the tank who took him off it.
        enmity = state.Plays(P1Practice.UtopianSky) ? PartyRole.MainTank : PartyRole.OffTank;
        free = false;
        skyImages.Clear();
        skyImagesInFog = false;
        boundImages.Clear();
        halos.Clear();
        Array.Clear(faithCasters);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP1FatebreakerState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(Practiced.Start, SpawnFatebreaker);
        world.Events.Add(Practiced.Start + 1f, () => { if (fatebreaker is { Targetable: true } boss) boss.SetTarget(Tank(), follow: false); });

        // Between these he closes on whoever holds him. He keeps the centre from his jump there
        // before Utopian Sky until he is back from Bound of Faith, through Fall of Faith's four
        // hits, and from his jump before Burnt Strike until its towers are due.
        At(P1Practice.UtopianSky, CyclonicBaitAt + 0.1f, Release);
        At(P1Practice.UtopianSky, 24.06f, JumpToTheCentre);
        At(P1Practice.TurnOfTheHeavens, 75.86f, Release);
        At(P1Practice.FallOfFaith, 86.64f, Release);
        At(P1Practice.FallOfFaith, 88.6f, TakeTheCentre);
        At(P1Practice.FallOfFaith, 110.5f, Release);
        At(P1Practice.FallOfFaith, 128.48f, JumpToTheCentre);
        At(P1Practice.FallOfFaith, 139.58f, Release);
        foreach (var swing in UtopianSkyAutoAttacks) At(P1Practice.UtopianSky, swing, AutoAttack);
        foreach (var swing in TurnOfTheHeavensAutoAttacks) At(P1Practice.TurnOfTheHeavens, swing, AutoAttack);
        foreach (var swing in FallOfFaithAutoAttacks) At(P1Practice.FallOfFaith, swing, AutoAttack);

        // Cyclonic Break, Powder Mark Trail, Utopian Sky.
        At(P1Practice.UtopianSky, 3f, () => fatebreaker?.Cast(utopianSky.CyclonicFire ? ActionId.CyclonicBreakFire : ActionId.CyclonicBreakLightning, animationLock: 1.1f));
        At(P1Practice.UtopianSky, CyclonicBaitAt, () => { if (fatebreaker is { } boss) FruCyclonicBreak.Bait(world, boss, utopianSky.CyclonicFire); });
        At(P1Practice.UtopianSky, 14.97f, PowderMarkTrail);
        At(P1Practice.UtopianSky, 26.7f, () => BattleTalk(0x1U));
        At(P1Practice.UtopianSky, 26.7f, () => fatebreaker?.Cast(utopianSky.UtopianFire ? ActionId.UtopianSkyFire : ActionId.UtopianSkyLightning, animationLock: 3.1f));
        At(P1Practice.UtopianSky, 30.68f, () => fatebreaker?.SetTargetable(false));
        At(P1Practice.UtopianSky, 30.68f, () => world.Map.SetWeather(WeatherId.Fog, 3f));
        At(P1Practice.UtopianSky, 31.28f, () => fatebreaker?.SetVisible(false));
        At(P1Practice.UtopianSky, 33.71f, SpawnSkyImages);
        At(P1Practice.UtopianSky, 33.81f, () => skyImages.ForEach(image => image.PlayActionTimeline(TimelineId.ImageWarpIn)));
        At(P1Practice.UtopianSky, 35.89f, () => ActiveSkyImages().ForEach(image => image.SetModelState(4)));
        At(P1Practice.UtopianSky, 39.01f, HideSkyImages);
        // UNVERIFIED: how long the hide animation plays before the model is gone.
        At(P1Practice.UtopianSky, 39.9f, RemoveIdleSkyImages);
        At(P1Practice.UtopianSky, 44.93f, ShowActiveSkyImages);
        At(P1Practice.UtopianSky, 45.05f, BlastingZones);
        At(P1Practice.UtopianSky, 45.73f, SinboundElement);
        At(P1Practice.UtopianSky, 45.78f, () => skyImages.ForEach(image => image.SetModelState(0)));
        At(P1Practice.UtopianSky, 47.35f, () => world.Map.SetWeather(WeatherId.Fatebreaker, 3f));
        At(P1Practice.UtopianSky, 47.43f, () => skyImages.ForEach(image => { image.PlayActionTimeline(TimelineId.ImageWarpOut); image.FadeOut(); }));

        // The image's Cyclonic Break, Turn of the Heavens, Bound of Faith, Burnished Glory.
        if (!state.Plays(P1Practice.UtopianSky))
        {
            At(P1Practice.TurnOfTheHeavens, 41.48f, () => world.Map.SetWeather(WeatherId.Fog, 0f));
            At(P1Practice.TurnOfTheHeavens, 47.35f, () => world.Map.SetWeather(WeatherId.Fatebreaker, 3f));
        }
        At(P1Practice.TurnOfTheHeavens, 43.32f, () => cyclonicImage = SpawnImage(Centre));
        At(P1Practice.TurnOfTheHeavens, 43.42f, () => WarpIn(cyclonicImage));
        At(P1Practice.TurnOfTheHeavens, 44.48f, () => cyclonicImage?.Cast(turnOfTheHeavens.CyclonicFire ? ActionId.CyclonicBreakImageFire : ActionId.CyclonicBreakImageLightning, animationLock: 1.1f));
        At(P1Practice.TurnOfTheHeavens, 51.33f, () => heavensImage = SpawnImage(HeavensSpot));
        At(P1Practice.TurnOfTheHeavens, 51.33f, () => westImage = SpawnImage(WestStrikeSpot));
        At(P1Practice.TurnOfTheHeavens, 51.43f, () => { WarpIn(heavensImage); WarpIn(westImage); });
        At(P1Practice.TurnOfTheHeavens, ImageCyclonicBaitAt, () => { if (cyclonicImage is { } image) FruCyclonicBreak.Bait(world, image, turnOfTheHeavens.CyclonicFire); });
        At(P1Practice.TurnOfTheHeavens, 52.5f, () => heavensImage?.Cast(turnOfTheHeavens.HeavensFire ? ActionId.TurnOfTheHeavensFire : ActionId.TurnOfTheHeavensLightning, animationLock: 1.1f));
        At(P1Practice.TurnOfTheHeavens, 52.5f, () => westImage?.Cast(Actions.BurntStrikeWest));
        At(P1Practice.TurnOfTheHeavens, 52.5f, () => westImage?.CastFromHelper(Actions.BurnoutWest, at: WestStrikeSpot));
        At(P1Practice.TurnOfTheHeavens, 54.96f, () => cyclonicImage?.PlayActionTimeline(TimelineId.ImageWarpOut));
        // UNVERIFIED: how long the warp-out plays before the model is gone. It stays spawned for its last cones.
        At(P1Practice.TurnOfTheHeavens, 55.86f, () => cyclonicImage?.SetVisible(false));
        At(P1Practice.TurnOfTheHeavens, 57.35f, () => northImage = SpawnImage(NorthStrikeSpot));
        At(P1Practice.TurnOfTheHeavens, 57.45f, () => WarpIn(northImage));
        At(P1Practice.TurnOfTheHeavens, 58.53f, () => northImage?.Cast(Actions.BurntStrikeNorth));
        At(P1Practice.TurnOfTheHeavens, 58.53f, () => northImage?.CastFromHelper(Actions.BlastburnNorth, at: NorthStrikeSpot));
        At(P1Practice.TurnOfTheHeavens, 59.76f, SpawnHalos);
        At(P1Practice.TurnOfTheHeavens, 59.36f, SpawnBoundImages);
        At(P1Practice.TurnOfTheHeavens, 59.46f, () => boundImages.ForEach(WarpIn));
        At(P1Practice.TurnOfTheHeavens, BoundTethersAt, TetherBoundTargets);
        At(P1Practice.TurnOfTheHeavens, 60.54f, () => boundImages.ForEach(image => image.Cast(ActionId.BoundOfFaith, animationLock: 1.1f)));
        At(P1Practice.TurnOfTheHeavens, 61.98f, () => WarpOut(heavensImage));
        At(P1Practice.TurnOfTheHeavens, 62.6f, CastBrightfire);
        At(P1Practice.TurnOfTheHeavens, 64.62f, () => WarpOut(westImage));
        At(P1Practice.TurnOfTheHeavens, 70.63f, () => WarpOut(northImage));
        At(P1Practice.TurnOfTheHeavens, 71.64f, () => boundImages.ForEach(image => image.SetModelState(0x1C)));
        At(P1Practice.TurnOfTheHeavens, BoundFettersAt, FetterBoundTargets);
        At(P1Practice.TurnOfTheHeavens, 73.19f, ChargeBoundTargets);
        At(P1Practice.TurnOfTheHeavens, 73.5f, () => halos.ForEach(h => h.Halo.Despawn()));
        At(P1Practice.TurnOfTheHeavens, 74.53f, Sinsmoke);
        At(P1Practice.TurnOfTheHeavens, 74.63f, () => boundImages.ForEach(image => image.SetModelState(0)));
        At(P1Practice.TurnOfTheHeavens, 74.69f, () => ForEachBound(member => member.RemoveStatus(StatusId.Prey)));
        At(P1Practice.TurnOfTheHeavens, 75.09f, () => cyclonicImage?.FadeOut());
        At(P1Practice.TurnOfTheHeavens, 75.86f, FatebreakerReturns);
        At(P1Practice.TurnOfTheHeavens, 76.3f, () => boundImages.ForEach(WarpOut));
        At(P1Practice.TurnOfTheHeavens, 77.1f, () => fatebreaker?.Cast(Actions.BurnishedGlory));

        // Fall of Faith, Burnished Glory, Powder Mark Trail, Burnt Strike's towers, the enrage.
        At(P1Practice.FallOfFaith, 90.56f, () => SpawnFaithImage(1));
        At(P1Practice.FallOfFaith, 90.66f, () => WarpIn(faithCasters[1]));
        At(P1Practice.FallOfFaith, 93.03f, () => SpawnFaithImage(2));
        At(P1Practice.FallOfFaith, 93.13f, () => WarpIn(faithCasters[2]));
        At(P1Practice.FallOfFaith, 95.51f, () => SpawnFaithImage(3));
        At(P1Practice.FallOfFaith, 95.61f, () => WarpIn(faithCasters[3]));
        At(P1Practice.FallOfFaith, 98.88f, () => fatebreaker?.SetModelState(0x1C));
        At(P1Practice.FallOfFaith, 101.9f, () => fatebreaker?.SetModelState(0));
        for (var image = 1; image <= 3; image++)
        {
            var faith = image;
            var raised = 99.41f + 2.51f * faith;
            At(P1Practice.FallOfFaith, raised, () => faithCasters[faith]?.SetModelState(0x1C));
            At(P1Practice.FallOfFaith, raised + 3.03f, () => faithCasters[faith]?.SetModelState(0));
            At(P1Practice.FallOfFaith, raised + 4.62f, () => WarpOut(faithCasters[faith]));
        }
        for (var k = 0; k < 4; k++)
        {
            var faith = k;
            At(P1Practice.FallOfFaith, FaithCastAt[faith] - TetherBeforeFaithCast, () => TetherFaith(faith));
            At(P1Practice.FallOfFaith, FaithCastAt[faith], () => CastFaith(faith));
            At(P1Practice.FallOfFaith, FaithResolveAt(faith) + FettersAfterResolve, () => Fetter(faith));
            At(P1Practice.FallOfFaith, FaithResolveAt(faith) + ChargeAfterResolve, () => Charge(faith));
            At(P1Practice.FallOfFaith, FaithHitAt(faith), () => FaithHit(faith));
            At(P1Practice.FallOfFaith, FaithHitAt(faith) + BowShockAfterHit, () => BowShock(faith));
        }
        At(P1Practice.FallOfFaith, 112.5f, () => fatebreaker?.Cast(Actions.BurnishedGlory));
        At(P1Practice.FallOfFaith, 121f, PowderMarkTrail);
        At(P1Practice.FallOfFaith, 131.11f, BurntStrike);
        At(P1Practice.FallOfFaith, 131.11f, SpawnTowers);
        At(P1Practice.FallOfFaith, 146.57f, () => BattleTalk(0x2U));
        At(P1Practice.FallOfFaith, 146.77f, () => fatebreaker?.Cast(Actions.BurnishedGloryEnrage));
        // Run to end waits for him to be gone before P2 starts, so he fades at once.
        At(P1Practice.FallOfFaith, Clear, () => fatebreaker?.Defeat(corpseFadeDelay: 0.3f));

        world.Events.Advance(Practiced.Start);
    }

    private void At(P1Practice mechanic, float time, Action action)
    {
        if (state.Plays(mechanic)) world.Events.Add(time, action);
    }

    // -- Fatebreaker --

    private void SpawnFatebreaker()
    {
        var away = state.Practice == P1Practice.TurnOfTheHeavens;
        fatebreaker = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Fatebreaker,
            NameId: BNpcNameId.Fatebreaker,
            Level: Level,
            Targetable: !away,
            Placement: Centre,
            LayoutId: LayoutId.Fatebreaker));
        if (fatebreaker is not { } boss) return;
        boss.Provoked += TakeEnmity;
        if (away) boss.SetVisible(false);
        faithCasters[0] = boss;
    }

    // UNVERIFIED how he is hidden and shown: retail keeps the one actor untargetable through the
    // images' mechanics, and what it plays on him as he leaves and returns was never observed.
    private void FatebreakerReturns()
    {
        if (fatebreaker is not { } boss) return;
        boss.SetPosition(Centre);
        boss.SetVisible(true);
        boss.SetTargetable(true);
        boss.PlayActionTimeline(TimelineId.ImageWarpIn);
        boss.SetTarget(Tank(), follow: false);
    }

    private void TakeEnmity(SimCharacter by)
    {
        if (by is not ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } tank) return;
        enmity = tank.Role;
        if (fatebreaker is { Targetable: true } boss) boss.SetTarget(by, follow: false);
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
        fatebreaker?.SetTarget(Tank(), follow: false);
        Chase();
    }

    private void Root()
    {
        free = false;
        fatebreaker?.Follow(null);
    }

    private void Chase()
    {
        if (!free || fatebreaker is null || Tank() is not { } tank) return;
        fatebreaker.Follow(tank, WalkSpeed, ClosesTo);
    }

    // Retail's move to a spot: he turns to it and plays the unnamed action aimed there, and the
    // server puts him on the spot ~0.67s later.
    private void JumpToTheCentre()
    {
        Root();
        if (fatebreaker is not { } boss) return;
        if (FlatDistance(boss.Position, Vector3.Zero) > 0.1f)
        {
            boss.TurnTo(boss.Placement().Face(Vector3.Zero).Rotation);
            boss.Cast(ActionId.FatebreakerJump, Vector3.Zero, animationLock: 0.6f);
        }
        world.Events.Add(RecentreSeconds, () => fatebreaker?.SetPosition(Centre));
    }

    // UNVERIFIED how he gets there: Fall of Faith is always cast from the exact centre, with no
    // jump before it.
    private void TakeTheCentre()
    {
        Root();
        fatebreaker?.SetPosition(Centre);
    }

    private void AutoAttack()
    {
        if (fatebreaker is not { IsActive: true, Dead: false, Targetable: true, IsCasting: false } boss) return;
        if (Tank() is not { } tank) return;
        if (FlatDistance(boss.Position, tank.Position) > boss.HitboxRadius + tank.HitboxRadius + Reach) return;
        boss.Cast(Actions.FatebreakerAttack, tank);
    }

    private static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    private void PowderMarkTrail()
    {
        if (fatebreaker is not { } boss || Tank() is not { } tank) return;
        tank.AttachLockonVfx(LockonId.PowderMarkTrail);
        boss.Cast(Actions.PowderMarkTrail, tank);
    }

    private void BattleTalk(uint line)
    {
        if (fatebreaker is { } boss) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, FatebreakerBattleTalk, boss.EntityId);
    }

    private SimEnemy? SpawnImage(Placement placement) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.FatebreakerImage,
        NameId: BNpcNameId.FatebreakerImage,
        Level: Level,
        EnemyList: EnemyListMode.Never,
        Placement: placement,
        LayoutId: LayoutId.FatebreakerImage));

    // -- Utopian Sky --

    // The three images that cut a line raise their blades, then every image hides until the hit.
    private void SpawnSkyImages()
    {
        for (var octant = 0; octant < 8; octant++)
        {
            if (SpawnImage(new Placement(ImagePosition(octant), 0f).Face(Vector3.Zero)) is not { } image) continue;
            image.AddStatus(StatusId.Concealed);
            skyImages.Add(image);
        }
        skyImagesInFog = true;
    }

    public void Tick(float delta, float elapsed)
    {
        if (!skyImagesInFog || world.Party.Player is not { } player) return;
        foreach (var image in skyImages)
            image.SetVisible(Vector3.Distance(image.Position, player.Position) <= ConcealedSightRange);
    }

    private SimEnemy? SkyImageAt(int octant)
        => skyImages.FirstOrDefault(i => Vector3.DistanceSquared(i.Position, ImagePosition(octant)) < 1f);

    private List<SimEnemy> ActiveSkyImages()
        => utopianSky.ActiveImages.Select(SkyImageAt).OfType<SimEnemy>().ToList();

    private void HideSkyImages()
    {
        var active = ActiveSkyImages();
        foreach (var image in skyImages) image.PlayActionTimeline(active.Contains(image) ? TimelineId.ActiveImageHide : TimelineId.ImageHide);
    }

    private void RemoveIdleSkyImages()
    {
        skyImagesInFog = false;
        var active = ActiveSkyImages();
        foreach (var image in skyImages.Except(active).ToList())
        {
            image.FadeOut();
            skyImages.Remove(image);
        }
        active.ForEach(image => image.SetVisible(false));
    }

    private void ShowActiveSkyImages()
    {
        foreach (var image in skyImages)
        {
            image.RemoveStatus(StatusId.Concealed);
            image.SetVisible(true);
        }
    }

    private void BlastingZones()
    {
        foreach (var octant in utopianSky.ActiveImages)
            if (SkyImageAt(octant) is { } image)
                image.Cast(Actions.BlastingZone);
    }

    private void SinboundElement()
    {
        if ((skyImages.FirstOrDefault(i => i.IsActive) ?? fatebreaker) is not { } caster) return;
        if (utopianSky.UtopianFire)
        {
            foreach (var role in utopianSky.FireTargets)
                if (world.Party.Get(role) is { } target && target.IsAlive())
                    caster.CastFromHelper(Actions.SinboundFireIII, target, at: new Placement(target.Position, 0f));
            return;
        }
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
            caster.CastFromHelper(Actions.SinboundThunderIII, member, at: new Placement(member.Position, 0f));
    }

    // -- Turn of the Heavens --

    private void SpawnHalos()
    {
        for (var octant = 0; octant < 8; octant++)
        {
            var flame = WestHalfOctants.Contains(octant) == turnOfTheHeavens.FlameWest;
            var position = FruP1Geometry.Point(octant, HaloRadius);
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: flame ? BNpcBaseId.HaloOfFlame : BNpcBaseId.HaloOfLevin,
                    NameId: flame ? BNpcNameId.HaloOfFlame : BNpcNameId.HaloOfLevin,
                    Level: Level,
                    EnemyList: EnemyListMode.Never,
                    Placement: new Placement(position, 0f).Face(Vector3.Zero),
                    LayoutId: flame ? LayoutId.HaloOfFlame : LayoutId.HaloOfLevin)) is { } halo)
                halos.Add((halo, flame));
        }
    }

    // The halos matching the element blast their whole circle; the others only their own spot.
    private void CastBrightfire()
    {
        foreach (var (halo, flame) in halos)
            halo.Cast(flame == turnOfTheHeavens.HeavensFire ? Actions.BrightfireLarge : Actions.BrightfireSmall);
    }

    private void SpawnBoundImages()
    {
        foreach (var spot in BoundOfFaithSpots)
            if (SpawnImage(new Placement(spot, 0f).Face(Vector3.Zero)) is { } image) boundImages.Add(image);
    }

    private void ForEachBound(Action<SimCharacter> act)
    {
        foreach (var role in turnOfTheHeavens.Tethered)
            if (world.Party.Get(role) is { } member && member.IsAlive()) act(member);
    }

    private void TetherBoundTargets()
    {
        for (var i = 0; i < turnOfTheHeavens.Tethered.Count && i < boundImages.Count; i++)
        {
            if (world.Party.Get(turnOfTheHeavens.Tethered[i]) is not { } member || !member.IsAlive()) continue;
            world.Tether(boundImages[i], member, TetherId.FaithFire, BoundFettersAt - BoundTethersAt);
            member.AddStatus(StatusId.Prey);
            member.AddStatus(StatusId.FatedBurnMark, 14.98f);
        }
    }

    private void FetterBoundTargets()
    {
        ForEachBound(member => member.AddStatus(StatusId.FloatingFetters, 3.94f));
        foreach (var image in boundImages) image.Cast(ActionId.FloatingFetters, animationLock: 0.6f);
    }

    private void ChargeBoundTargets()
    {
        for (var i = 0; i < turnOfTheHeavens.Tethered.Count && i < boundImages.Count; i++)
            if (world.Party.Get(turnOfTheHeavens.Tethered[i]) is { } member && member.IsAlive())
                boundImages[i].Cast(ActionId.BoundOfFaithCharge, member, animationLock: 1.1f);
    }

    // UNVERIFIED: retail moves a dead holder's stack onto a random player; here it is skipped.
    private void Sinsmoke()
    {
        if (boundImages.FirstOrDefault() is not { } caster) return;
        ForEachBound(member => caster.CastFromHelper(Actions.BoundOfFaithSinsmoke, member, at: new Placement(member.Position, 0f)));
    }

    private static void WarpIn(SimEnemy? image) => image?.PlayActionTimeline(TimelineId.ImageWarpIn);

    private static void WarpOut(SimEnemy? image)
    {
        if (image is null) return;
        image.PlayActionTimeline(TimelineId.ImageWarpOut);
        image.FadeOut();
    }

    // -- Fall of Faith --

    private void SpawnFaithImage(int faith)
        => faithCasters[faith] = SpawnImage(new Placement(FaithImageSpots[faith - 1], 0f).Face(Vector3.Zero));

    private SimCharacter? Holder(int faith) => world.Party.Get(fallOfFaith.Tethered[faith]) is { } member && member.IsAlive() ? member : null;

    private void TetherFaith(int faith)
    {
        if (Holder(faith) is not { } holder || faithCasters[faith] is not { } caster) return;
        var tether = fallOfFaith.FaithFire[faith] ? TetherId.FaithFire : TetherId.FaithLightning;
        world.Tether(caster, holder, tether, FaithCastSeconds + FettersAfterResolve + TetherBeforeFaithCast);
        holder.AddStatus(StatusId.Prey);
    }

    private void CastFaith(int faith)
        => faithCasters[faith]?.Cast(fallOfFaith.FaithFire[faith] ? ActionId.FallOfFaithFire : ActionId.FallOfFaithLightning, animationLock: 1.1f);

    private void Fetter(int faith)
    {
        if (Holder(faith) is not { } holder) return;
        holder.AddStatus(StatusId.FloatingFetters, 3.94f);
        faithCasters[faith]?.Cast(ActionId.FloatingFetters, holder, animationLock: 0.6f);
    }

    private void Charge(int faith)
    {
        if (Holder(faith) is not { } holder) return;
        faithCasters[faith]?.Cast(faith == 0 ? ActionId.FallOfFaithChargeBoss : ActionId.FallOfFaithChargeImage, holder, animationLock: 1.1f);
    }

    private IEnumerable<SimCharacter> NearestTo(SimCharacter holder)
        => world.Party.ActiveMembers().Where(m => m.IsAlive() && !ReferenceEquals(m, holder))
            .OrderBy(m => Vector3.DistanceSquared(m.Position, holder.Position));

    // Sinblaze's cone points at the player nearest its holder; Sinsmite hits the holder alone.
    private void FaithHit(int faith)
    {
        if (Holder(faith) is not { } holder || fatebreaker is not { } caster) return;
        holder.RemoveStatus(StatusId.Prey);
        if (!fallOfFaith.FaithFire[faith])
        {
            caster.CastFromHelper(Actions.FallOfFaithSinsmite, holder, at: new Placement(holder.Position, 0f));
            return;
        }
        // Cast at the holder's spot rather than at a player: the client draws the cone at the cast
        // target's position along the helper's facing, so a player target moves or misaims it.
        var aim = NearestTo(holder).FirstOrDefault()?.Position ?? Vector3.Zero;
        caster.CastFromHelper(Actions.SinblazeHeldBy(holder), holder.Position, at: new Placement(holder.Position, 0f).Face(aim));
    }

    // A 120° cone from Sinsmite's holder at each of the three nearest.
    private void BowShock(int faith)
    {
        if (fallOfFaith.FaithFire[faith] || Holder(faith) is not { } holder || fatebreaker is not { } caster) return;
        foreach (var target in NearestTo(holder).Take(3).ToList())
            caster.CastFromHelper(Actions.BowShock, at: new Placement(holder.Position, 0f).Face(target.Position));
    }

    private void BurntStrike()
    {
        if (fatebreaker is not { } boss) return;
        boss.SetTarget(null, follow: false);
        boss.SetRotation(MathF.PI);
        boss.Cast(fallOfFaith.TowersFire ? ActionId.BurntStrikeFire : ActionId.BurntStrikeLightning, animationLock: 2.1f);
        boss.CastFromHelper(fallOfFaith.TowersFire ? Actions.BurntStrikeFire : Actions.BurntStrikeLightning, at: CentreLine);
        boss.CastFromHelper(fallOfFaith.TowersFire ? Actions.BlastburnTowers : Actions.BurnoutTowers, at: CentreLine);
    }

    private EnemyAction[] TowerActions => fallOfFaith.TowersFire ? Actions.FireTowers : Actions.LightningTowers;

    private void SpawnTowers()
    {
        for (var tower = 0; tower < 3; tower++)
            fatebreaker?.CastFromHelper(TowerActions[fallOfFaith.TowerSoakers[tower] - 1], at: new Placement(fallOfFaith.Tower(tower), 0f));
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (state.FallOfFaith is null) return;
        var punishment = fallOfFaith.TowersFire ? Actions.UnmitigatedExplosionFire : Actions.UnmitigatedExplosionLightning;
        for (var soakers = 1; soakers <= 4; soakers++)
            AsuMech.Core.Game.Towers.ResolveTower(world, resolved, TowerActions[soakers - 1].ActionId, punishment, soakers);
    }

    public void OnStatusLost(StatusLost lost) => FruPowderMarkTrail.Detonate(world, fatebreaker, lost);

    public MpMessage? BuildReplayStateMessage()
        => LastState is not { } s ? null : new FruP1FatebreakerAiReplayStateMessage((int)s.Practice,
            s.UtopianSky is { } u ? new(u.CyclonicFire, u.UtopianFire, u.SafeAxis, u.ActiveImages.ToArray()) : null,
            s.TurnOfTheHeavens is { } t ? new(t.CyclonicFire, t.HeavensFire, t.FlameWest, t.Tethered.ToArray()) : null,
            s.FallOfFaith is { } f ? new(f.Tethered.ToArray(), f.FaithFire.ToArray(), f.TowersWest, f.TowersFire, f.TowerSoakers.ToArray()) : null);

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not FruP1FatebreakerAiReplayStateMessage msg || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        if (!Enum.IsDefined((P1Practice)msg.Practice)) return null;
        var utopianSkyRolls = msg.UtopianSky is { } u ? UtopianSkyRolls.FromNetworkReplay(u.CyclonicFire, u.UtopianFire, u.SafeAxis, u.ActiveImages) : null;
        var turnOfTheHeavensRolls = msg.TurnOfTheHeavens is { } t ? TurnOfTheHeavensRolls.FromNetworkReplay(t.CyclonicFire, t.HeavensFire, t.FlameWest, t.Tethered) : null;
        var fallOfFaithRolls = msg.FallOfFaith is { } f ? FallOfFaithRolls.FromNetworkReplay(f.Tethered, f.FaithFire, f.TowersWest, f.TowersFire, f.TowerSoakers) : null;
        var shadowState = new FruP1FatebreakerState((P1Practice)msg.Practice, utopianSkyRolls, turnOfTheHeavensRolls, fallOfFaithRolls);
        if (shadowState.Plays(P1Practice.UtopianSky) != utopianSkyRolls is not null
            || shadowState.Plays(P1Practice.TurnOfTheHeavens) != turnOfTheHeavensRolls is not null
            || shadowState.Plays(P1Practice.FallOfFaith) != fallOfFaithRolls is not null) return null;
        ((IScenarioAi<FruP1FatebreakerState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }
}
