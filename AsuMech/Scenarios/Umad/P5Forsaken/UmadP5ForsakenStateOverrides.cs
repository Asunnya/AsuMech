using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Umad.P5Forsaken;

// Null leaves a field to the roll at scenario start.
public sealed class UmadP5ForsakenStateOverrides
{
    public bool? FirstCornerAhead { get; set; }
    public bool? FirstCardinalAhead { get; set; }
    public PartyRole? StackTarget { get; set; }
}
