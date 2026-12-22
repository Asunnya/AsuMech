using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TopLightPartiesTests
{
    // LPDU: CW priority > M1 - M2 - MT - OT - R1 - R2 - H1 - H2 < CCW priority.
    private static readonly PartyRole[] LpduOrder =
        [MeleeDpsA, MeleeDpsB, MainTank, OffTank, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer];

    [Test]
    public void LpduPrioritySendsTheEarlierOfEachNumberClockwise()
    {
        var split = Split([MeleeDpsA, ShieldHealer], [OffTank, MainTank], [CasterDps, PhysRangedDps], [RegenHealer, MeleeDpsB]);

        Assert.That(Clockwise(split), Is.EquivalentTo(new[] { MeleeDpsA, MainTank, PhysRangedDps, MeleeDpsB }));
        Assert.That(CounterClockwise(split), Is.EquivalentTo(new[] { ShieldHealer, OffTank, CasterDps, RegenHealer }));
    }

    [Test]
    public void LpduPriorityHoldsForEveryPair()
    {
        for (var high = 0; high < LpduOrder.Length; high++)
            for (var low = high + 1; low < LpduOrder.Length; low++)
            {
                var others = LpduOrder.Where((_, i) => i != high && i != low).ToArray();
                var split = Split([LpduOrder[low], LpduOrder[high]], [others[0], others[1]], [others[2], others[3]], [others[4], others[5]]);

                Assert.That(split[LpduOrder[high]], Is.False, $"{LpduOrder[high]} over {LpduOrder[low]} takes north / clockwise");
                Assert.That(split[LpduOrder[low]], Is.True, $"{LpduOrder[low]} under {LpduOrder[high]} takes west / counter-clockwise");
            }
    }

    // LPDU Pantokrator: north MT > M1 > R1 > H1, south OT > M2 > R2 > H2.
    private static readonly PartyRole[] LpduNorthOrder = [MainTank, MeleeDpsA, PhysRangedDps, RegenHealer];
    private static readonly PartyRole[] LpduSouthOrder = [OffTank, MeleeDpsB, CasterDps, ShieldHealer];

    [Test]
    public void LpduPantokratorSwapsTheEarlierOfTwoHoldersInOneGroup()
    {
        var north = TopLightParties.SplitByLpduInLine(Pairs([MainTank, MeleeDpsA], [OffTank, PhysRangedDps], [RegenHealer, ShieldHealer], [CasterDps, MeleeDpsB]));

        Assert.That(north.Where(e => e.Value).Select(e => e.Key), Is.EquivalentTo(new[] { MeleeDpsA, PhysRangedDps, RegenHealer, MeleeDpsB }));
    }

    [Test]
    public void LpduPantokratorGivesEachGroupOneOfEveryNumber()
    {
        foreach (var deal in Deals([.. PerRole.All]))
        {
            var north = TopLightParties.SplitByLpduInLine(Pairs(deal));
            for (var number = 0; number < 4; number++)
            {
                var (a, b) = (deal[number][0], deal[number][1]);
                Assert.That(north[a], Is.Not.EqualTo(north[b]), $"In Line {number + 1}: {a}, {b}");
                var home = TopLightParties.IsLpduNorth(a) ? LpduNorthOrder : LpduSouthOrder;
                if (TopLightParties.IsLpduNorth(a) != TopLightParties.IsLpduNorth(b)) continue;
                var swapper = Array.IndexOf(home, a) < Array.IndexOf(home, b) ? a : b;
                Assert.That(north[swapper], Is.Not.EqualTo(TopLightParties.IsLpduNorth(swapper)), $"{swapper} swaps out of its group");
            }
        }
    }

    private static IEnumerable<PartyRole[][]> Deals(List<PartyRole> left)
    {
        if (left.Count == 0)
        {
            yield return [];
            yield break;
        }
        var first = left[0];
        foreach (var partner in left.Skip(1))
            foreach (var rest in Deals(left.Where(role => role != first && role != partner).ToList()))
                yield return [[first, partner], .. rest];
    }

    private static Func<int, IEnumerable<PartyRole>> Pairs(params PartyRole[][] byNumber) => number => byNumber[number - 1];

    private static Dictionary<PartyRole, bool> Split(params PartyRole[][] byNumber)
        => TopLightParties.SplitByLpduPriority(number => byNumber[number - 1]);

    private static IEnumerable<PartyRole> Clockwise(Dictionary<PartyRole, bool> split) => split.Where(e => !e.Value).Select(e => e.Key);

    private static IEnumerable<PartyRole> CounterClockwise(Dictionary<PartyRole, bool> split) => split.Where(e => e.Value).Select(e => e.Key);
}
