using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Fru;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class FruCyclonicBreakDanceTests
{
    private const float SinsmiteRadius = 6f;

    private static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
    private static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    [Test]
    public void LightningSpreadSlidesSupportsCounterClockwiseAndDpsClockwise()
    {
        Assert.Multiple(() =>
        {
            foreach (var role in Supports)
                Assert.That(Turn(role, FruCyclonicBreakDance.Spread), Is.EqualTo(-22.5f).Within(0.01f), $"{role}");
            foreach (var role in Dps)
                Assert.That(Turn(role, FruCyclonicBreakDance.Spread), Is.EqualTo(22.5f).Within(0.01f), $"{role}");
        });
    }

    [Test]
    public void FirePairsSlideTheSameWayAsTheSpread()
    {
        Assert.Multiple(() =>
        {
            foreach (var role in Supports.Concat(Dps))
                Assert.That(Turn(role, FruCyclonicBreakDance.PairUp), Is.EqualTo(Turn(role, FruCyclonicBreakDance.Spread)).Within(0.01f), $"{role}");
        });
    }

    [Test]
    public void TheDodgeOfTheTurnedConesGoesClockwiseForEveryone()
    {
        Assert.Multiple(() =>
        {
            foreach (var role in Supports.Concat(Dps))
                Assert.That(Turn(role, FruCyclonicBreakDance.Clockwise), Is.EqualTo(22.5f).Within(0.01f), $"{role}");
        });
    }

    [Test]
    public void NoTwoSinsmiteSpreadsOverlap()
    {
        var roles = Supports.Concat(Dps).ToArray();
        Assert.Multiple(() =>
        {
            foreach (var a in roles)
            foreach (var b in roles.Where(b => b > a))
                Assert.That(Vector3.Distance(FruCyclonicBreakDance.Spread(a), FruCyclonicBreakDance.Spread(b)),
                    Is.GreaterThan(SinsmiteRadius + 0.5f), $"{a} and {b}");
        });
    }

    private static float Turn(PartyRole role, Func<PartyRole, Vector3> at)
    {
        var from = Bearing(FruCyclonicBreakDance.Spoke(role));
        var to = Bearing(at(role));
        return ((to - from) % 360f + 540f) % 360f - 180f;
    }

    private static float Bearing(Vector3 p) => MathF.Atan2(p.X, -p.Z) * 180f / MathF.PI;
}
