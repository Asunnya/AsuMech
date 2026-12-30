using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Tea.TeaConstants;

namespace AsuMech.Scenarios.Tea.P2BjCc;

public sealed class TeaP2BjCcKrAi : TeaP2NisiWalkingAi
{
    public override string Name => "KR";
    public override string Group => "KR";

    private const float FromMineCentre = 1.6f;
    private const float RangedGoDownAfterTheMelee = 1.4f;
    private const float LeavesTheDiagonalBy = 106.5f;
    private const float SlotSpacing = 3.25f;
    private const float NorthernmostBeforeThePass = -10.5f;
    private const float FlarethrowerAimPastTheTornado = 20f;

    private static readonly PartyRole[] Clockwise = [ShieldHealer, CasterDps, OffTank, MeleeDpsA, RegenHealer, PhysRangedDps, MainTank, MeleeDpsB];
    private static readonly Vector2 WaymarkA = new(0f, -12f);
    private static readonly Vector2 WaymarkC = new(0f, 12.2f);
    private static readonly Vector2 MainTankAtD = new(-13.3f, 3.5f);
    private static readonly Vector2 SouthOfTheLine = new(0f, 3.7f);

    private readonly List<Vector2> mines = [];
    private PartyRole? secondWater;

    private PartyRole LightningHealer => state.FirstWater;
    private PartyRole WaterHealer => state.FirstWater == RegenHealer ? ShieldHealer : RegenHealer;

    protected override void Plan()
    {
        mines.Clear();
        secondWater = null;
        var offTankLate = state.IceTank == OffTank ? 2.7f : 0f;

        Go(1.0f, 5f, ClockSpots);
        Go(25.4f, 31f, () => OutOfTheChakrams(ClockSpots(), Clockwise));
        Go(32.4f, 38f, ClockSpots);
        Pass(39.6f, 44.5f, () => DpsToSupportPairs().Where(p => p.Dps != MeleeDpsA), ClockSpotBesideThePartner);
        Go(39.6f, 45f, () => [(OffTank, new(14.8f, 4.4f)), (MeleeDpsA, new(2.9f, 5.9f))]);
        Go(46.2f, 49f, () => [(OffTank, new(3.6f, 5.6f))]);
        world.Events.Add(46.2f, () => WhenMet(MeleeDpsA, OffTank, 49.8f, FirstLightningOrAside, () => [(OffTank, new(9f, -4.4f))]));
        Meet(46.2f, MeleeDpsA, OffTank);
        Go(46.3f, 52f, FirstWaterAndLightning);
        Go(53.7f, 58.3f, HealersEastAndDpsSouth);
        Go(55.4f, 59f, () => [(MainTank, new(-7.1f, 4.2f))]);
        Go(58.4f, 62f, () => [(PhysRangedDps, new(2.2f, 8.2f))]);
        Go(61.72f, 63.6f, () => [(RegenHealer, new(12f, 6.5f)), (ShieldHealer, new(17f, 7f))]);
        world.Events.Add(63.67f, SeeTheMinefields);
        Go(63.8f, 68f, IceAndEnumerations);
        Go(68.95f, 72f, () => [(MainTank, MainTankAtD)]);
        Pass(69.2f, 73.4f, () => DpsToSupportPairs().Where(p => p.Dps != MeleeDpsA), SecondPassSpot);
        Go(state.IceTank == OffTank ? 68.95f : 66.2f, 68.6f + offTankLate, () => [(OffTank, new(6f, 2.5f))]);
        Go(69f + offTankLate, 70.7f + offTankLate, () => OffTankMine(0));
        Go(70.7f + offTankLate, 72.3f + offTankLate, () => OffTankMine(1));
        Go(72.3f + offTankLate, 74.4f + offTankLate, () => [(OffTank, new(6.8f, 5.8f)), (MeleeDpsA, new(1.4f, 0.2f))]);
        Go(74.4f + offTankLate, 76.2f + offTankLate, () => [(OffTank, new(2.2f, 0.2f))]);
        Meet(72.3f + offTankLate, MeleeDpsA, OffTank);
        Go(73.9f, 80f, () => [(LightningHealer, new(-16.4f, 5.4f))]);
        Go(74.7f, 81f, SecondWater);
        Go(76.8f + offTankLate, 80f + offTankLate, () => [(OffTank, state.IceTank == OffTank ? new(3f, 0.8f) : new(6.5f, -1.7f))]);
        Go(80f, 82.7f, () => [(MeleeDpsA, new(12.6f, 3.4f))]);
        Go(83.3f, 85.6f, () => [(LightningHealer, new(-12f, -4f))]);
        Go(83.4f, 87.3f, () => [(WaterHealer, HealerInTheCentre(WaterHealer)), (MeleeDpsB, new(-6.2f, -2.2f)), (PhysRangedDps, new(16.6f, 4f)), (CasterDps, new(-17f, 6f))]);
        Go(83.6f, 87f, () => [(OffTank, FromCruiseChaser(new(0f, -6f)))]);
        Go(85.6f, 88.7f, () => [(LightningHealer, HealerInTheCentre(LightningHealer))]);
        Go(86.2f, 90.3f, () => [(PhysRangedDps, new(10f, -13f)), (CasterDps, new(-14f, -9f))]);
        Go(87.9f, 90f, () => [(MainTank, FlarethrowerBait())]);
        Go(88.4f, 92.5f, InFrontOfTheShield);
        Go(92.9f, 96f, () => [(MainTank, DiagonalSpot(MainTank)), (RegenHealer, DiagonalSpot(RegenHealer)), (ShieldHealer, DiagonalSpot(ShieldHealer))]);
        world.Events.Add(97.5f, PassAcrossTheDiagonal);
        Go(113.2f, 118.9f, () => [(WaterHealer, UpItsOwnColumn(SlotOf(WaterHealer)))]);
        Go(113.3f, 118f, () => [(MainTank, SlotOf(MainTank))]);
        Go(113.4f, 119f, () => [(LightningHealer, SlotOf(LightningHealer))]);
        Go(114.2f, 120.5f, () => Dps.Select(d => (d, SlotOf(d) + SouthOfTheLine)));
        Go(114.6f, 118.5f, () => [(OffTank, new(5.2f, -17.4f))]);
        Go(118.5f, 120.7f, () => [(WaterHealer, SlotOf(WaterHealer))]);
        Pass(120.8f, 124f, JudgmentPairs, partner => SlotOf(partner) + new Vector2(0f, 0.6f));
        Go(125.5f, 127f, () => [(OffTank, new(0f, -17.4f))]);
        Go(126.9f, 129.3f, () => [(OffTank, BehindTheLine(SlotOf(OffTank)))]);
        Go(129.3f, 131.2f, () => [(OffTank, SlotOf(OffTank))]);
        Go(135.6f, 142f, () => [(MainTank, WaymarkA + new Vector2(0.7f, 0f)), (OffTank, WaymarkA - new Vector2(0.1f, 0f))]);
        Go(148.0f, 157f, () => [(PhysRangedDps, new(8.8f, 14.8f))]);
        Go(159.2f, 160.8f, () => [(PhysRangedDps, new(5.4f, 17.3f))]);
        Go(168.4f, 175f, () => [(PhysRangedDps, new(-6f, -9f))]);
    }

    private static IEnumerable<(PartyRole Dps, PartyRole Support)> DpsToSupportPairs()
        => [(MeleeDpsA, OffTank), (MeleeDpsB, MainTank), (PhysRangedDps, RegenHealer), (CasterDps, ShieldHealer)];

    private static IEnumerable<(PartyRole Role, Vector2 Spot)> ClockSpots() => Clockwise.Select(role => (role, ClockSpot(role)));

    private static Vector2 ClockSpot(PartyRole role) => role switch
    {
        MeleeDpsB => new(-1.4f, -3.4f),
        ShieldHealer => new(1.4f, -3.4f),
        CasterDps => new(3.4f, -1.4f),
        OffTank => new(3.4f, 1.4f),
        MeleeDpsA => new(1.4f, 3.4f),
        RegenHealer => new(-1.4f, 3.4f),
        PhysRangedDps => new(-3.4f, 1.4f),
        _ => new(-3.4f, -1.4f),
    };

    private static Vector2 ClockSpotBesideThePartner(PartyRole support)
    {
        var dps = DpsToSupportPairs().First(p => p.Support == support).Dps;
        return ClockSpot(support) + Vector2.Normalize(ClockSpot(dps) - ClockSpot(support)) * 0.5f;
    }

    private void WhenMet(PartyRole dps, PartyRole support, float atLatest, Func<IEnumerable<(PartyRole, Vector2)>> dpsThen, Func<IEnumerable<(PartyRole, Vector2)>> supportThen)
    {
        seats[(int)dps].OnceMet = () => Go(0f, atLatest + 3f, dpsThen, at: atLatest);
        seats[(int)support].OnceMet = () => Go(0f, atLatest + 3f, supportThen, at: atLatest);
        world.Events.Add(MathF.Max(0f, atLatest - world.Events.Elapsed), () =>
        {
            MoveOn(seats[(int)dps]);
            MoveOn(seats[(int)support]);
        });
    }

    private IEnumerable<(PartyRole, Vector2)> FirstLightningOrAside()
        => [(MeleeDpsA, state.FirstLightning == MeleeDpsA ? new(-2.7f, 3.2f) : new(3.6f, 6f))];

    private IEnumerable<(PartyRole, Vector2)> FirstWaterAndLightning()
    {
        yield return (MainTank, new(-7f, 2.5f));
        yield return (state.FirstWater, WaymarkA);
        yield return (WaterHealer, new(3.2f, -14.4f));
        foreach (var dps in new[] { MeleeDpsB, PhysRangedDps, CasterDps })
            yield return (dps, dps == state.FirstLightning ? new(-7.2f, 6.6f) : dps switch
            {
                MeleeDpsB => new(-3f, -9.2f),
                PhysRangedDps => new(-3.2f, -14.6f),
                _ => new(3f, -9.2f),
            });
    }

    private static IEnumerable<(PartyRole, Vector2)> HealersEastAndDpsSouth() =>
    [
        (RegenHealer, new(13.1f, 0f)), (ShieldHealer, new(18.4f, 0f)), (MeleeDpsA, new(4f, 3.7f)),
        (MeleeDpsB, new(-4f, -1.4f)), (PhysRangedDps, new(-13.5f, 4.5f)), (CasterDps, WaymarkC),
    ];

    private void SeeTheMinefields()
    {
        if (state.Objects.BruteJustice is not { } bruteJustice) return;
        var from = Flat(bruteJustice.Position);
        mines.AddRange(PerRole.All.Where(IsUp).Select(At).OrderByDescending(at => Vector2.Distance(at, from)).Take(2).OrderBy(at => at.X));
    }

    private IEnumerable<(PartyRole, Vector2)> IceAndEnumerations()
    {
        yield return state.IceTank == MainTank ? (MainTank, new(-8.4f, -8f)) : (MainTank, MainTankAtD);
        if (state.IceTank == OffTank) yield return (OffTank, new(8.4f, -8f));
        yield return (state.Enumerations.Min(), new(0f, 0.2f));
        yield return (state.Enumerations.Max(), WaymarkC);
        var unmarked = Dps.Except(state.Enumerations).OrderBy(r => r == MeleeDpsB).ToList();
        yield return (unmarked[0], new(2.6f, 1.6f));
        yield return (unmarked[1], new(-2.6f, 1.6f));
        yield return (RegenHealer, new(3.4f, 13f));
        yield return (ShieldHealer, new(0f, 16.2f));
    }

    private static Vector2 SecondPassSpot(PartyRole support) => support switch
    {
        MainTank => MainTankAtD + new Vector2(0.6f, 0f),
        RegenHealer => new(3f, 12.5f),
        _ => new(0f, 15.6f),
    };

    private IEnumerable<(PartyRole, Vector2)> OffTankMine(int which)
    {
        if (mines.Count < 2) yield break;
        yield return (OffTank, mines[which] + Vector2.Normalize(At(OffTank) - mines[which]) * FromMineCentre);
    }

    private PartyRole? HolderOf(ushort status) => PerRole.All.Where(r => Shows(r, status)).Cast<PartyRole?>().FirstOrDefault();

    private IEnumerable<(PartyRole, Vector2)> SecondWater()
    {
        var holder = HolderOf(StatusId.CompressedWater);
        foreach (var dps in new[] { MeleeDpsB, PhysRangedDps, CasterDps })
            yield return (dps, dps == holder ? WaymarkC : SecondWaterSpot(dps));
        yield return (WaterHealer, holder is { } dpsHolder && dpsHolder.IsDps() ? SecondWaterSpot(dpsHolder) : WaymarkC);
    }

    private static Vector2 SecondWaterSpot(PartyRole dps) => dps switch
    {
        MeleeDpsB => new(-3f, 8.4f),
        PhysRangedDps => new(2.9f, 15.8f),
        _ => new(-2.9f, 15.8f),
    };

    private static Vector2 HealerInTheCentre(PartyRole healer) => healer == ShieldHealer ? new(-1.3f, 0.6f) : new(1.8f, -1.9f);

    private Vector2 FromCruiseChaser(Vector2 offset) => (state.Objects.CruiseChaser is { } cruiseChaser ? Flat(cruiseChaser.Position) : new(8f, 1.5f)) + offset;

    private Vector2 FlarethrowerBait()
    {
        if (state.Objects.BruteJustice is not { } bruteJustice) return new(-6.3f, 4.8f);
        var from = Flat(bruteJustice.Position);
        return from + Rotate(Vector2.Normalize(WaymarkC - from), FlarethrowerAimPastTheTornado) * 1.6f;
    }

    private IEnumerable<(PartyRole, Vector2)> InFrontOfTheShield()
    {
        if (state.Objects.CruiseChaser is not { } cruiseChaser) yield break;
        var ahead = new Vector2(MathF.Sin(cruiseChaser.Rotation), MathF.Cos(cruiseChaser.Rotation));
        yield return (OffTank, Flat(cruiseChaser.Position) + ahead * 6.2f);
        yield return (MeleeDpsA, Flat(cruiseChaser.Position) + ahead * 9.4f + Rotate(ahead, 90f) * 2.6f);
    }

    private static Vector2 DiagonalSpot(PartyRole support) => support switch
    {
        MainTank => new(-4.7f, 7.7f),
        ShieldHealer => new(-2.8f, 1.6f),
        RegenHealer => new(1.8f, -1.8f),
        _ => new(5.7f, -4.7f),
    };

    private void PassAcrossTheDiagonal()
    {
        var pairs = ColourPairs().ToList();
        Go(0f, 100f, () => [(OffTank, DiagonalSpot(OffTank))], at: 97.5f);
        Pass(0.1f, 102f, () => pairs.Where(p => p.Dps is MeleeDpsA or MeleeDpsB), BesideOnTheDiagonal, at: 97.5f);
        Pass(RangedGoDownAfterTheMelee, 105f, () => pairs.Where(p => p.Dps is PhysRangedDps or CasterDps), BesideOnTheDiagonal, at: 99f);
        foreach (var (dps, support) in pairs)
            WhenMet(dps, support, LeavesTheDiagonalBy, () => [(dps, ThirdStackSpot(dps))], () => [(support, ThirdStackSpot(support))]);
    }

    private static Vector2 BesideOnTheDiagonal(PartyRole support) => DiagonalSpot(support) + new Vector2(-0.4f, -0.45f);

    private IEnumerable<(PartyRole Dps, PartyRole Support)> ColourPairs()
        => from dps in Dps
           from support in Supports
           where NisiOf(dps) is { } brought ? state.Judgment[support] == brought : NisiOf(support) == state.Judgment[dps]
           select (dps, support);

    private PartyRole? SecondWaterHolder => secondWater ??= PerRole.All
        .Where(r => r != state.FirstWater && Shows(r, StatusId.WaterResistanceDownIIP2)).Cast<PartyRole?>().FirstOrDefault();

    private Vector2 ThirdStackSpot(PartyRole role)
    {
        if (role == MainTank) return new(-12.3f, 0.1f);
        if (role == OffTank) return new(8.7f, -2.9f);
        if (role == LightningHealer) return new(8.4f, -7f);
        if (role == SecondWaterHolder) return role.IsDps() ? new(-16.8f, 4.4f) : new(-2.7f, 1.2f);
        var holder = HolderOf(StatusId.CompressedWater);
        if (role == holder) return WaymarkC;
        var around = new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, WaterHealer }.Where(r => r != holder && r != SecondWaterHolder).ToList();
        return around.IndexOf(role) switch
        {
            0 => new(5.1f, 10.4f),
            1 => new(-3.4f, 15.4f),
            _ => new(3.4f, 15.4f),
        };
    }

    private IEnumerable<(PartyRole Dps, PartyRole Support)> JudgmentPairs()
        => Dps.Select(dps => (dps, Supports.First(s => state.Judgment[s] == state.Judgment[dps])));

    private Vector2 SlotOf(PartyRole role) => new(-3.7f - SlotSpacing * (int)state.Judgment[role], -12.3f);

    private static Vector2 UpItsOwnColumn(Vector2 slot) => slot.X < -8f ? slot + SouthOfTheLine * 2f : slot;

    private static Vector2 BehindTheLine(Vector2 slot) => slot.X switch
    {
        > -5f => new(-2f, -16.6f),
        > -8f => new(-6.4f, -16.8f),
        > -11f => new(-9.4f, -15.9f),
        _ => new(-10.6f, -15.4f),
    };

    protected override bool TakesAPassersByJudgment => false;

    protected override bool AboutToTakeDifferentNisi(PartyRole role, PartyRole other)
        => world.Events.Elapsed > JudgmentCopiesLastFrom && state.Judgment[role] != state.Judgment[other];

    protected override bool CutsThroughTheLine(PartyRole role, Vector2 next)
        => role.IsDps() && world.Events.Elapsed is > 113f and < 120.8f && next.Y < NorthernmostBeforeThePass;
}
