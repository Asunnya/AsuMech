using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Tests.FruP2Tab;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class FruP2LightRampantLayoutTests
{
    private static readonly FruP2UsurperOfFrostAi.LightRampant.Layout Lpdu = FruP2UsurperOfFrostAi.LightRampant.Layout.Lpdu;

    [TestCase(RegenHealer, MeleeDpsA, TestName = "A support starts north of a DPS")]
    [TestCase(OffTank, PhysRangedDps, TestName = "Any support starts north of any DPS")]
    [TestCase(RegenHealer, ShieldHealer, TestName = "Two supports: H1 before H2")]
    [TestCase(ShieldHealer, MainTank, TestName = "Two supports: H2 before MT")]
    [TestCase(MainTank, OffTank, TestName = "Two supports: MT before OT")]
    [TestCase(PhysRangedDps, CasterDps, TestName = "Two DPS: R1 before R2")]
    [TestCase(CasterDps, MeleeDpsA, TestName = "Two DPS: R2 before M1")]
    [TestCase(MeleeDpsA, MeleeDpsB, TestName = "Two DPS: M1 before M2")]
    public void LpduHammerBaiterPriority(PartyRole north, PartyRole south)
    {
        foreach (var state in new[] { Baiting(north, south), Baiting(south, north) })
            Assert.Multiple(() =>
            {
                Assert.That(FruP2UsurperOfFrostAi.LightRampant.Layout.LpduBaitsStartingNorth(state, north), Is.True);
                Assert.That(FruP2UsurperOfFrostAi.LightRampant.Layout.LpduBaitsStartingNorth(state, south), Is.False);
                Assert.That(Lpdu.HammerBaiterJoinsTheNorthParty(state, north), Is.False);
                Assert.That(Lpdu.HammerBaiterJoinsTheNorthParty(state, south), Is.True);
            });
    }

    [Test]
    public void LpduPuddlesStartNorthAndSouthAndRotateClockwise()
    {
        var state = Baiting(RegenHealer, MeleeDpsA);
        float[] radii = [8f, 9f, 11f, 13f, 15f];
        Assert.Multiple(() =>
        {
            for (var dropped = 0; dropped < radii.Length; dropped++)
            {
                var north = Lpdu.HammerSpot(state, RegenHealer, dropped);
                var south = Lpdu.HammerSpot(state, MeleeDpsA, dropped);
                Assert.That(DegreesClockwiseFromNorth(north), Is.EqualTo(36f * dropped).Within(0.01f), $"north puddle {dropped}");
                Assert.That(north.Length(), Is.EqualTo(radii[dropped]).Within(0.001f), $"north puddle {dropped} radius");
                Assert.That(Vector3.Distance(south, -north), Is.LessThan(0.001f), $"south puddle {dropped}");
            }
        });
    }

    private static float DegreesClockwiseFromNorth(Vector3 p) => (MathF.Atan2(p.X, -p.Z) * 180f / MathF.PI + 360f) % 360f;

    private static FruP2UsurperOfFrostState.LightRampantRolls Baiting(PartyRole first, PartyRole second)
        => FruP2UsurperOfFrostState.LightRampantRolls.FromNetworkReplay(
            [.. Enum.GetValues<PartyRole>().Where(role => role != first && role != second), first, second], northOrbsFirst: true, pairs: false)!;
}
