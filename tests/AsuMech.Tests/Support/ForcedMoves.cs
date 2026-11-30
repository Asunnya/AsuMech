using AsuMech.Core.Game.Party;

namespace AsuMech.Tests;

// Who a mechanic forced off their spot, and when.
internal sealed class ForcedMoves
{
    private readonly List<(PartyRole Role, float At)> seen = [];

    public void Watch(ScenarioProbe probe)
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (probe.Member(role) is { } member)
                member.ForcedMoveStarted += () => seen.Add((role, probe.Time));
    }

    public bool Moved(PartyRole role, float from, float to) => seen.Any(s => s.Role == role && s.At >= from && s.At <= to);
}
