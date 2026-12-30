using System.Collections.Generic;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;

namespace AsuMech.Scenarios.Dsr.P6DoubleDragons;

// The second half of the phase on its own, from the second Akh Afah to Revenge of the Horde.
public sealed class DsrP6CauterizeScenario : IMultiplayerReplayable
{
    private readonly DsrP6DoubleDragonsScenario dragons = new(secondHalf: true);

    public string Name => dragons.Name;
    public IPhase Phase => dragons.Phase;
    public bool SupportsMultiplayer => dragons.SupportsMultiplayer;
    public IReadOnlyList<IScenarioAi> AiStrats => dragons.AiStrats;
    public float BgmSecondsAtStart => dragons.BgmSecondsAtStart;
    public object SettingsOverrides => dragons.SettingsOverrides;
    public void DrawSettings() => dragons.DrawSettings();

    public void Run(SimWorld world, int? selectedAi) => dragons.Run(world, selectedAi);
    public void Tick(float delta, float elapsed) => dragons.Tick(delta, elapsed);

    public MpMessage? BuildReplayStateMessage() => dragons.BuildReplayStateMessage();
    public byte[]? BuildSpawnTemplate(uint baseId, uint nameId, uint maxHp) => DsrNpcSpawn.Build(baseId, nameId, maxHp);

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld world) => dragons.StartReplay(message, aiIndex, myRole, world);
}
