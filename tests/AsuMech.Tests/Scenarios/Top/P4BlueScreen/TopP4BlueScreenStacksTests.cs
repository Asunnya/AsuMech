using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top.P4BlueScreen;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TopP4BlueScreenStacksTests
{
    private static IEnumerable<TestCaseData> Layouts()
        => new[] { TopP4BlueScreenAi.Naur, TopP4BlueScreenAi.Lpdu }.Select(l => new TestCaseData(l).SetArgDisplayNames(l.Name));

    [TestCaseSource(nameof(Layouts))]
    public void EveryPairOfStackTargetsSplitsFourAndFourWithOneTargetPerStack(TopP4BlueScreenAi.Layout layout)
    {
        for (var a = 0; a < PerRole.All.Length; a++)
            for (var b = a + 1; b < PerRole.All.Length; b++)
            {
                PartyRole[] targets = [PerRole.All[a], PerRole.All[b]];
                var west = PerRole.All.Where(r => TopP4BlueScreenAi.StacksWest(layout, targets, r)).ToArray();

                Assert.That(west, Has.Length.EqualTo(4), $"{layout.Name} {targets[0]}+{targets[1]}");
                Assert.That(west.Count(targets.Contains), Is.EqualTo(1), $"{layout.Name} {targets[0]}+{targets[1]}");
            }
    }

    [TestCaseSource(nameof(Layouts))]
    public void WestHalfIsWhoLinesUpWest(TopP4BlueScreenAi.Layout layout)
        => Assert.That(layout.West, Is.EquivalentTo(PerRole.All.Where(r => layout.LineupSpots[r].X < 0)));

    [Test]
    public void LpduSwapsTheRangedAcrossTheLineup()
    {
        Assert.That(TopP4BlueScreenAi.Lpdu.West, Is.EquivalentTo(new[] { MainTank, PhysRangedDps, RegenHealer, MeleeDpsA }));
        Assert.That(TopP4BlueScreenAi.Naur.West, Is.EquivalentTo(new[] { MainTank, CasterDps, RegenHealer, MeleeDpsA }));
    }

    [Test]
    public void SouthMostTargetCrossesAndTheOtherSidesMeleeFills()
    {
        PartyRole[] targets = [MainTank, RegenHealer];

        Assert.That(TopP4BlueScreenAi.StacksWest(TopP4BlueScreenAi.Lpdu, targets, RegenHealer), Is.False);
        Assert.That(TopP4BlueScreenAi.StacksWest(TopP4BlueScreenAi.Lpdu, targets, MeleeDpsB), Is.True);
        Assert.That(TopP4BlueScreenAi.StacksWest(TopP4BlueScreenAi.Lpdu, [OffTank, CasterDps], CasterDps), Is.True);
        Assert.That(TopP4BlueScreenAi.StacksWest(TopP4BlueScreenAi.Lpdu, [OffTank, CasterDps], MeleeDpsA), Is.False);
    }
}
