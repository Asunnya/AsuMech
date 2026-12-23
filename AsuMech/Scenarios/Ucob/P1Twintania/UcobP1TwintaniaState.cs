using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Scenarios.Ucob.P1Twintania;

public sealed class UcobP1TwintaniaState
{
    public const int TwisterCount = 4;
    public const float TwisterTriggerRadius = UcobTwisters.TriggerRadius;
    public const float FireballRadius = 4f;
    public const int FireballMinimumStack = 4;
    public const float LiquidHellPuddleRadius = 6f;
    public const float PlummetRange = 12f;
    public const float PlummetHalfAngle = MathF.PI / 3f;

    public static readonly int[] HatchCounts = [1, 1, 2, 2, 2];
    // The Generate whose markers are up while the targeted Liquid Hell starts.
    public const int HatchesDuringTargetedLiquidHell = 2;

    public static readonly Vector2 NorthNeurolink = new(0.1f, -8.5f);
    public static readonly Vector2 WestNeurolink = new(-7.7f, 5.9f);
    public static readonly Vector2 EastNeurolink = new(9.3f, 5.5f);

    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    public IReadOnlyList<IReadOnlyList<PartyRole>> TwisterTargets { get; }
    public IReadOnlyList<PartyRole> FireballTargets { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> HatchTargets { get; }
    public PartyRole LiquidHellTarget { get; }

    public UcobP1TwintaniaState(Rng rng, UcobP1TwintaniaStateOverrides? overrides = null)
    {
        overrides ??= new UcobP1TwintaniaStateOverrides();
        TwisterTargets = overrides.TwisterTargets
            ?? Enumerable.Range(0, 3).Select(_ => (IReadOnlyList<PartyRole>)rng.Shuffle(Enum.GetValues<PartyRole>()).Take(TwisterCount).ToList()).ToList();
        FireballTargets = overrides.FireballTargets.Select(pick => pick ?? rng.NextObj(NonTanks)).ToList();
        HatchTargets = overrides.HatchTargets
            ?? HatchCounts.Select((count, set) => RollHatch(rng, count, overrides.HatchIncludes[set])).ToList();
        LiquidHellTarget = overrides.LiquidHellTarget ?? rng.NextObj(Enum.GetValues<PartyRole>());
    }

    private UcobP1TwintaniaState(PartyRole firstFireballTarget, IReadOnlyList<IReadOnlyList<PartyRole>> hatchTargets, PartyRole liquidHellTarget)
    {
        TwisterTargets = [];
        FireballTargets = [firstFireballTarget];
        HatchTargets = hatchTargets;
        LiquidHellTarget = liquidHellTarget;
    }

    public static UcobP1TwintaniaState? FromNetworkReplay(PartyRole firstFireballTarget, PartyRole[]?[]? hatchTargets, PartyRole liquidHellTarget)
    {
        if (!Enum.IsDefined(firstFireballTarget) || !Enum.IsDefined(liquidHellTarget)) return null;
        if (hatchTargets is null || hatchTargets.Length != HatchCounts.Length) return null;
        for (var set = 0; set < HatchCounts.Length; set++)
            if (!UcobReplay.AreDistinct(hatchTargets[set], HatchCounts[set]) || !hatchTargets[set]!.All(Dps.Contains)) return null;
        return new(firstFireballTarget, hatchTargets!, liquidHellTarget);
    }

    private static IReadOnlyList<PartyRole> RollHatch(Rng rng, int count, PartyRole? include)
    {
        var pool = rng.Shuffle(Dps).Where(r => r != include).ToList();
        if (include is { } role) pool.Insert(0, role);
        return pool.Take(count).OrderBy(r => (int)r).ToList();
    }
}
