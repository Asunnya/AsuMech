using System;
using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;
using static AsuMech.Scenarios.Fru.FruConstants;
using Actions = AsuMech.Scenarios.Fru.FruActions;

namespace AsuMech.Scenarios.Fru.P5PandorasBox;

// A tank LB3 check: the raidwide kills everyone the LB3's status doesn't cover.
public sealed class FruP5PandorasBoxScenario : IMultiplayerReplayable
{
    public string Name => "Pandora's Box";
    public IPhase Phase => FruZone.P5;
    public bool SupportsMultiplayer => true;
    public float BgmSecondsAtStart => 110.75f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new FruP5PandorasBoxAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly FruP5PandorasBoxSettingsWindow settingsWindow = new();

    private const float LimitBreakBars = 3f;
    // Carried on from Paradise Regained, Pandora waits this much longer before casting, as in retail.
    private const float CarriedOnDelay = 2.2f;

    private SimWorld world = null!;
    private FruP5PandorasBoxState state = null!;
    private SimEnemy? pandora;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new FruP5PandorasBoxState(world.Rng, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP5PandorasBoxState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(1f, () => pandora?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false));
        world.Events.Add(1.5f, () => pandora?.KeepFacing(world.Party.Get(PartyRole.MainTank)));
        world.Events.Add(1.5f, () => pandora?.Cast(Actions.PandorasBox));
        world.Events.Add(2.3f, () => new FruBattleTalk(0, 0x22, BNpcNameId.Pandora).Say(world, pandora));
        world.Events.Add(9.33f, () => new FruBattleTalk(0, 0x26, BNpcNameId.Pandora).Say(world, pandora));
        if (world.Continued) world.Events.Delay(CarriedOnDelay);
        // Added last, so a delayed part still brings Pandora back at once.
        world.Events.Add(0f, SpawnActors);
    }

    // Host and peer alike: each client fakes the gauge for its own player.
    public void RunInstanceEvents(SimWorld instanceWorld)
        => instanceWorld.Events.Add(-instanceWorld.Events.Elapsed, () => instanceWorld.Party.LimitBreak.Set(LimitBreakBars));

    private void SpawnActors()
    {
        pandora = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Pandora,
            NameId: BNpcNameId.Pandora,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            LayoutId: LayoutId.PandoraP5));
    }

    public MpMessage? BuildReplayStateMessage()
        => state is { } s ? new FruP5PandorasBoxAiReplayStateMessage(s.LimitBreakTank) : null;

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not FruP5PandorasBoxAiReplayStateMessage msg || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        var shadowState = FruP5PandorasBoxState.FromNetworkReplay(msg.LimitBreakTank);
        if (shadowState == null) return null;
        ((IScenarioAi<FruP5PandorasBoxState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }
}
