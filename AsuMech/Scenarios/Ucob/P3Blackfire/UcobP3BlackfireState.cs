using System;
using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Scenarios.Ucob.P3Blackfire;

public sealed class UcobP3BlackfireState
{
    public const int HypernovaCount = 4;

    public static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
    public static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    public Direction NaelFrom { get; }
    public PartyRole LiquidHellTarget { get; }
    public PartyRole BeamTarget { get; }
    // Always a tank, a healer and two DPS.
    public IReadOnlyList<PartyRole> StackTargets { get; }
    public IReadOnlyList<PartyRole> HypernovaTargets { get; }

    // A role picked both to stack and to soak a tower stacks.
    public UcobP3BlackfireState(Rng rng, UcobP3BlackfireStateOverrides? overrides = null)
    {
        overrides ??= new UcobP3BlackfireStateOverrides();
        var everyone = Enum.GetValues<PartyRole>();
        // Every roll is drawn even when pinned, so a pin leaves the others as they were.
        var nael = rng.NextDirection();
        var liquidHell = rng.NextObj(everyone);
        var beam = rng.NextObj(everyone);
        var tower = overrides.TowerIncludes == overrides.StackIncludes ? null : overrides.TowerIncludes;
        var supports = RollOrder(rng, Supports, overrides.StackIncludes, tower);
        var dps = RollOrder(rng, Dps, overrides.StackIncludes, tower);
        var stack = new[] { supports.First(r => r.IsTank()), supports.First(r => !r.IsTank()) }.Concat(dps.Take(2)).Order().ToList();
        var hypernovas = Enumerable.Range(0, HypernovaCount).Select(_ => rng.NextObj(everyone)).ToList();
        NaelFrom = overrides.NaelFrom ?? nael;
        LiquidHellTarget = overrides.LiquidHellTarget ?? liquidHell;
        BeamTarget = overrides.BeamTarget ?? beam;
        StackTargets = overrides.StackTargets ?? stack;
        HypernovaTargets = overrides.HypernovaTargets ?? hypernovas;
    }

    private UcobP3BlackfireState(Direction naelFrom, PartyRole liquidHellTarget, IReadOnlyList<PartyRole> stackTargets)
    {
        NaelFrom = naelFrom;
        LiquidHellTarget = liquidHellTarget;
        StackTargets = stackTargets;
        HypernovaTargets = [];
    }

    public static UcobP3BlackfireState? FromNetworkReplay(float naelFromRadians, PartyRole liquidHellTarget, IReadOnlyList<PartyRole>? stackTargets)
    {
        if (UcobReplay.Compass(naelFromRadians) is not { } naelFrom || !Enum.IsDefined(liquidHellTarget)) return null;
        if (!UcobReplay.AreDistinct(stackTargets, 4) || stackTargets!.Count(Dps.Contains) != 2) return null;
        return new(naelFrom, liquidHellTarget, stackTargets!);
    }

    private static List<PartyRole> RollOrder(Rng rng, PartyRole[] pool, PartyRole? include, PartyRole? exclude)
    {
        var picked = rng.Shuffle(pool).Where(r => r != include && r != exclude).ToList();
        if (include is { } role && pool.Contains(role)) picked.Insert(0, role);
        return picked;
    }
}
