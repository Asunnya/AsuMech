using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;
using static AsuMech.Scenarios.Umad.UmadConstants;

namespace AsuMech.Scenarios.Umad.P5Forsaken;

// Four raidwides in a row. Each drops a puddle on someone's side of the arena and two dark pools
// that stay for good, then a stack goes off; touching a puddle or a pool is death. Kefka's enrage follows.
public sealed class UmadP5ForsakenScenario : IMultiplayerReplayable
{
    public string Name => "Forsaken";
    public IPhase Phase => UmadZone.P5;
    public float BgmSecondsAtStart => 168.84f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [UmadP5ForsakenAi.Standard, UmadP5ForsakenAi.Lpdu, UmadP5ForsakenAi.Yan, UmadP5ForsakenAi.Kr];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly UmadP5ForsakenSettingsWindow settingsWindow = new();

    // When each set's circles start casting and its stack goes off.
    internal static readonly float[] CirclesAt = [11.05f, 19.17f, 27.30f, 35.43f];
    internal static readonly float[] StackAt = [16.05f, 24.18f, 32.34f, 40.43f];

    internal const float PoolRadius = 8f;
    private const float DeathAfterContact = 2.1f;

    private const uint ShowPool = 0x00200010U;
    private const uint HidePool = 0x00080004U;
    private const byte MiddlePool = 0x14;
    // Clockwise from north, corners on the odd ones.
    private static readonly byte[] PoolEffects = [0x16, 0x1A, 0x15, 0x19, 0x18, 0x1C, 0x17, 0x1B];

    private sealed record Pool(int? Eighth, Vector3 At, float ArmedAt);

    private readonly List<Pool> pools = [];
    private UmadP5ForsakenState state = null!;
    private SimWorld world = null!;
    private SimParty party = null!;
    private SimEnemy? kefka;

    public UmadP5ForsakenState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        state = new UmadP5ForsakenState(world.Rng, settingsWindow.Overrides);
        LastState = state;
        pools.Clear();

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UmadP5ForsakenState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnKefka);
        world.Events.Add(0.91f, () => KefkaBattleTalk(0x28));
        world.Events.Add(1.0f, () => kefka?.Cast(UmadActions.ForsakenP5));
        world.Events.Add(10.96f, () => MarkTheStack(0));
        world.Events.Add(CirclesAt[0], () => DropCircles(0));
        world.Events.Add(12.97f, () => world.Map.AddEffect(ShowPool, 0x1D));
        world.Events.Add(StackAt[0], () => ResolveStack(0));

        world.Events.Add(19.05f, () => KefkaBattleTalk(0x29));
        world.Events.Add(19.13f, () => kefka?.Cast(UmadActions.ForsakenP5Repeat));
        world.Events.Add(19.13f, () => MarkTheStack(1));
        world.Events.Add(CirclesAt[1], () => DropCircles(1));
        world.Events.Add(21.15f, () => world.Map.AddEffect(ShowPool, 0x1E));
        world.Events.Add(StackAt[1], () => ResolveStack(1));

        world.Events.Add(27.17f, () => KefkaBattleTalk(0x2A));
        world.Events.Add(27.26f, () => kefka?.Cast(UmadActions.ForsakenP5Repeat));
        world.Events.Add(27.26f, () => MarkTheStack(2));
        world.Events.Add(CirclesAt[2], () => DropCircles(2));
        world.Events.Add(29.26f, () => world.Map.AddEffect(ShowPool, 0x1F));
        world.Events.Add(StackAt[2], () => ResolveStack(2));

        world.Events.Add(35.30f, () => KefkaBattleTalk(0x2B));
        world.Events.Add(35.39f, () => kefka?.Cast(UmadActions.ForsakenP5Repeat));
        world.Events.Add(35.39f, () => MarkTheStack(3));
        world.Events.Add(CirclesAt[3], () => DropCircles(3));
        world.Events.Add(37.40f, () => world.Map.AddEffect(ShowPool, 0x20));
        world.Events.Add(StackAt[3], () => ResolveStack(3));

        world.Events.Add(45.52f, () => kefka?.Cast(ActionId.ForsakenNull, animationLock: 6.1f));
        world.Events.Add(46.32f, () => world.Map.AddEffect(0x00100008U, 0x21));
        foreach (var effect in new byte[] { 0x1D, 0x1E, 0x1F, 0x20 })
            world.Events.Add(46.32f, () => world.Map.AddEffect(HidePool, effect));
        world.Events.Add(49.85f, () => KefkaBattleTalk(0x2C));
        // Kefka dies before the enrage lands.
        world.Events.Add(51.5f, () => kefka?.Defeat());
    }

    public void Tick(float delta, float elapsed)
    {
        foreach (var member in party.ActiveMembers().Where(m => m.IsAlive() && !m.HasStatus(StatusId.Forsaken)).ToList())
            if (pools.Any(p => elapsed >= p.ArmedAt && Vector3.Distance(p.At, member.Position with { Y = 0f }) < PoolRadius))
                member.AddStatus(StatusId.Forsaken, 9999f);
    }

    public void OnStatusAdded(StatusAdded added)
    {
        if (added.StatusId != StatusId.Forsaken) return;
        var action = added.Action?.ActionId ?? ActionId.ForsakenGround;
        world.Events.Add(DeathAfterContact, () => added.Holder.Die(action, "touched a Forsaken pool or puddle"));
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
            Placement: new Placement(Vector3.Zero, MathF.PI),
            LayoutId: BNpcLayoutId.KefkaP5));
    }

    // The battle talk names its speaker by entity id.
    private void KefkaBattleTalk(uint line)
    {
        if (kefka is { } boss) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, BNpcNameId.Kefka, boss.EntityId);
    }

    private SimCharacter? AliveOrAnother(PartyRole role)
        => party.Get(role) is { } member && member.IsAlive() ? member : party.ActiveMembers().FirstOrDefault(m => m.IsAlive());

    private void MarkTheStack(int set) => AliveOrAnother(state.StackTargets[set])?.AttachLockonVfx(LockonId.Stack);

    private void ResolveStack(int set)
    {
        if (AliveOrAnother(state.StackTargets[set]) is { } target)
            kefka?.CastFromHelper(UmadActions.ForsakenBonds, target, at: new Placement(Vector3.Zero, MathF.PI));
    }

    // UNVERIFIED: whose side the puddle takes (every pull has the party together), and that the first
    // corner and the first cardinal keep beside it wherever it lands.
    private void DropCircles(int set)
    {
        if (AliveOrAnother(state.PuddleBaits[set]) is not { } bait) return;
        var eighth = EighthOf(bait.Position);
        kefka?.CastFromHelper(UmadActions.ForsakenPuddle, at: new Placement(PuddleSpot(eighth), 0f));

        var corners = Free(corners: true);
        var cardinals = Free(corners: false);
        switch (set)
        {
            case 0:
                DropPool(null);
                DropPool(Beside(eighth, corner: true, state.FirstCornerAhead));
                break;
            case 1:
                corners.RemoveAt(state.LastCorner);
                foreach (var corner in corners) DropPool(corner);
                break;
            case 2:
                DropPool(corners[0]);
                DropPool(Beside(eighth, corner: false, state.FirstCardinalAhead));
                break;
            default:
                cardinals.RemoveAt(state.CleanCardinal);
                foreach (var cardinal in cardinals) DropPool(cardinal);
                break;
        }
    }

    private void DropPool(int? eighth)
    {
        var at = eighth is { } e ? PoolSpot(e) : Vector3.Zero;
        pools.Add(new Pool(eighth, at, world.Events.Elapsed + 5f));
        kefka?.CastFromHelper(UmadActions.ForsakenGround, at: new Placement(at, 0f));
        var effect = eighth is { } i ? PoolEffects[i] : MiddlePool;
        world.Events.Add(5.53f, () => world.Map.AddEffect(ShowPool, effect));
    }

    private List<int> Free(bool corners)
        => Enumerable.Range(0, 8).Where(e => e % 2 == (corners ? 1 : 0) && pools.All(p => p.Eighth != e)).ToList();

    internal static int EighthOf(Vector3 at) => ((int)MathF.Round(MathF.Atan2(at.X, -at.Z) / (MathF.PI / 4f)) + 8) % 8;

    internal static int Beside(int eighth, bool corner, bool ahead)
        => (eighth + (eighth % 2 == 1 == corner ? ahead ? 2 : 0 : ahead ? 1 : 7)) % 8;

    private static (int X, int Z) Signs(int eighth)
        => (eighth is 1 or 2 or 3 ? 1 : eighth is 5 or 6 or 7 ? -1 : 0, eighth is 3 or 4 or 5 ? 1 : eighth is 7 or 0 or 1 ? -1 : 0);

    internal static Vector3 PoolSpot(int eighth)
        => Signs(eighth) is var (x, z) ? new Vector3(13.5f * x, 0f, 13.5f * z) : default;

    internal static Vector3 PuddleSpot(int eighth)
        => eighth % 2 == 1 ? PoolSpot(eighth) * 0.5f : PoolSpot(eighth);

    public MpMessage? BuildReplayStateMessage()
        => LastState is null ? null : new UmadP5ForsakenAiReplayStateMessage();

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not UmadP5ForsakenAiReplayStateMessage || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        var shadowState = UmadP5ForsakenState.FromNetworkReplay();
        ((IScenarioAi<UmadP5ForsakenState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }
}
