using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Tests.FruP2Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Pinned: Hallowed Ray on MT, the blue mirror W at (-20,0), the reds N and E, Banish as pairs on
// the supports.
//
//    7.75 Hallowed Ray from (0,0) at the stack on MT.
//   25.02 Scythe Kick from (7.5,0); tanks and melee around her (MT at (9.3,-1.26)), the rest around
//         the blue mirror.
//   31.37 House of Light from the blue mirror, 31.45 from the Usurper, each at its four nearest.
//   41.42 the reds' House of Light: the healers and ranged at N, tanks and melee at E, each lined up
//         left to right facing out (H1 R1 R2 H2 at N, R1 at (-1.41,-18.31); T1 M1 M2 T2 at E).
//   46.84 Banish pairs, between the reds: MT+M1 (13.1,-5.3), OT+M2 (13.1,3.9), SH+C (5.3,-13.1),
//         RH+R (-3.9,-13.1).
public class FruP2MirrorMirrorScenarioTests
{
    private static NegativeRun<FruP2UsurperOfFrostScenario> MirrorMirror(PartyRole player, Action<FruP2UsurperOfFrostStateOverrides>? tweak = null)
        => Negative<FruP2UsurperOfFrostScenario>(player)
            .Overrides<FruP2UsurperOfFrostStateOverrides>(o =>
            {
                TabMirrorMirror(o);
                o.RayTarget = MainTank;
                o.BlueOctant = 6;
                o.FirstRedOctant = 0;
                o.MirrorBanishPairs = true;
                o.MirrorBanishSupportPairs = true;
                tweak?.Invoke(o);
            });

    [Test]
    public void RayTargetLeavingTheStackDies()
        => MirrorMirror(MainTank)
            .TeleportAt(MirrorMirrorStarts + 7.1f, to: new(10, 0))
            .ShouldKill(ActionId.HallowedRay, MainTank);

    [Test]
    public void HallowedRayLandsWellAfterSevenSeconds()
        => MirrorMirror(MainTank)
            .TeleportAt(MirrorMirrorStarts + 7.6f, to: new(10, 0))
            .ShouldKill(ActionId.HallowedRay, MainTank);

    [Test]
    public void StandingOutsideTheKickHoleDies()
        => MirrorMirror(OffTank)
            .TeleportAt(MirrorMirrorStarts + 30.5f, to: new(3, 5))
            .ShouldKill(ActionId.ScytheKick, OffTank);

    [Test]
    public void MissingTheRedMirrorsHoleDies()
        => MirrorMirror(RegenHealer)
            .TeleportAt(MirrorMirrorStarts + 40.5f, to: new(5, -5))
            .ShouldKill(ActionId.ReflectedScytheKickCast, RegenHealer);

    [Test]
    public void TwoBaitsOnOneSpotAtTheUsurperDie()
        => MirrorMirror(MeleeDpsA)
            .TeleportAt(MirrorMirrorStarts + 31.2f, to: new(9.302f, -1.262f))
            .ShouldKill(ActionId.HouseOfLightDiamondDust, MainTank, MeleeDpsA);

    [Test]
    public void TwoBaitsOnOneSpotAtARedMirrorDie()
        => MirrorMirror(CasterDps)
            .TeleportAt(MirrorMirrorStarts + 40.9f, to: new(-1.414f, -18.315f))
            .ShouldKill(ActionId.HouseOfLightDiamondDust, PhysRangedDps, CasterDps);

    [Test]
    public void BanishPairLeftAloneDies()
        => MirrorMirror(MainTank)
            .TeleportAt(MirrorMirrorStarts + 46.5f, to: new(0, 10))
            .ShouldKill(ActionId.BanishPairs, MainTank);

    [Test]
    public void BanishSpreadsOverlappingDie()
        => MirrorMirror(MainTank, o => o.MirrorBanishPairs = false)
            .TeleportAt(MirrorMirrorStarts + 46.5f, to: new(17.8f, 3.4f))
            .ShouldKill(ActionId.BanishSpread, MainTank, OffTank);
}
