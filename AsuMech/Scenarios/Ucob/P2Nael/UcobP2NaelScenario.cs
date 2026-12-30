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
using AsuMech.Scenarios.Legacy;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using static AsuMech.Scenarios.Ucob.UcobConstants;
using Actions = AsuMech.Scenarios.Ucob.UcobActions;
using State = AsuMech.Scenarios.Ucob.P2Nael.UcobP2NaelState;

namespace AsuMech.Scenarios.Ucob.P2Nael;

// Nael deus Darnus from Heavensfall to the Ravensbeak that ends the dragons' elements. Pushed, she
// leaves with her dragons, as a clear does; not pushed, the divebombs follow. Her HP is not
// simulated. She chases the main tank throughout.
public sealed class UcobP2NaelScenario : ISectionedScenario, IMultiplayerReplayable
{
    public string Name => "Nael deus Darnus";
    public IPhase Phase => UcobZone.P2;
    public bool SupportsMultiplayer => true;
    // The strat reads who still holds Doom, and for how long.
    public bool MirrorsHostStatuses => true;

    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobP2NaelAi(), new UcobP2NaelTuuflessAi(), new UcobP2NaelKrAi()];

    private readonly UcobP2NaelSettingsWindow settingsWindow = new();
    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;

    public IReadOnlyList<ScenarioSection> Sections { get; } =
    [
        new("Push (clear)", "Heavensfall to Ravensbeak; the party kills Nael's phase and she leaves."),
        new("No push (divebombs)", "Heavensfall to Ravensbeak, then the three divebombs and the Fleeting light quote."),
        new("Divebombs only", "The same end, starting just before that Ravensbeak."),
    ];

    public int SelectedSection
    {
        get => (int)settingsWindow.Overrides.Push;
        set => settingsWindow.Overrides.Push = (NaelPush)value;
    }

    public float BgmSecondsAtStart => settingsWindow.Overrides.Push == NaelPush.DivebombsOnly ? DivebombsStart : 0f;

    public const float Heavensfall = 8.41f;
    // The centre sword's steps down through the opener, each an (old, new) timeline pair.
    public static readonly (float At, uint From, uint To)[] SwordSinks =
    [
        (8.32f, 0x4, 0x8), (8.81f, 0x10, 0x20), (12.34f, 0x40, 0x80), (14.13f, 0x100, 0x200),
        (15.93f, 0x400, 0x800), (17.72f, 0x1000, 0x2000), (19.51f, 0x4000, 0x8000),
    ];
    public static readonly float[] ThermionicBurstCasts = [12.39f, 16.55f];
    public const float ThermionicBurstCastSeconds = 3f;
    public static readonly float[] MeteorStreams = [13.95f, 17.18f];
    public const float DalamudDive = 19.95f;
    public static readonly float[] ClawStarts = [22.10f, 58.68f, 94.96f];
    private const float ClawInterval = 0.805f;
    public const float DragonsArrive = 28.33f;
    public const float BahamutsFavor = 28.18f;
    public static readonly float[] ThunderMarks = [38.18f, 63.33f, 82.48f, 109.62f];
    public const float ThunderstruckAfterMark = 1.03f;
    public const float ThunderstruckSeconds = 5.09f;
    public static readonly float[] Quotes = [38.81f, 66.81f, 99.81f];
    public static readonly float[][] QuoteMoves = [[44.43f, 47.52f], [72.82f, 75.86f], [106.17f, 109.22f]];
    // With her next auto-attack.
    public const float NaelResumesAfterLastMove = 3f;
    public static readonly float[] IceHits =
    [
        41.22f, 43.27f, 45.32f, 47.38f, 56.53f, 58.59f, 60.64f, 62.70f,
        82.84f, 84.90f, 86.96f, 89.02f, 104.16f, 106.22f, 108.28f, 110.34f,
        118.47f, 119.59f, 120.70f, 121.82f, 122.94f, 124.06f, 125.17f, 126.29f,
    ];
    public static readonly float[] FireTethers = [45.10f, 60.24f, 86.38f, 107.52f];
    public const float FireballAfterTether = 5.10f;
    public static readonly float[][] WingsCasts = [[48.19f, 52.34f], [76.49f, 80.65f, 84.81f], [112.93f, 117.09f, 121.24f]];
    public const float WingsCastSeconds = 2.99f;
    public const float CleanseAppears = 0.5f;
    private const float CleanseLasts = 11.3f;
    // A taken circle stays up a moment, so it's seen before it goes.
    private const float CleanseFadesAfterTaken = 1.6f;
    private const float CleanseGoneAfterTaken = 3.1f;
    public static readonly float[] Deathstorms = [48.19f, 77.34f, 113.47f];
    public const float DoomAfterDeathstorm = 1.03f;
    public const float RavensbeakCast = 130.45f;
    // It lands a moment after its cast bar fills.
    public const float RavensbeakLands = 3.99f;
    public const float NaelUntargetable = 136.79f;
    public const float LeaveAnimations = 136.88f;
    public const float DragonsLeave = 138.97f;
    public const float End = 139.38f;

    public const float CauterizeCastSeconds = 4f;
    public const float HypernovaPuddleAppears = 1.08f;
    // It burns from 3.2s after the drop, a while after it shows.
    public const float HypernovaPuddleHurts = 3.2f;
    public const float HypernovaPuddleLasts = 11.7f;

    // After the last Iceball.
    public const float DivebombsStart = 126.4f;
    // Where she stands as they start.
    public static readonly Vector2 DivebombsNaelSpot = new(0f, -4f);

    // The fourth quote and the first marker come 5.2s after Ravensbeak lands; a dragon locks its line as
    // it starts its cast.
    public const float DivebombQuoteAt = 139.61f;
    public static readonly float[] DivebombMarkers = [139.61f, 143.62f, 147.63f];
    public static readonly float[] Hypernovas = [144.90f, 146.46f, 148.13f, 149.69f];
    public static readonly float[] DivebombLocks = [146.90f, 150.95f, 154.90f];
    // UNVERIFIED: when she leaves for the dive.
    public const float NaelLeavesForTheDive = 151.35f;
    private const float NaelGone = 153.35f;
    public const float DivebombQuoteFirstMove = 154.38f;
    // Meteor Stream's dive follows it later than Dalamud Dive's beam follows the dive.
    public static float DivebombQuoteSecondMove(NaelQuote quote) => DivebombQuoteFirstMove + (quote.First == NaelMove.MeteorStream ? 3.15f : 2.3f);
    public const float DivebombClaw = 161.76f;
    // The fifth and sixth quotes that come before it are left out.
    public const float FinalRavensbeakCast = 165.85f;
    public const float DivebombsEnd = 171.35f;

    // Checked just before the status itself runs out and is gone.
    private const float DoomCheckLead = 0.05f;
    private const float SwordAttaches = 1f;
    private const float EffectCarrierLinger = 3f;
    // Meteor Streams and Chain Lightning splashes; the zone's pool casts everything else.
    private const int HelperPoolSize = 8;

    private SimWorld world = null!;
    private SimParty party = null!;
    private DamageSolver damage = null!;
    private State state = null!;
    private SimEnemy? nael;
    private SimEnemy? firehorn;
    private SimEnemy? thunderwing;
    private SimEnemy? tail;
    private readonly List<SimEnemy> spawned = [];
    private readonly Queue<SimEnemy> helperPool = [];
    private readonly List<SimEventObject> eobjs = [];
    private readonly List<(Vector2 At, SimEventObject? EObj, float Until)> cleanses = [];
    private readonly List<(Vector2 At, float HurtsAt, float Until)> hypernovaPuddles = [];
    private readonly List<SimEnemy?> dragons = [];
    private IReadOnlyList<Waymark> waymarks = [];
    private UcobNaelChase chase = null!;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        damage = new DamageSolver(party);
        state = new State(world.Rng, settingsWindow.Overrides);
        spawned.Clear();
        helperPool.Clear();
        eobjs.Clear();
        cleanses.Clear();
        hypernovaPuddles.Clear();
        dragons.Clear();
        nael = null;
        chase = new UcobNaelChase(() => nael, () => party.Get(TankNaelHolds(world.Events.Elapsed)));

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<State>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, () => world.EnforceArenaBoundary(Geometry.P1ArenaRadius, "Fell into the death wall"));
        waymarks = UcobMarkers.Of(AiStrats, selectedAi).Waymarks;
        world.Events.Add(0f, () => world.PlaceWaymarks(waymarks));
        world.Events.Add(0f, SpawnNael);
        world.Events.Add(0f, FillHelperPool);

        foreach (var (at, from, to) in SwordSinks)
            world.Events.Add(at, () => UcobZone.DalamudSword?.PlayBeat(from, to));
        world.Events.Add(Heavensfall, HeavensfallHit);
        for (var i = 0; i < ThermionicBurstCasts.Length; i++)
        {
            var offset = i * MathF.PI / 8f;
            world.Events.Add(ThermionicBurstCasts[i], () => CastThermionicBursts(offset));
        }
        for (var i = 0; i < MeteorStreams.Length; i++)
        {
            var targets = state.MeteorOrder.Skip(4 * i).Take(4).ToList();
            world.Events.Add(MeteorStreams[i], () => MeteorStream(targets));
        }
        world.Events.Add(DalamudDive, () => DalamudDiveHit(party.Get(state.OpeningTank)));
        foreach (var start in ClawStarts)
            for (var hit = 0; hit < 5; hit++)
                world.Events.Add(start + hit * ClawInterval, () => BahamutsClaw(TankNaelHolds(world.Events.Elapsed)));
        world.Events.Add(DragonsArrive, SpawnDragons);
        if (state.OpeningTank != PartyRole.MainTank) world.Events.Add(BahamutsFavor, () => chase.Chase());
        world.Events.Add(BahamutsFavor, () => CastSelf(nael, ActionId.BahamutsFavor, 2.7f));

        for (var i = 0; i < ThunderMarks.Length; i++)
        {
            var targets = state.ThunderTargets[i];
            world.Events.Add(ThunderMarks[i], () => MarkThunderstruck(targets));
            world.Events.Add(ThunderMarks[i] + ThunderstruckAfterMark + ThunderstruckSeconds, () => ThunderstruckSplash(targets));
        }

        var beams = 0;
        for (var i = 0; i < Quotes.Length; i++)
        {
            var quote = state.Quotes[i];
            world.Events.Add(Quotes[i], () =>
            {
                UcobNaelQuotes.Say(world, nael, quote.YellRow, quote.Text);
                chase.Hold();
            });
            world.Events.Add(QuoteMoves[i][^1] + NaelResumesAfterLastMove, chase.Resume);
            foreach (var (move, at) in new[] { quote.First, quote.Second }.Zip(QuoteMoves[i]))
            {
                var beam = move == NaelMove.ThermionicBeam ? beams++ : -1;
                world.Events.Add(at, () => NaelMoveHit(move, beam));
            }
        }

        for (var i = 0; i < IceHits.Length; i++)
        {
            var target = state.IceOrder[i % state.IceOrder.Count];
            world.Events.Add(IceHits[i], () => Iceball(target));
        }
        for (var i = 0; i < FireTethers.Length; i++)
        {
            var target = state.FireTargets[i];
            SimTether? tether = null;
            world.Events.Add(FireTethers[i], () => tether = TetherFire(target));
            world.Events.Add(FireTethers[i] + FireballAfterTether, () =>
            {
                tether?.Despawn();
                DragonFireball(target);
            });
        }
        for (var set = 0; set < WingsCasts.Length; set++)
        {
            for (var i = 0; i < WingsCasts[set].Length; i++)
            {
                var target = state.WingsTargets[set][i];
                Vector2? at = null;
                world.Events.Add(WingsCasts[set][i], () => at = CastWings(target));
                world.Events.Add(WingsCasts[set][i] + WingsCastSeconds, () => { if (at is { } spot) Wings(spot); });
            }
            var dooms = state.DoomTargets[set];
            var seconds = State.DoomSeconds[set];
            world.Events.Add(Deathstorms[set], () => Deathstorm(dooms));
            world.Events.Add(Deathstorms[set] + DoomAfterDeathstorm, () => Doom(dooms, seconds));
        }

        world.Events.Add(RavensbeakCast, () => UcobNaelAttacks.CastRavensbeak(nael, party.Get(PartyRole.MainTank)));
        world.Events.Add(RavensbeakCast + RavensbeakLands, () => UcobNaelAttacks.Ravensbeak(damage, nael, party.Get(PartyRole.MainTank)));
        if (state.HasDivebombs)
        {
            ScheduleDivebombs();
            if (state.Push == NaelPush.DivebombsOnly) StartAtTheDivebombs();
            return;
        }
        world.Events.Add(NaelUntargetable, () =>
        {
            chase.Stop();
            nael?.SetTargetable(false);
        });
        world.Events.Add(LeaveAnimations, PlayLeaveAnimations);
        world.Events.Add(DragonsLeave, DespawnDragons);
        world.Events.Add(End, DespawnAll);
    }

    private void StartAtTheDivebombs()
    {
        world.Events.KeepWindow(DivebombsStart, DivebombsEnd);
        UcobZone.RaiseTheDeathWall(world);
        world.Events.Add(0f, () => world.EnforceArenaBoundary(Geometry.P1ArenaRadius, "Fell into the death wall"));
        world.Events.Add(0f, () => world.PlaceWaymarks(waymarks));
        world.Events.Add(0f, FillHelperPool);
        world.Events.Add(0f, SpawnDragons);
        world.Events.Add(0f, () =>
        {
            SpawnNael();
            nael?.SetPosition(new Placement(ToWorld(DivebombsNaelSpot), 0f));
            nael?.SetVisible(true);
            nael?.SetTargetable(true);
            chase.Chase();
        });
        var (_, from, to) = SwordSinks[^1];
        world.Events.Add(SwordAttaches, () => UcobZone.DalamudSword?.PlayBeat(from, to));
    }

    private void ScheduleDivebombs()
    {
        world.Events.Add(DivebombQuoteAt, () => UcobNaelQuotes.Say(world, nael, state.DivebombQuote.YellRow, state.DivebombQuote.Text));
        for (var i = 0; i < State.Divebombs; i++)
        {
            var target = state.DivebombTargets[i];
            var slots = state.DiveDragons[i];
            List<(int Slot, Vector2 From, Vector2 Along)> aims = [];
            world.Events.Add(DivebombMarkers[i], () => { if (party.Get(target) is { } member && member.IsAlive()) member.AttachLockonVfx(LockonId.Divebomb); });
            world.Events.Add(DivebombLocks[i], () => aims = LockCauterize(slots, target));
            world.Events.Add(DivebombLocks[i] + CauterizeCastSeconds, () => Cauterize(aims));
        }
        for (var i = 0; i < Hypernovas.Length; i++)
        {
            var target = state.DivebombTargets[i / 2];
            world.Events.Add(Hypernovas[i], () => Hypernova(target));
        }
        world.Events.Add(NaelLeavesForTheDive, () =>
        {
            chase.Stop();
            nael?.SetTargetable(false);
            nael?.PlayActionTimeline(TimelineId.NaelLeaves);
        });
        world.Events.Add(NaelGone, () => nael?.SetVisible(false));
        var quote = state.DivebombQuote;
        world.Events.Add(DivebombQuoteFirstMove, () => DivebombQuoteMove(quote.First));
        world.Events.Add(DivebombQuoteSecondMove(quote), () => DivebombQuoteMove(quote.Second));
        for (var hit = 0; hit < 5; hit++)
            world.Events.Add(DivebombClaw + hit * ClawInterval, () => BahamutsClaw(PartyRole.OffTank));
        world.Events.Add(FinalRavensbeakCast, () => UcobNaelAttacks.CastRavensbeak(nael, party.Get(PartyRole.OffTank)));
        world.Events.Add(FinalRavensbeakCast + RavensbeakLands, () => UcobNaelAttacks.Ravensbeak(damage, nael, party.Get(PartyRole.OffTank)));
        world.Events.Add(DivebombsEnd, DespawnAll);
    }

    public void Tick(float delta, float elapsed)
    {
        if (nael is { IsCasting: false, IsMoving: false } boss && party.Get(TankNaelHolds(world.Events.Elapsed)) is { } tank && tank.IsAlive())
            boss.Face(tank);
        CleanseDooms(world.Events.Elapsed);
        BurnInHypernovaPuddles(world.Events.Elapsed);
    }

    public MpMessage? BuildReplayStateMessage()
        => state is { } s
            ? new UcobP2NaelAiReplayStateMessage(s.Quotes.Select((q, i) => Array.IndexOf(State.QuoteChoices[i], q)).ToArray(), s.FireTargets.ToArray(),
                s.ThunderTargets.Select(t => t.ToArray()).ToArray(), s.DoomTargets.Select(t => t.ToArray()).ToArray(), s.WingsTargets.Select(t => t.ToArray()).ToArray(),
                s.RavenDiveTarget, s.DragonSlots.ToArray(), s.Push, Array.IndexOf(State.DivebombQuoteChoices, s.DivebombQuote), s.DivebombTargets.ToArray(),
                s.DivebombSpreads.ToArray(), s.DivebombStackTarget, s.DivebombBaits)
            : null;

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not UcobP2NaelAiReplayStateMessage msg || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        if (State.FromNetworkReplay(msg.Quotes, msg.FireTargets, msg.ThunderTargets, msg.DoomTargets, msg.WingsTargets, msg.RavenDiveTarget,
                msg.DragonSlots, msg.Push, msg.DivebombQuote, msg.DivebombTargets, msg.DivebombSpreads, msg.DivebombStackTarget, msg.DivebombBaits) is not { } shadowState) return null;
        ((IScenarioAi<State>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        if (shadowState.Push == NaelPush.DivebombsOnly) replayWorld.Events.KeepWindow(DivebombsStart, DivebombsEnd);
        return shadowState;
    }

    private void SpawnNael()
    {
        nael = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.NaelDeusDarnus,
            NameId: BNpcNameId.NaelDeusDarnus,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(new Vector3(0f, 0f, 9f), MathF.PI)));
        if (nael != null) spawned.Add(nael);
    }

    // Through the zone's helpers, so the knockback rides in the ActionEffect the player's client slides from.
    private void HeavensfallHit() => nael?.CastFromHelper(HeavensfallAction, at: new Placement(Vector3.Zero, 0f));

    // Instant: the player's client slides as the ActionEffect lands, so the bots go with it.
    private static readonly EnemyAction HeavensfallAction = Actions.Heavensfall with { Timing = new() { DamageDelay = 0f } };

    // The log's slices land 3s after the cast, sooner than the sheet's cast time.
    private static readonly EnemyAction ThermionicBurstAction = Actions.ThermionicBurst with
    {
        Cast = Actions.ThermionicBurst.Cast with { CastSecondsOverride = ThermionicBurstCastSeconds - CastSpec.ActionEffectOffset },
        DeathExplanation = "stood in a Thermionic Burst slice (stand between the glowing slices)",
    };

    private void CastThermionicBursts(float offset)
    {
        for (var k = 0; k < 8; k++)
            nael?.CastFromHelper(ThermionicBurstAction, at: new Placement(Vector3.Zero, offset + k * MathF.PI / 4f));
    }

    // Anyone two Meteor Streams land on dies; one is survivable.
    private void MeteorStream(IReadOnlyList<PartyRole> targets)
    {
        var struck = targets.Select(r => party.Get(r)).Where(m => m != null && m.IsAlive()).Select(m => m!).ToList();
        var landed = struck.Select(m => Flat(m.Position)).ToList();
        foreach (var member in struck)
            PlayFromHelper(ActionId.MeteorStream, member.Position, member);
        foreach (var member in AliveMembers().ToList())
        {
            var hits = landed.Count(at => Vector2.Distance(Flat(member.Position), at) <= State.MeteorStreamRadius);
            if (hits >= 2) member.Die(ActionId.MeteorStream, "took two Meteor Streams (spread out for them)");
            else if (hits == 1) damage.ApplyDamage(member, 0.4f, ActionId.MeteorStream, "Meteor Stream", lethal: false);
        }
    }

    private void DalamudDiveHit(SimCharacter? tank)
    {
        if (nael is not { } boss || tank == null) return;
        boss.SetPosition(new Placement(tank.Position, boss.Rotation));
        boss.SetVisible(true);
        boss.SetTargetable(true);
        chase.Chase();
        PlayEffect(boss, ActionId.DalamudDive, 1.1f, target: tank.GameObjectId, at: tank.Position, hits: [tank]);
        foreach (var hit in AliveMembers().Where(m => Vector2.Distance(Flat(m.Position), Flat(tank.Position)) <= State.DalamudDiveRadius).ToList())
        {
            if (IsTank(hit)) damage.ApplyDamage(hit, 0.4f, ActionId.DalamudDive, "Dalamud Dive", lethal: false);
            else hit.Die(ActionId.DalamudDive, "stood near the tank Nael dove onto (stay away from Dalamud Dive)");
        }
    }

    private void BahamutsClaw(PartyRole role)
    {
        if (party.Get(role) is not { } tank || !tank.IsAlive()) return;
        PlayEffect(nael, ActionId.BahamutsClaw, 0.6f, target: tank.GameObjectId, hits: [tank]);
        damage.ApplyDamage(tank, 0.08f, ActionId.BahamutsClaw, "Bahamut's Claw", lethal: false);
    }

    private void SpawnDragons()
    {
        var kinds = new (uint Base, uint Name)[]
        {
            (BNpcBaseId.Firehorn, BNpcNameId.Firehorn), (BNpcBaseId.Iceclaw, BNpcNameId.Iceclaw),
            (BNpcBaseId.Thunderwing, BNpcNameId.Thunderwing), (BNpcBaseId.TailOfDarkness, BNpcNameId.TailOfDarkness),
            (BNpcBaseId.FangOfLight, BNpcNameId.FangOfLight),
        };
        dragons.Clear();
        for (var i = 0; i < kinds.Length; i++)
        {
            var at = State.DragonPosition(state.DragonSlots[i]);
            var dragon = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: kinds[i].Base,
                NameId: kinds[i].Name,
                Level: Level,
                Targetable: false,
                EnemyList: EnemyListMode.Never,
                Placement: new Placement(ToWorld(at), MathF.Atan2(-at.X, -at.Y))));
            if (dragon != null) spawned.Add(dragon);
            dragons.Add(dragon);
        }
        firehorn = dragons[0];
        iceclaw = dragons[1];
        thunderwing = dragons[2];
        tail = dragons[3];
        fang = dragons[4];
    }

    private SimEnemy? iceclaw;
    private SimEnemy? fang;

    private void MarkThunderstruck(IReadOnlyList<PartyRole> targets)
    {
        var marked = targets.Select(r => party.Get(r)).Where(m => m != null && m.IsAlive()).Select(m => m!).ToList();
        if (marked.Count > 0) PlayEffect(thunderwing, ActionId.ChainLightning, 1.1f, target: marked[0].GameObjectId, hits: marked);
        foreach (var member in marked)
            world.Events.Add(ThunderstruckAfterMark, () => { if (member.IsAlive()) member.AddStatus(StatusId.Thunderstruck, ThunderstruckSeconds); });
    }

    // Anyone in another holder's splash dies, holders included.
    private void ThunderstruckSplash(IReadOnlyList<PartyRole> targets)
    {
        var holders = targets.Select(r => party.Get(r)).Where(m => m != null && m.IsAlive()).Select(m => m!).ToList();
        foreach (var holder in holders)
        {
            holder.RemoveStatus(StatusId.Thunderstruck);
            PlayFromHelper(ActionId.ChainLightningSplash, holder.Position, holder);
            damage.ApplyDamage(holder, 0.3f, ActionId.ChainLightningSplash, "Thunderstruck", lethal: false);
            foreach (var hit in AliveMembers().Where(m => !ReferenceEquals(m, holder) && Vector2.Distance(Flat(m.Position), Flat(holder.Position)) <= State.ThunderstruckRadius).ToList())
                hit.Die(ActionId.ChainLightningSplash, "caught in a Thunderstruck splash (Thunderstruck players move away from everyone)");
        }
    }

    private void NaelMoveHit(NaelMove move, int beam)
    {
        if (nael is not { } boss) return;
        switch (move)
        {
            case NaelMove.LunarDynamo:
                PlayEffect(boss, ActionId.LunarDynamo, 1.1f);
                foreach (var hit in AliveMembers().Where(m => Vector2.Distance(Flat(m.Position), Flat(boss.Position)) > State.LunarDynamoInner).ToList())
                    hit.Die(ActionId.LunarDynamo, "outside Nael's melee range for Lunar Dynamo (\"hallowed moon\": get in)");
                break;
            case NaelMove.IronChariot:
                PlayEffect(boss, ActionId.IronChariot, 1.1f);
                foreach (var hit in AliveMembers().Where(m => Vector2.Distance(Flat(m.Position), Flat(boss.Position)) <= State.IronChariotRadius).ToList())
                    hit.Die(ActionId.IronChariot, "inside Iron Chariot (\"iron path\": get out)");
                break;
            case NaelMove.ThermionicBeam:
                ThermionicBeam(state.BeamTargets[beam]);
                break;
            case NaelMove.RavenDive:
                RavenDive();
                break;
        }
    }

    private void ThermionicBeam(PartyRole role)
    {
        var target = party.Get(role) is { } chosen && chosen.IsAlive() ? chosen : AliveMembers().FirstOrDefault();
        if (target == null) return;
        var hits = AliveMembers().Where(m => Vector2.Distance(Flat(m.Position), Flat(target.Position)) <= State.ThermionicBeamRadius).ToList();
        PlayEffect(nael, ActionId.ThermionicBeam, 1.1f, target: target.GameObjectId, at: target.Position, hits: hits);
        foreach (var hit in hits)
        {
            if (hits.Count < State.ThermionicBeamMinimumStack) hit.Die(ActionId.ThermionicBeam, "Thermionic Beam wasn't shared (\"take fire\" / \"blazing path\": stack)");
            else damage.ApplyDamage(hit, 0.5f, ActionId.ThermionicBeam, "Thermionic Beam", lethal: false);
        }
    }

    // UNVERIFIED: whoever else it lands on is knocked back like Heavensfall.
    private void RavenDive()
    {
        if (nael is not { } boss || party.Get(state.RavenDiveTarget) is not { } target || !target.IsAlive()) return;
        boss.SetPosition(new Placement(target.Position, boss.Rotation));
        PlayEffect(boss, ActionId.RavenDive, 1.1f, target: target.GameObjectId, at: target.Position, hits: [target]);
        damage.ApplyDamage(target, 0.2f, ActionId.RavenDive, "Raven Dive", lethal: false);
        foreach (var hit in AliveMembers().Where(m => !ReferenceEquals(m, target) && Vector2.Distance(Flat(m.Position), Flat(target.Position)) <= State.RavenDiveRadius).ToList())
            hit.Knockback(target.Position, RavenDiveSplashKnockback);
    }

    private void Iceball(PartyRole role)
    {
        if (party.Get(role) is not { } target || !target.IsAlive()) return;
        PlayEffect(iceclaw, ActionId.Iceball, 1.1f, target: target.GameObjectId, at: target.Position, hits: [target]);
        if (target.HasStatus(StatusId.Firescorched)) target.RemoveStatus(StatusId.Firescorched);
        else if (target.HasStatus(StatusId.Icebitten)) target.Die(ActionId.Iceball, "took an Iceball while Icebitten (a shared Fireball thaws it)");
        else target.AddStatus(StatusId.Icebitten, 60f);
    }

    private SimTether? TetherFire(PartyRole role)
        => party.Get(role) is { } target && target.IsAlive() && firehorn != null ? world.Tether(firehorn, target, TetherId.Fireball, FireballAfterTether) : null;

    private void DragonFireball(PartyRole role)
    {
        if (party.Get(role) is not { } target || !target.IsAlive()) return;
        var hits = AliveMembers().Where(m => Vector2.Distance(Flat(m.Position), Flat(target.Position)) <= State.DragonFireballRadius).ToList();
        PlayEffect(firehorn, ActionId.DragonFireball, 1.1f, target: target.GameObjectId, at: target.Position, hits: hits);
        foreach (var hit in hits)
        {
            if (hit.HasStatus(StatusId.Firescorched)) hit.Die(ActionId.DragonFireball, "took a Fireball while Firescorched (an Iceball cools it first)");
            else if (hit.HasStatus(StatusId.Icebitten)) hit.RemoveStatus(StatusId.Icebitten);
            else hit.AddStatus(StatusId.Firescorched, 60f);
        }
    }

    private Vector2? CastWings(PartyRole role)
    {
        var target = party.Get(role) is { } chosen && chosen.IsAlive() ? chosen : AliveMembers().FirstOrDefault();
        if (target == null) return null;
        var at = Flat(target.Position);
        fang?.NativeCast(ActionId.WingsOfSalvation, ActionType.Action, 0f, 2.7f, false, position: ToWorld(at));
        return at;
    }

    private void Wings(Vector2 at)
    {
        var hits = AliveMembers().Where(m => Vector2.Distance(Flat(m.Position), at) <= State.WingsRadius).ToList();
        PlayEffect(fang, ActionId.WingsOfSalvation, 1.1f, at: ToWorld(at), hits: hits);
        foreach (var hit in hits)
            hit.Die(ActionId.WingsOfSalvation, "stood in a Wings of Salvation puddle as it landed");
        world.Events.Add(CleanseAppears, () =>
        {
            var eobj = SpawnEObj(EObjId.WingsOfSalvationCleanse, at);
            cleanses.Add((at, eobj, world.Events.Elapsed + CleanseLasts));
            world.Events.Add(CleanseLasts, () => eobj?.Despawn());
        });
    }

    private void Deathstorm(IReadOnlyList<PartyRole> targets)
    {
        var doomed = targets.Select(r => party.Get(r)).Where(m => m != null && m.IsAlive()).Select(m => m!).ToList();
        if (doomed.Count > 0) PlayEffect(tail, ActionId.Deathstorm, 1.1f, target: doomed[0].GameObjectId, hits: doomed);
    }

    private void Doom(IReadOnlyList<PartyRole> targets, float[] seconds)
    {
        for (var i = 0; i < targets.Count; i++)
        {
            if (party.Get(targets[i]) is not { } member || !member.IsAlive()) continue;
            var duration = seconds[i];
            member.AddStatus(StatusId.Doom, duration);
            world.Events.Add(duration - DoomCheckLead, () =>
            {
                if (member.IsAlive() && member.HasStatus(StatusId.Doom))
                    member.Die(ActionId.Deathstorm, "Doom ran out (walk into a white circle Wings of Salvation leaves)");
            });
        }
    }

    private void CleanseDooms(float now)
    {
        cleanses.RemoveAll(c => now >= c.Until);
        foreach (var member in AliveMembers().Where(m => m.HasStatus(StatusId.Doom)).ToList())
        {
            var index = cleanses.FindIndex(c => Vector2.Distance(Flat(member.Position), c.At) <= State.CleanseRadius);
            if (index < 0) continue;
            member.RemoveStatus(StatusId.Doom);
            if (cleanses[index].EObj is { } taken)
            {
                world.Events.Add(CleanseFadesAfterTaken, taken.FadeOut);
                world.Events.Add(CleanseGoneAfterTaken, taken.Despawn);
            }
            cleanses.RemoveAt(index);
        }
    }

    private PartyRole TankNaelHolds(float elapsed)
        => elapsed < BahamutsFavor ? state.OpeningTank
            : state.HasDivebombs && elapsed >= NaelGone ? PartyRole.OffTank : PartyRole.MainTank;

    private static readonly uint[] CauterizeIds =
    [
        ActionId.CauterizeFirehorn, ActionId.CauterizeIceclaw, ActionId.CauterizeThunderwing,
        ActionId.CauterizeTailOfDarkness, ActionId.CauterizeFangOfLight,
    ];

    // Each dragon locks its line on the marked player as its cast starts, then dives along it and is gone.
    private List<(int Slot, Vector2 From, Vector2 Along)> LockCauterize(IReadOnlyList<int> slots, PartyRole role)
    {
        var target = party.Get(role) is { } chosen && chosen.IsAlive() ? chosen : AliveMembers().FirstOrDefault();
        var aims = new List<(int Slot, Vector2 From, Vector2 Along)>();
        if (target == null) return aims;
        foreach (var slot in slots)
        {
            var index = state.DragonSlots.ToList().IndexOf(slot);
            var from = State.DragonPosition(slot);
            var toward = Flat(target.Position) - from;
            var along = toward.LengthSquared() < 0.01f ? Vector2.Normalize(-from) : Vector2.Normalize(toward);
            var rotation = MathF.Atan2(along.X, along.Y);
            if (dragons[index] is { } dragon)
            {
                dragon.SetPosition(new Placement(ToWorld(from), rotation));
                dragon.NativeCast(CauterizeIds[index], ActionType.Action, 0f, CauterizeCastSeconds, false, rotation: rotation, position: ToWorld(from));
            }
            aims.Add((slot, from, along));
        }
        return aims;
    }

    private void Cauterize(IReadOnlyList<(int Slot, Vector2 From, Vector2 Along)> aims)
    {
        foreach (var (slot, from, along) in aims)
        {
            var index = state.DragonSlots.ToList().IndexOf(slot);
            var dragon = dragons[index];
            PlayEffect(dragon, CauterizeIds[index], 1.1f, rotation: MathF.Atan2(along.X, along.Y), at: ToWorld(from));
            foreach (var hit in AliveMembers().Where(m => InCauterize(from, along, Flat(m.Position))).ToList())
                hit.Die(CauterizeIds[index], "stood in a dragon's divebomb path (step out of its line once it locks on)");
            if (dragon == null) continue;
            world.Events.Add(EffectCarrierLinger, () =>
            {
                dragon.Despawn();
                spawned.Remove(dragon);
            });
            dragons[index] = null;
        }
    }

    public static bool InCauterize(Vector2 from, Vector2 along, Vector2 at)
    {
        var offset = at - from;
        var ahead = Vector2.Dot(offset, along);
        var aside = MathF.Abs(along.X * offset.Y - along.Y * offset.X);
        return ahead >= 0f && ahead <= State.CauterizeLength && aside <= State.CauterizeHalfWidth;
    }

    // Two land on each of the first two divebomb targets in turn.
    private void Hypernova(PartyRole role)
    {
        if (party.Get(role) is not { } target || !target.IsAlive()) return;
        var at = Flat(target.Position);
        PlayEffect(nael, ActionId.Hypernova, 1.1f, at: ToWorld(at));
        foreach (var hit in AliveMembers().Where(m => Vector2.Distance(Flat(m.Position), at) <= State.HypernovaRadius).ToList())
            damage.ApplyDamage(hit, 0.3f, ActionId.Hypernova, "Hypernova", lethal: false);
        world.Events.Add(HypernovaPuddleAppears, () =>
        {
            var eobj = SpawnEObj(EObjId.HypernovaPuddle, at);
            var now = world.Events.Elapsed;
            hypernovaPuddles.Add((at, now + HypernovaPuddleHurts - HypernovaPuddleAppears, now + HypernovaPuddleLasts));
            world.Events.Add(HypernovaPuddleLasts, () => eobj?.Despawn());
        });
    }

    private void BurnInHypernovaPuddles(float now)
    {
        hypernovaPuddles.RemoveAll(p => now >= p.Until);
        foreach (var member in AliveMembers().ToList())
            if (hypernovaPuddles.Any(p => now >= p.HurtsAt && Vector2.Distance(Flat(member.Position), p.At) <= State.HypernovaPuddleRadius))
                member.Die(ActionId.Hypernova, "stood in a Hypernova puddle (keep moving once one lands on you)");
    }

    private void DivebombQuoteMove(NaelMove move)
    {
        switch (move)
        {
            case NaelMove.MeteorStream:
                MeteorStream(state.DivebombSpreads);
                break;
            case NaelMove.DalamudDive:
                DalamudDiveHit(DivebombDiveTarget());
                break;
            case NaelMove.ThermionicBeam:
                ThermionicBeam(state.DivebombStackTarget);
                break;
        }
    }

    // UNVERIFIED: the next on her enmity, never the Ravensbeak tank: a group's off tank, whom she then keeps.
    private SimCharacter? DivebombDiveTarget()
        => party.Get(PartyRole.OffTank) is { } offTank && offTank.IsAlive()
            ? offTank
            : AliveMembers().Where(m => m is not ISimPartyMember { Role: PartyRole.MainTank }).MinBy(m => nael is { } boss ? Vector3.DistanceSquared(m.Position, boss.Position) : 0f);

    private IEnumerable<SimEnemy> Dragons() => new[] { firehorn, iceclaw, thunderwing, tail, fang }.OfType<SimEnemy>();

    private void PlayLeaveAnimations()
    {
        nael?.PlayActionTimeline(TimelineId.NaelLeaves);
        foreach (var dragon in Dragons()) dragon.PlayActionTimeline(TimelineId.DragonLeaves);
    }

    private void DespawnDragons()
    {
        foreach (var dragon in Dragons().ToList())
        {
            dragon.Despawn();
            spawned.Remove(dragon);
        }
    }

    private void DespawnAll()
    {
        foreach (var eobj in eobjs) eobj.Despawn();
        eobjs.Clear();
        cleanses.Clear();
        hypernovaPuddles.Clear();
        foreach (var enemy in spawned) enemy.Despawn();
        spawned.Clear();
        helperPool.Clear();
    }

    private SimEventObject? SpawnEObj(uint eobjId, Vector2 at)
    {
        var eobj = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = eobjId,
            Placement = new Placement(ToWorld(at), 0f),
            TimelineState = 1,
        });
        if (eobj != null) eobjs.Add(eobj);
        return eobj;
    }

    // A helper spawned in the frame it acts drops the effect or cast, so they wait in a pool.
    private void FillHelperPool()
    {
        for (var i = 0; i < HelperPoolSize; i++)
            if (SpawnHelper(new Placement(Vector3.Zero, 0f)) is { } helper) helperPool.Enqueue(helper);
    }

    private SimEnemy? TakeHelper(Placement placement)
    {
        var helper = helperPool.TryDequeue(out var pooled) ? pooled : SpawnHelper(placement);
        helper?.SetPosition(placement);
        return helper;
    }

    private SimEnemy? SpawnHelper(Placement placement)
    {
        var helper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Dummy,
            NameId: BNpcNameId.NaelDeusDarnus,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SimEnemy.LegacyVisibility(true, true),
            Placement: placement));
        if (helper != null) spawned.Add(helper);
        return helper;
    }

    private void PlayFromHelper(uint actionId, Vector3 at, SimCharacter? target = null)
    {
        if (TakeHelper(new Placement(at, 0f)) is not { } helper) return;
        PlayEffect(helper, actionId, 1.1f, target: target?.GameObjectId, at: at, hits: target != null ? [target] : null);
        world.Events.Add(EffectCarrierLinger, () => helperPool.Enqueue(helper));
    }

    private IEnumerable<SimCharacter> AliveMembers()
    {
        for (var slot = 0; slot < 8; slot++)
            if (party.Get(slot) is { } member && member.IsAlive())
                yield return member;
    }

    private static bool IsTank(SimCharacter member) => member is ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank };

    private static Vector3 ToWorld(Vector2 at) => new(at.X, 0f, at.Y);

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    private static void CastSelf(SimEnemy? caster, uint actionId, float castSeconds) =>
        caster?.NativeCast(actionId, ActionType.Action, 0f, castSeconds, false, targetId: caster.GameObjectId);

    // An effect without a position plays at the arena centre, so default it to the caster.
    private static void PlayEffect(SimEnemy? caster, uint actionId, float animationLock, float? rotation = null, GameObjectId? target = null, Vector3? at = null, IEnumerable<SimCharacter>? hits = null)
    {
        if (caster == null) return;
        if (hits == null)
        {
            caster.NativeActionEffect(actionId, animationLock, (ushort)actionId, 0, ActionType.Action, 0,
                rotation: rotation, position: at ?? caster.Position, animationTargetId: target ?? caster.GameObjectId);
            return;
        }
        caster.NativeActionEffect(actionId, animationLock, ActionType.Action, hits.Select(h => h.GameObjectId).ToList(),
            rotation: rotation, position: at ?? caster.Position, animationTargetId: target ?? caster.GameObjectId);
    }
}
