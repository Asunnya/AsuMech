using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.EnemyActions;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Map;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P5Pandora.FruP5PandoraState;
using static AsuMech.Scenarios.Fru.P5Pandora.FruP5PandoraState.FulgentBladeRolls;
using static AsuMech.Scenarios.Fru.P5Pandora.FruP5PandoraState.ParadiseRegainedRolls;
using Actions = AsuMech.Scenarios.Fru.FruActions;

namespace AsuMech.Scenarios.Fru.P5Pandora;

// Pandora from her arrival to Paradise Lost, on one clock that starts as she turns targetable. A
// practice plays one mechanic alone from where the phase has it. She never leaves the centre.
public sealed class FruP5PandoraScenario : ISectionedScenario, IMultiplayerReplayable
{
    public string Name => "Pandora";
    public IPhase Phase => FruZone.P5;
    public bool SupportsMultiplayer => true;
    // The exalines and the enrage need nobody else; the towers, the line stacks and the limit break do.
    public bool SupportsSolo => settingsWindow.Overrides.Practice
        is FruP5Practice.FulgentBlade or FruP5Practice.FulgentBlade2 or FruP5Practice.FulgentBlade3 or FruP5Practice.ParadiseLost;

    public IReadOnlyList<IScenarioAi> AiStrats { get; } = [FruP5PandoraAi.Na(), FruP5PandoraAi.JpMana(), FruP5PandoraAi.EuLpdu(), FruP5PandoraAi.Kr()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;

    public IReadOnlyList<ScenarioSection> Sections { get; } = FruP5PandoraPractice.All.Select(e => new ScenarioSection(e.Label, e.Covers)).ToList();

    public int SelectedSection
    {
        get => (int)settingsWindow.Overrides.Practice;
        set => settingsWindow.Overrides.Practice = (FruP5Practice)value;
    }

    public float BgmSecondsAtStart => Practiced.Start + 11.84f;

    private readonly FruP5PandoraSettingsWindow settingsWindow = new();
    private FruP5PracticeEntry Practiced => FruP5PandoraPractice.Of(settingsWindow.Overrides.Practice);

    private const float HandOverSeconds = 0.5f;
    private const float LimitBreakBars = 3f;
    // The gauge fills as the cast on her own bar ends, a little past halfway through the enrage.
    private const float EnrageLimitBreakAt = 262.96f;
    private const float AutoAttackLandsAfter = 0.71f;

    private static readonly float[] AutoAttacks =
    [
        3.12f, 14.41f, 17.53f, 20.7f, 23.82f, 26.99f, 41.29f, 66.18f, 69.34f, 93.97f, 97.13f,
        127.65f, 130.82f, 133.94f, 137.07f, 140.2f, 154.47f, 157.64f, 205.96f,
        218.25f, 221.41f, 224.58f, 227.74f, 230.86f, 245.17f, 248.34f,
    ];

    private static readonly FruBattleTalk[] BattleTalk =
    [
        new(1.02f, 0x24, BNpcNameId.Pandora),
        new(42.36f, 0x23, BNpcNameId.Pandora),
        new(48.38f, 0x27, RyneBattleTalk),
        new(53.43f, 0x28, GaiaBattleTalk),
        new(90.63f, 0x29, GaiaBattleTalk),
        new(95.66f, 0x2A, RyneBattleTalk),
        new(101.19f, 0x22, BNpcNameId.Pandora),
        new(108.19f, 0x26, BNpcNameId.Pandora),
        new(133.85f, 0x2B, RyneBattleTalk),
        new(138.86f, 0x2C, GaiaBattleTalk),
        new(145.87f, 0x25, BNpcNameId.Pandora),
        new(233.94f, 0x2D, GaiaBattleTalk),
        new(238.98f, 0x2E, RyneBattleTalk),
        new(243.97f, 0x2F, BNpcNameId.Pandora),
        new(250.43f, 0x30, BNpcNameId.Pandora),
        new(255.97f, 0x31, GaiaBattleTalk),
        new(261f, 0x32, RyneBattleTalk),
    ];

    private const uint ClosingBattleTalk = 0x3583;
    private const uint NoActor = 0xE0000000;

    private const uint SeamAppearState = 1;
    private const uint SeamAppearMask = 0x2;
    private const uint SeamArmState = 32;
    private const uint SeamArmMask = 0x10;
    private const uint SeamFireState = 4;
    private const uint SeamFireMask = 0x8;
    private const uint SeamArg2Base = 0x40;

    private SimWorld world = null!;
    private FruP5PandoraState state = null!;
    // Polled by the multiplayer host; null until Run has rolled it.
    public FruP5PandoraState? LastState { get; private set; }
    private bool solo;
    private SimEnemy? pandora;
    // Whose she is: the main tank's until someone provokes her.
    private PartyRole enmity;
    private readonly SimEventObject?[,] seams = new SimEventObject?[GroupCount, SeamsPerGroup];
    private readonly MapEffectTower?[] towers = new MapEffectTower?[3];
    private SimTether? wingTether;
    // Her facing is held from the Wings cast until the wings fold, and through Polarizing Strikes.
    private bool facingHeld;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP5PandoraState(world.Rng, settingsWindow.Overrides);
        LastState = state;
        solo = selectedAi is null;
        pandora = null;
        enmity = PartyRole.MainTank;
        wingTether = null;
        facingHeld = false;
        Array.Clear(seams);
        Array.Clear(towers);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP5PandoraState>)AiStrats[idx]).Run(state, world);

        At(Practiced.Start, SpawnPandora);
        foreach (var swing in AutoAttacks) At(swing, AutoAttack);
        foreach (var talk in BattleTalk) At(talk.At, () => talk.Say(world, pandora));

        for (var pass = 0; pass < FulgentBladePasses; pass++)
            if (state.FulgentBlade[pass] is { } blade) FulgentBlade(blade);
        for (var pass = 0; pass < ParadiseRegainedPasses; pass++)
            if (state.ParadiseRegained[pass] is { } paradise) ParadiseRegained(paradise);

        if (state.Plays(FruP5Practice.PandorasBox))
        {
            At(PandorasBoxAt, () => pandora?.Cast(Actions.PandorasBox));
            At(114.31f, () => world.Map.AddEffect(MapEffect.PandorasBoxOpens, MapEffect.PandoraArena));
            // The second half of the change lands inside Fulgent Blade II, which played alone has no first half.
            if (state.Practice == FruP5Practice.WholePhase)
                world.Events.Add(119.39f, () => world.Map.AddEffect(MapEffect.PandorasBoxOpened, MapEffect.PandoraArena));
        }

        // The enrage runs 21.2s, under the 11.7s cast on her own bar.
        At(ParadiseLostAt, () => pandora?.Cast(ActionId.ParadiseLost, animationLock: 3.1f));
        if (state.PlayOutEnrage)
            At(ParadiseLostAt, () => pandora?.CastFromHelper(Actions.ParadiseLostEnrage, at: new Placement(Vector3.Zero, MathF.PI)));
        else
        {
            At(267.73f, () => world.Map.DirectorUpdate(0x80000027U, 0x33U, 0x2U, ClosingBattleTalk, NoActor));
            At(271.6f, () => pandora?.Defeat());
        }

        At(FruP5PandoraPractice.RunEnd(state.Practice) - HandOverSeconds, () => { });

        world.Events.Advance(Practiced.Start);
    }

    private void At(float time, Action action)
    {
        if (FruP5PandoraPractice.Covers(state.Practice, time)) world.Events.Add(time, action);
    }

    // Host and peer alike: each client fakes the gauge for its own player.
    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        if (settingsWindow.Overrides.Practice is FruP5Practice.WholePhase or FruP5Practice.PandorasBox)
            instanceWorld.Events.Add(-instanceWorld.Events.Elapsed, () => instanceWorld.Party.LimitBreak.Set(LimitBreakBars));
        if (FruP5PandoraPractice.Covers(settingsWindow.Overrides.Practice, EnrageLimitBreakAt))
            instanceWorld.Events.Add(EnrageLimitBreakAt - Practiced.Start, () => instanceWorld.Party.LimitBreak.Set(LimitBreakBars));
    }

    public void Tick(float delta, float elapsed)
    {
        foreach (var tower in towers) tower?.Tick(world.Party);
    }

    public void OnActionResolved(ActionResolved resolved)
        => Towers.ResolveTower(world, resolved, ActionId.ParadiseTowerExplosion, Actions.ParadiseTowerFailure, minSoakers: 2);

    // -- Pandora --

    private void SpawnPandora()
    {
        pandora = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Pandora,
            NameId: BNpcNameId.Pandora,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            LayoutId: LayoutId.PandoraP5));
        if (pandora is null) return;
        pandora.Provoked += TakeEnmity;
        TurnToHerTank();
    }

    private void TakeEnmity(SimCharacter by)
    {
        if (by is not ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } tank) return;
        enmity = tank.Role;
        TurnToHerTank();
    }

    private SimCharacter? Tank()
    {
        if (world.Party.Get(enmity) is { } holder && holder.IsAlive()) return holder;
        return OtherTank();
    }

    private SimCharacter? OtherTank()
    {
        var other = enmity == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
        return world.Party.Get(other) is { } next && next.IsAlive() ? next : null;
    }

    private void TurnToHerTank()
    {
        if (facingHeld) return;
        pandora?.SetTarget(Tank(), follow: false);
        pandora?.KeepFacing(Tank());
    }

    // Her swing lands on her tank and on the other tank alike; the hitting helpers stand on her,
    // facing her way.
    private void AutoAttack()
    {
        if (pandora is not { IsActive: true, Dead: false, Targetable: true, IsCasting: false } boss) return;
        boss.Cast(ActionId.PandoraAttack, animationLock: 0.2f);
        world.Events.Add(AutoAttackLandsAfter, () =>
        {
            var first = Tank();
            if (first is not null) pandora?.CastFromHelper(Actions.PandoraAutoAttack, first);
            if (OtherTank() is { } second && second != first) pandora?.CastFromHelper(Actions.PandoraAutoAttack, second);
        });
    }

    // -- Fulgent Blade --

    private void FulgentBlade(FulgentBladeRolls blade)
    {
        At(blade.CastAt, () => pandora?.Cast(Actions.FulgentBlade));
        At(blade.CastAt, () => SpawnSeams(blade));
        At(blade.SeamsAppearAt, () => BeatAllSeams(SeamAppearState, SeamAppearMask));
        for (var group = 0; group < GroupCount; group++)
        {
            var g = group;
            At(blade.SeamsArmAt(g), () => BeatSeams(g, SeamArmState, SeamArmMask));
            At(blade.StripsStartAt(g), () => StartStrips(blade, g));
            At(blade.SeamsFireAt(g), () => BeatSeams(g, SeamFireState, SeamFireMask));
            At(blade.SeamsLeaveAt(g), () => RemoveSeams(g));
            for (var hit = 1; hit < MaxHitCount; hit++)
            {
                var h = hit;
                At(blade.HitAt(g, h), () => RollStrips(blade, g, h));
            }
        }
        At(blade.AkhMornCastAt, () => pandora?.Cast(ActionId.AkhMornPandora, animationLock: 3.1f));
        // TODO: solo has nobody to share the light-party stacks with; spawning support bots
        // mid-run isn't possible, so solo practice ends with the exalines.
        if (!solo) At(blade.AkhMornTargetsAt, () => AkhMornOnLightParties(blade));
    }

    private void SpawnSeams(FulgentBladeRolls blade)
    {
        for (var group = 0; group < GroupCount; group++)
            for (var seam = 0; seam < SeamsPerGroup; seam++)
                seams[group, seam] = world.SpawnEventObject(new EventObjectSpawnConfig
                {
                    EObjId = EObjId.ExalineSeam,
                    Placement = blade.Seam(group, seam),
                    EventId = DirectorEventId,
                    TargetableStatus = 5,
                    TimelineState = 4,
                    Arg2 = (SeamArg2Base + (uint)(group * SeamsPerGroup + seam)) << 16 | 3,
                });
    }

    private void BeatAllSeams(uint beatState, uint mask)
    {
        for (var group = 0; group < GroupCount; group++)
            BeatSeams(group, beatState, mask);
    }

    private void BeatSeams(int group, uint beatState, uint mask)
    {
        for (var seam = 0; seam < SeamsPerGroup; seam++)
            seams[group, seam]?.PlayBeat(beatState, mask);
    }

    private void RemoveSeams(int group)
    {
        for (var seam = 0; seam < SeamsPerGroup; seam++)
        {
            seams[group, seam]?.Despawn();
            seams[group, seam] = null;
        }
    }

    private void StartStrips(FulgentBladeRolls blade, int group)
    {
        for (var seam = 0; seam < SeamsPerGroup; seam++)
        {
            pandora?.CastFromHelper(Actions.PathOfDarknessFirst, at: blade.Strip(group, seam, false, 0)!.Value);
            pandora?.CastFromHelper(Actions.PathOfLightFirst, at: blade.Strip(group, seam, true, 0)!.Value);
        }
    }

    private void RollStrips(FulgentBladeRolls blade, int group, int hit)
    {
        for (var seam = 0; seam < SeamsPerGroup; seam++)
            for (var light = 0; light < 2; light++)
            {
                if (blade.Strip(group, seam, light == 1, hit) is not { } placement) continue;
                pandora?.CastFromHelper(light == 1 ? Actions.PathOfLightRest : Actions.PathOfDarknessRest, at: placement);
            }
    }

    // As the bar ends: one random member of the four furthest to Pandora's left, and one of the
    // four furthest to her right.
    private void AkhMornOnLightParties(FulgentBladeRolls blade)
    {
        if (pandora is not { } boss) return;
        var byBearing = world.Party.Find.ByBearing(boss.Placement());
        if (byBearing.Count == 0) return;
        var half = Math.Min(4, byBearing.Count);
        var right = byBearing[Math.Min(blade.AkhMornRightPick, half - 1)];
        var left = byBearing[byBearing.Count - 1 - Math.Min(blade.AkhMornLeftPick, half - 1)];
        world.Events.Add(blade.AkhMornAt - blade.AkhMornTargetsAt, () =>
        {
            pandora?.CastFromHelper(Actions.AkhMornPandoraLeft, left);
            pandora?.CastFromHelper(Actions.AkhMornPandoraRight, right);
        });
    }

    // -- Paradise Regained --

    private void ParadiseRegained(ParadiseRegainedRolls paradise)
    {
        // Per round: where the light and the dark line point, from the center.
        var lineAims = new (float Light, float Dark)?[4];
        SimCharacter? heldHerAsTheWingsCastBegan = null;

        At(paradise.CastAt, () => pandora?.Cast(ActionId.ParadiseRegained, animationLock: 3.1f));
        for (var tower = 0; tower < 3; tower++)
        {
            var t = tower;
            At(paradise.TowerShowAt(t), () => ShowTower(paradise, t));
            At(paradise.TowerHitAt(t), () => ResolveTower(paradise, t));
        }
        At(paradise.WingsCastAt, () =>
        {
            facingHeld = true;
            heldHerAsTheWingsCastBegan = Tank();
            pandora?.KeepFacing(null);
            pandora?.SetModelState(4);
            TetherWingBait(paradise, 0);
            pandora?.Cast(paradise.DarkFirst ? ActionId.WingsDarkThenLight : ActionId.WingsLightThenDark, animationLock: 0.2f);
        });
        At(paradise.WingTargetedAt, TargetWingBait);
        At(paradise.SecondWingTetherAt, () => TetherWingBait(paradise, 1));
        for (var wing = 0; wing < 2; wing++)
        {
            var w = wing;
            At(paradise.WingCleaveAt(w), () => WingCleave(paradise, w, w == 0 && heldHerAsTheWingsCastBegan is { } first && first.IsAlive() ? first : Tank()));
            At(paradise.WingBusterAt(w), () => WingBuster(paradise, w));
        }
        At(paradise.WingsFoldAt, () =>
        {
            facingHeld = false;
            pandora?.SetModelState(0);
            wingTether?.Despawn();
            TurnToHerTank();
        });

        At(paradise.PolarizingStrikesAt, () => 
        {
            facingHeld = true;
            pandora?.KeepFacing(null);
            pandora?.Cast(ActionId.PolarizingStrikes, animationLock: 2.1f);
        });
        At(paradise.EchoAt(3) + 0.5f, () =>
        {
            facingHeld = false;
            TurnToHerTank();
        });
        for (var round = 0; round < 4; round++)
        {
            var r = round;
            At(paradise.LinesAt(r) - 0.1f, () => lineAims[r] = AimLines());
            At(paradise.LinesAt(r), () => CastLines(lineAims[r], Actions.CruelPathOfLight, Actions.CruelPathOfDarkness));
            if (r < 3) At(paradise.PathsCastAt(r), () => pandora?.Cast(ActionId.PolarizingPaths, animationLock: 2.1f));
            At(paradise.EchoAt(r), () => CastLines(lineAims[r], Actions.CruelPathOfLightEcho, Actions.CruelPathOfDarknessEcho));
        }
    }

    private void ShowTower(ParadiseRegainedRolls paradise, int tower)
    {
        var slot = paradise.TowerSlot(tower);
        world.Map.AddEffect(MapEffect.TowerShow, slot);
        world.Map.AddEffect(MapEffect.TowerBase, (byte)(slot - MapEffect.ParadiseFirstTower + MapEffect.ParadiseFirstTowerBase));
        towers[tower] = new MapEffectTower(world.Map, slot, paradise.TowerPosition(tower), TowerRadius, MapEffect.TowerOccupied[..2], MapEffect.DarklitTowerEmpty);
    }

    private void ResolveTower(ParadiseRegainedRolls paradise, int tower)
    {
        towers[tower] = null;
        world.Map.AddEffect(MapEffect.TowerHide, paradise.TowerSlot(tower));
        pandora?.CastFromHelper(Actions.ParadiseTowerExplosion, at: new Placement(paradise.TowerPosition(tower), 0f).Face(Vector3.Zero));
    }

    // The buster goes to whoever the tether holds: the nearest player for dark, the farthest for light.
    private void TetherWingBait(ParadiseRegainedRolls paradise, int wing)
    {
        wingTether?.Despawn();
        wingTether = paradise.IsDark(wing)
            ? world.Tether(pandora, End.ClosestPlayer(), TetherId.WingsDark)
            : world.Tether(pandora, End.FarthestPlayer(), TetherId.WingsLight);
    }

    private void TargetWingBait()
    {
        if (wingTether?.B is { } bait) pandora?.SetTarget(bait, follow: false);
    }

    // The first wing cleaves at whoever held her as the cast began, so a provoke during the cast
    // only takes the second.
    private void WingCleave(ParadiseRegainedRolls paradise, int wing, SimCharacter? target)
    {
        if (target is not null) pandora?.Face(target);
        pandora?.Cast(paradise.IsDark(wing) ? Actions.WingsCleaveDark : Actions.WingsCleaveLight);
    }

    private void WingBuster(ParadiseRegainedRolls paradise, int wing)
    {
        if (wingTether?.B is not { } bait) return;
        pandora?.CastFromHelper(paradise.IsDark(wing) ? Actions.WingsBusterDark : Actions.WingsBusterLight, bait,
            at: new Placement(Vector3.Zero, MathF.PI));
    }

    private (float Light, float Dark)? AimLines()
    {
        if (pandora is not { } boss) return null;
        var nearest = world.Party.ActiveMembers().OrderBy(m => Vector3.DistanceSquared(m.Position, boss.Position)).Take(2).ToList();
        if (nearest.Count < 2) return null;
        var right = new Vector3(MathF.Cos(boss.Rotation), 0f, -MathF.Sin(boss.Rotation));
        var (light, dark) = Vector3.Dot(nearest[0].Position - nearest[1].Position, right) > 0f
            ? (nearest[0], nearest[1])
            : (nearest[1], nearest[0]);
        return (FromCenter(light), FromCenter(dark));
    }

    private static float FromCenter(SimCharacter bait) => new Placement(Vector3.Zero, 0f).Face(bait.Position).Rotation;

    // The echo repeats each line where it went, still turned to its bait.
    private void CastLines((float Light, float Dark)? aim, EnemyAction light, EnemyAction dark)
    {
        if (aim is not { } lines) return;
        pandora?.CastFromHelper(light, at: new Placement(Vector3.Zero, lines.Light));
        pandora?.CastFromHelper(dark, at: new Placement(Vector3.Zero, lines.Dark));
    }

    public MpMessage? BuildReplayStateMessage()
        => LastState is { } s
            ? new FruP5PandoraAiReplayStateMessage((int)s.Practice,
                s.FulgentBlade.Select(b => b is null ? null : new FruP5FulgentBladeRolls(b.PositionIndex, b.RotationIndex, b.Mirrored)).ToArray(),
                s.ParadiseRegained.Select(p => p is null ? null : new FruP5ParadiseRegainedRolls(p.Rotation, p.DarkFirst)).ToArray(),
                s.LimitBreakTank)
            : null;

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not FruP5PandoraAiReplayStateMessage msg || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        if (!Enum.IsDefined(typeof(FruP5Practice), msg.Practice)) return null;
        if (msg.FulgentBlades is not { Length: FulgentBladePasses } blades || msg.ParadiseRegained is not { Length: ParadiseRegainedPasses } paradises) return null;
        var practice = (FruP5Practice)msg.Practice;
        var shadowBlades = new FulgentBladeRolls?[FulgentBladePasses];
        for (var pass = 0; pass < FulgentBladePasses; pass++)
        {
            if (blades[pass] is not { } b) continue;
            if ((shadowBlades[pass] = FulgentBladeRolls.FromNetworkReplay(pass, b.PositionIndex, b.RotationIndex, b.Mirrored)) is null) return null;
        }
        var shadowParadises = new ParadiseRegainedRolls?[ParadiseRegainedPasses];
        for (var pass = 0; pass < ParadiseRegainedPasses; pass++)
        {
            if (paradises[pass] is not { } p) continue;
            if ((shadowParadises[pass] = ParadiseRegainedRolls.FromNetworkReplay(pass, p.Rotation, p.DarkFirst)) is null) return null;
        }
        if (msg.LimitBreakTank is not (null or PartyRole.MainTank or PartyRole.OffTank)) return null;
        var shadowState = new FruP5PandoraState(practice, shadowBlades, shadowParadises, msg.LimitBreakTank);
        ((IScenarioAi<FruP5PandoraState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }
}
