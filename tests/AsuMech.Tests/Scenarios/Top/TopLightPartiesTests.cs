using AsuMech.Core.Game.Party;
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

    private static Dictionary<PartyRole, bool> Split(params PartyRole[][] byNumber)
        => TopLightParties.SplitByLpduPriority(number => byNumber[number - 1]);

    private static IEnumerable<PartyRole> Clockwise(Dictionary<PartyRole, bool> split) => split.Where(e => !e.Value).Select(e => e.Key);

    private static IEnumerable<PartyRole> CounterClockwise(Dictionary<PartyRole, bool> split) => split.Where(e => e.Value).Select(e => e.Key);
}
