using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruCyclonicBreakDance;
using static AsuMech.Scenarios.Fru.P1FallOfFaith.FruP1FallOfFaithState;

namespace AsuMech.Scenarios.Fru.P1FallOfFaith;

public sealed class FruP1FallOfFaithAi(
    string name, string group, FruP1FallOfFaithAi.Layout layout, Func<PartyRole, IReadOnlyList<int>, int?> flexSoakerTower)
    : IScenarioAi<FruP1FallOfFaithState>
{
    public static FruP1FallOfFaithAi LesBin => new("NA · LesBin", "NA", Layout.WestEast, FlexFillsTowersNorthToSouth);
    public static FruP1FallOfFaithAi Lpdu => new("EU · LPDU", "EU", Layout.NorthSouth, FlexLeavesALoneHomeTowerForTheBiggest);

    public string Name => name;
    public string Group => group;

    private static readonly PartyRole[] TowerAnchors = [PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.ShieldHealer];
    private static readonly PartyRole[] FlexFillOrder = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps];
    private static readonly PartyRole[] FlexHomeTowers = [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.MeleeDpsB];
    private static readonly float[] TowerZ = [-9.18f, 0f, 9.18f];
    private const float HolderDistance = 5.5f;
    private const float ReactToTether = 0.6f;

    private FruP1FallOfFaithState state = null!;

    public void Run(FruP1FallOfFaithState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);
        ai.Move(0.5f, () => ByRole(InTheConga), jitter: 0f, arrivalTime: 2.5f);
        for (var faith = 0; faith < 4; faith++)
        {
            var holder = state.Tethered[faith];
            var spot = faith % 2;
            ai.Move(FaithCastAt[faith] + ReactToTether, () => ByRole(role => role == holder ? FaithSpot(role, spot) : null), jitter: 0f);
        }
        ai.Move(FaithCastAt[^1] + ReactToTether, () => ByRole(role => state.FaithIndex(role) < 0 ? FaithSpot(role, InTheFirstGroup(role) ? 0 : 1) : null), jitter: 0f);
        ai.Move(16.45f, () => ByRole(role => InTheFirstGroup(role) ? FaithSpot(role, 2) : null), jitter: 0f, arrivalTime: 20.5f);
        ai.Move(19.45f, () => ByRole(role => InTheFirstGroup(role) ? null : FaithSpot(role, 3)), jitter: 0f, arrivalTime: 23f);
        ai.Move(24.5f, () => ByRole(UnderFatebreaker), arrivalTime: 30f);
        ai.Move(45.4f, () => ByRole(OutsideTheCentreLine), arrivalTime: 51.3f);
        if (state.TowersFire) ai.Move(51.6f, () => ByRole(IntoTheCentreLine), jitter: 0.2f, arrivalTime: 53.2f);
        ai.Move(57.2f, () => ByRole(UnderFatebreaker), arrivalTime: 61f);
    }

    private IReadOnlyList<PartyRole> Untethered => layout.CongaOrder.Where(r => state.FaithIndex(r) < 0).ToList();

    private bool InTheFirstGroup(PartyRole role)
    {
        var faith = state.FaithIndex(role);
        return faith >= 0 ? faith % 2 == 0 : Untethered.Take(2).Contains(role);
    }

    private Vector3 FaithSpot(PartyRole role, int faith)
    {
        var group = faith % 2;
        var side = group == 0 ? -1f : 1f;
        if (state.Tethered[faith] == role) return layout.Spot(side * HolderDistance, 0);
        var place = Untethered.Skip(group * 2).Take(2).ToList().IndexOf(role);
        var otherTether = place < 0;
        if (state.FaithFire[faith])
            return otherTether ? layout.Spot(side * 7f, 0) : layout.Spot(side * 7.6f, layout.FireSpread[group][place]);
        return otherTether ? layout.Spot(side * 7.5f, 0) : layout.Spot(side * HolderDistance, layout.LightningSpread[group][place]);
    }

    private Vector3 InTheConga(PartyRole role)
        => layout.Spot((Array.IndexOf(layout.CongaOrder, role) - (layout.CongaOrder.Length - 1) / 2f) * layout.CongaSpacing, layout.CongaAcross);

    private static Vector3 UnderFatebreaker(PartyRole role) => Spoke(role) * (4f / Spoke(role).Length());

    private int? TowerOf(PartyRole role)
    {
        var anchored = Array.IndexOf(TowerAnchors, role);
        if (anchored >= 0) return anchored;
        return IsTank(role) ? null : flexSoakerTower(role, state.TowerSoakers);
    }

    public static int? FlexFillsTowersNorthToSouth(PartyRole role, IReadOnlyList<int> towerSoakers)
    {
        var need = towerSoakers.Select(n => n - 1).ToArray();
        foreach (var flex in FlexFillOrder)
        {
            var tower = Array.FindIndex(need, n => n > 0);
            need[tower]--;
            if (flex == role) return tower;
        }
        return null;
    }

    public static int? FlexLeavesALoneHomeTowerForTheBiggest(PartyRole role, IReadOnlyList<int> towerSoakers)
    {
        var home = Array.IndexOf(FlexHomeTowers, role);
        if (home < 0) return null;
        if (towerSoakers[home] > 1) return home;
        return towerSoakers.ToList().FindIndex(n => n >= 3);
    }

    private static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;

    private Vector3 OutsideTheCentreLine(PartyRole role)
    {
        var side = state.TowerSide;
        if (IsTank(role))
            return new(-side * (state.TowersFire ? 7f : 13f), 0, role == PartyRole.MainTank ? -5.5f : 5.5f);
        var tower = TowerOf(role)!.Value;
        if (state.TowersFire) return new(side * 7f, 0, TowerZ[tower]);
        return tower == 1 ? new(side * 15.5f, 0, 0) : new(side * 14f, 0, TowerZ[tower]);
    }

    private Vector3 IntoTheCentreLine(PartyRole role)
    {
        var side = IsTank(role) ? -state.TowerSide : state.TowerSide;
        return new(side * 0.5f, 0, IsTank(role) ? (role == PartyRole.MainTank ? -5.5f : 5.5f) : TowerZ[TowerOf(role)!.Value]);
    }

    public sealed record Layout(
        PartyRole[] CongaOrder,
        float CongaSpacing,
        float CongaAcross,
        Func<float, float, Vector3> Spot,
        float[][] FireSpread,
        float[][] LightningSpread)
    {
        public static readonly Layout WestEast = new(
            CongaOrder:
            [
                PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.MainTank,
                PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.ShieldHealer, PartyRole.CasterDps,
            ],
            CongaSpacing: 1.5f,
            CongaAcross: 1.5f,
            Spot: (along, across) => new(along, 0, across),
            FireSpread: [[-0.8f, 0.8f], [0.8f, -0.8f]],
            LightningSpread: [[-2.5f, 2f], [2f, -2.5f]]);

        public static readonly Layout NorthSouth = new(
            CongaOrder:
            [
                PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
                PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
            ],
            CongaSpacing: 2f,
            CongaAcross: -5f,
            Spot: (along, across) => new(across, 0, along),
            FireSpread: [[0.8f, -0.8f], [-0.8f, 0.8f]],
            LightningSpread: [[2.5f, -2f], [-2.5f, 2f]]);
    }
}
