using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Uwu.PrimalRoulette;

public enum Primal
{
    Garuda,
    Ifrit,
    Titan,
}

public sealed class PrimalRouletteState
{
    // Only these four orders have ever come up.
    public static readonly Primal[][] Orders =
    [
        [Primal.Ifrit, Primal.Titan, Primal.Garuda],
        [Primal.Titan, Primal.Ifrit, Primal.Garuda],
        [Primal.Garuda, Primal.Ifrit, Primal.Titan],
        [Primal.Ifrit, Primal.Garuda, Primal.Titan],
    ];

    public static readonly float[] SegmentStarts = [51.37f, 71.51f, 91.64f];
    public static readonly float[] ViscousDurations = [12f, 32f, 52f];

    public IReadOnlyList<Primal> Order { get; }
    public IReadOnlyList<PartyRole> ViscousTargets { get; }

    public PrimalRouletteState(Rng rng, PartyRole? player, PrimalRouletteStateOverrides overrides)
    {
        Order = Orders[overrides.Order is { } fixedOrder && fixedOrder >= 0 && fixedOrder < Orders.Length ? fixedOrder : rng.Next(Orders.Length)];

        var targets = rng.Shuffle(Enumerable.Range(0, 8).Select(i => (PartyRole)i)).Take(3).ToList();
        if (player is { } me) overrides.Viscous.SeatInto(targets, me, rng);
        ViscousTargets = targets;
    }

    private PrimalRouletteState(IReadOnlyList<Primal> order)
    {
        Order = order;
        ViscousTargets = [];
    }

    // Who carries Viscous Aetheroplasm is the host's alone: no Ai reads it.
    public static PrimalRouletteState? FromNetworkReplay(int order) => order >= 0 && order < Orders.Length ? new(Orders[order]) : null;

    public bool FollowsIfrit(int segment) => segment > 0 && Order[segment - 1] == Primal.Ifrit;
}
