using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Tests.FruP2Tab;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class FruP2MirrorMirrorLayoutTests
{
    private static readonly FruP2UsurperOfFrostAi.MirrorMirror.Layout Lpdu = FruP2UsurperOfFrostAi.MirrorMirror.Layout.Lpdu;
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
}
