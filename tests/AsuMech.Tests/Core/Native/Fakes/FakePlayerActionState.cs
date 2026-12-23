using AsuMech.Core.Native.Interfaces;

namespace AsuMech.Tests;

// No game memory behind the headless player: no combo running, and no job gauge to edit unless a test stands one in.
internal sealed class FakePlayerActionState : IPlayerActionState
{
    public bool HasJobGauge { get; set; }
    public uint ComboAction => 0;
    public float ComboTimer => 0f;
    public uint AdjustedActionId(uint actionId) => actionId;
}
