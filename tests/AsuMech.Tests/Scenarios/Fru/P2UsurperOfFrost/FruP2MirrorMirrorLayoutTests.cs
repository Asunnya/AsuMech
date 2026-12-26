using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Tests.FruP2Tab;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class FruP2MirrorMirrorLayoutTests
{
    private static readonly FruP2UsurperOfFrostAi.MirrorMirror.Layout Lpdu = FruP2UsurperOfFrostAi.MirrorMirror.Layout.Lpdu;
    private static readonly FruP2UsurperOfFrostAi.MirrorMirror.Layout LesBin = FruP2UsurperOfFrostAi.MirrorMirror.Layout.LesBin;
    private static readonly Vector3 MeleeRed = new(1, 0, 0);
    private static readonly Vector3 RangedRed = new(0, 0, 1);

    [Test]
    public void LpduFansTheRangedAtTheBlueMirrorWithTheHealersInside()
        => Assert.That(new[] { PhysRangedDps, RegenHealer, ShieldHealer, CasterDps }.Select(Lpdu.BlueMirrorKickBaitDegrees),
            Is.EqualTo(new[] { -78f, -45f, 45f, 78f }));

    [TestCase(1, 80f, 0f, -45f, -85f)]
    [TestCase(-1, -80f, 0f, 45f, 85f)]
    public void LpduMeleeFanAtTheirRedWithTheMainTankTowardsTheRanged(int towardsTheOtherRed, float mainTank, float meleeA, float meleeB, float offTank)
        => Assert.That(new[] { MainTank, MeleeDpsA, MeleeDpsB, OffTank }.Select(role => Lpdu.RedMirrorBaitDegrees(role, towardsTheOtherRed)),
            Is.EqualTo(new[] { mainTank, meleeA, meleeB, offTank }));

    [TestCase(1, -85f, -50f, 0f, 85f)]
    [TestCase(-1, -85f, 0f, 50f, 85f)]
    public void LpduHealersAtTheRangedRedShiftAwayFromTheMelee(int towardsTheOtherRed, float physRanged, float regen, float shield, float caster)
        => Assert.That(new[] { PhysRangedDps, RegenHealer, ShieldHealer, CasterDps }.Select(role => Lpdu.RedMirrorBaitDegrees(role, towardsTheOtherRed)),
            Is.EqualTo(new[] { physRanged, regen, shield, caster }));

    [TestCase(OffTank, MeleeDpsA)]
    [TestCase(MainTank, MeleeDpsB)]
    [TestCase(ShieldHealer, CasterDps)]
    [TestCase(RegenHealer, PhysRangedDps)]
    public void LpduBanishPairsShareASpot(PartyRole support, PartyRole dps)
        => Assert.That(Lpdu.BanishSpot(support, true, MeleeRed, RangedRed), Is.EqualTo(Lpdu.BanishSpot(dps, true, MeleeRed, RangedRed)));

    [Test]
    public void LpduBanishSpreadKeepsEveryoneApartWithTanksAndMeleeOnTheMeleeRedSide()
    {
        var spots = Enum.GetValues<PartyRole>().ToDictionary(role => role, role => Lpdu.BanishSpot(role, false, MeleeRed, RangedRed));
        var towardsMelee = Vector3.Normalize(MeleeRed - RangedRed);
        Assert.Multiple(() =>
        {
            foreach (var (role, spot) in spots)
            {
                Assert.That(Vector3.Dot(spot, towardsMelee) > 0, Is.EqualTo(role is MainTank or OffTank or MeleeDpsA or MeleeDpsB), $"{role} side");
                Assert.That(spots.Where(other => other.Key != role).Min(other => Vector3.Distance(other.Value, spot)), Is.GreaterThan(5f), $"{role} spacing");
            }
        });
    }

    [TestCase(MainTank, MeleeDpsA)]
    [TestCase(OffTank, MeleeDpsB)]
    [TestCase(RegenHealer, PhysRangedDps)]
    [TestCase(ShieldHealer, CasterDps)]
    public void LesBinBanishPairsShareASpot(PartyRole support, PartyRole dps)
        => Assert.That(LesBin.BanishSpot(support, true, MeleeRed, RangedRed), Is.EqualTo(LesBin.BanishSpot(dps, true, MeleeRed, RangedRed)));

    [Test]
    public void LesBinPlaysBanishBetweenTheRedsWithEachGroupOnItsOwnSide([Values] bool pairs, [Values] bool rangedClockwise)
    {
        var (melee, ranged) = rangedClockwise ? (MeleeRed, RangedRed) : (RangedRed, MeleeRed);
        var between = Vector3.Normalize(melee + ranged);
        var towardsMelee = Vector3.Normalize(melee - ranged);
        var spots = Enum.GetValues<PartyRole>().ToDictionary(role => role, role => LesBin.BanishSpot(role, pairs, melee, ranged));
        Assert.Multiple(() =>
        {
            foreach (var (role, spot) in spots)
            {
                Assert.That(Vector3.Dot(spot, between), Is.GreaterThan(2f), $"{role} on the reds' side");
                Assert.That(Vector3.Dot(spot, towardsMelee) > 0, Is.EqualTo(role is MainTank or OffTank or MeleeDpsA or MeleeDpsB), $"{role} side");
                Assert.That(spot.Length(), Is.LessThan(19f), $"{role} in the arena");
                Assert.That(spots.Values.Where(other => other != spot).Min(other => Vector3.Distance(other, spot)), Is.GreaterThan(7f), $"{role} spacing");
            }
            Assert.That(spots.Values.Distinct().Count(), Is.EqualTo(pairs ? 4 : 8));
        });
    }

    [TestCase(true, OffTank, RegenHealer)]
    [TestCase(false, MainTank, ShieldHealer)]
    public void LesBinKeepsTheLineupFacingOutSoTheInnerSeatsStayNextToTheOtherGroup(bool rangedClockwise, PartyRole innerTank, PartyRole innerHealer)
    {
        var (melee, ranged) = rangedClockwise ? (MeleeRed, RangedRed) : (RangedRed, MeleeRed);
        float FromTheMiddle(PartyRole role) => MathF.Abs(Vector3.Dot(LesBin.BanishSpot(role, false, melee, ranged), Vector3.Normalize(melee - ranged)));
        Assert.Multiple(() =>
        {
            Assert.That(FromTheMiddle(innerTank), Is.LessThan(FromTheMiddle(innerTank == MainTank ? OffTank : MainTank)));
            Assert.That(FromTheMiddle(innerHealer), Is.LessThan(FromTheMiddle(innerHealer == RegenHealer ? ShieldHealer : RegenHealer)));
        });
    }
}
