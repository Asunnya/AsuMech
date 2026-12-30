using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Ucob.UcobConstants;

namespace AsuMech.Scenarios.Ucob.P3Tenstrike;

public sealed class UcobP3TenstrikeKrAi : UcobP3TenstrikeAi, IUcobStrat
{
    public override string Name => "KR";
    public UcobMarkers Markers => UcobMarkers.Korean;

    private const int West = 0;
    private const int East = 1;
    private const int South = 2;
    private const float ClearOfTheSecondHatch = 10f;
    private const float OutOfTheHatches = 19f;

    private static readonly PartyRole[][] ArmsFromTheTop =
    [
        [CasterDps, ShieldHealer, MeleeDpsB, OffTank],
        [PhysRangedDps, RegenHealer, MeleeDpsA, MainTank],
    ];
    private static readonly Vector2[] WestArmFromTheTop = [new(-8.6f, -2.3f), new(-6.9f, 1.1f), new(-5.1f, 4.3f), new(-3f, 7.5f)];
    private static readonly Vector2[] NeurolinksWestEastSouth = [.. UcobMarkers.Korean.Place(Geometry.Neurolinks).OrderBy(n => n.Y > 0f).ThenBy(n => n.X)];
    private static readonly float[] WestRimFromTheTop = [265f, 246f, 227f, 208f];
    private static readonly float[] AlongTheNorth = [255f, 325f, 395f, 465f];
    private static readonly float[] AlongTheSouth = [75f, 145f, 215f, 285f];
    private static readonly Vector2 BetweenOneAndTwo = new(0f, -7f);

    private PartyRole[] cutters = [];

    protected override IReadOnlyList<Vector2> Neurolinks => NeurolinksWestEastSouth;
    protected override float[] ShakerBearings => AlongTheNorth;
    protected override float ShakerArcStart => 240f;
    protected override float ShakerArcEnd => 480f;
    protected override float FirstShakerRadius => 18f;
    protected override Vector2 WaitingSpot => NeurolinksWestEastSouth[South];
    protected override float[] SecondShakerBearings => AlongTheSouth;
    protected override float SecondShakerArcStart => 60f;
    protected override float SecondShakerArcEnd => 300f;
    protected override float SecondShakerRadius => 11.5f;
    protected override Vector2 SecondWaitingSpot => BetweenOneAndTwo;

    protected override void AssignHatchesAndEdges()
    {
        var hatches = new PartyRole[3];
        cutters = new PartyRole[3];
        for (var own = West; own <= East; own++)
        {
            var marked = ArmsFromTheTop[own].Where(state.HatchTargets.Contains).ToList();
            var free = ArmsFromTheTop[own].Except(marked).ToList();
            var other = East - own;
            if (marked.Count > 0) hatches[own] = marked[0];
            if (marked.Count > 1) hatches[South] = marked[^1];
            if (marked.Count > 2) hatches[other] = marked[1];

            cutters[own] = free[0];
            if (marked.Count is 0 or 2) cutters[South] = free[^1];
        }
        hatchByNeurolink = hatches;
        waitingAtEdge = ArmsFromTheTop.SelectMany(arm => arm).Except(state.HatchTargets).ToList();
    }

    protected override Vector2?[] HomeSpots()
    {
        var spots = new Vector2?[8];
        foreach (var role in Enum.GetValues<PartyRole>()) spots[(int)role] = HomeSpot(role);
        return spots;
    }

    protected override Vector2 WaitsThroughTheFirstHatches(int edge)
    {
        var (arm, fromTheTop) = PlaceInTheV(waitingAtEdge[edge]);
        return OnArm(arm, AtBearing(WestRimFromTheTop[fromTheTop], OutOfTheHatches));
    }

    protected override PartyRole CutsIntoNeurolink(int neurolink) => cutters[neurolink];

    protected override Vector2 OutBehind(Vector2 neurolink) => Vector2.Normalize(neurolink) * (neurolink.Length() + ClearOfTheSecondHatch);

    protected override float BearingToAssignFrom(PartyRole role)
    {
        for (var i = 0; i < Neurolinks.Count; i++)
            if (hatchByNeurolink[i] == role || cutters[i] == role) return BearingOf(Neurolinks[i]);
        return BearingOf(HomeSpot(role));
    }

    private static Vector2 HomeSpot(PartyRole role)
    {
        var (arm, fromTheTop) = PlaceInTheV(role);
        return OnArm(arm, WestArmFromTheTop[fromTheTop]);
    }

    private static (int Arm, int FromTheTop) PlaceInTheV(PartyRole role)
    {
        var arm = ArmsFromTheTop[West].Contains(role) ? West : East;
        return (arm, Array.IndexOf(ArmsFromTheTop[arm], role));
    }

    private static Vector2 OnArm(int arm, Vector2 westSpot) => arm == West ? westSpot : westSpot with { X = -westSpot.X };
}
