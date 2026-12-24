using AsuMech.Scenarios.Fru.P3OracleOfDarkness;

namespace AsuMech.Tests;

public class FruP3ApocalypseJpLayoutTests
{
    private static readonly int[] RedAndPurpleSpokes = [5, 6, 7, 0];

    [Test]
    public void LpduSendsSupportsToTheLastSpokeOnRedOrPurpleAndDpsOpposite(
        [Range(0, 3)] int rotation, [Values] bool clockwise)
    {
        var state = FruP3OracleOfDarknessState.ApocalypseRolls.FromNetworkReplay([0, 0, 1, 1, 2, 2, 3, 3], rotation, clockwise)!;
        var supports = FruP3OracleOfDarknessAi.ApocalypseBoxes.Layout.LastToExplodeOnTheGroupsWaymarkColors(state, supports: true);
        var dps = FruP3OracleOfDarknessAi.ApocalypseBoxes.Layout.LastToExplodeOnTheGroupsWaymarkColors(state, supports: false);
        Assert.Multiple(() =>
        {
            Assert.That(RedAndPurpleSpokes, Does.Contain(supports));
            Assert.That(dps, Is.EqualTo((supports + 4) % 8));
            Assert.That(new[] { supports, dps }, Does.Contain(state.Spoke(3)));
        });
    }

    [Test]
    public void LpduKeepsItsBoxesAndItsMainTankBaitAcrossTheCenter()
    {
        var lpdu = FruP3OracleOfDarknessAi.ApocalypseBoxes.Layout.Lpdu;
        Assert.Multiple(() =>
        {
            Assert.That(lpdu.SupportBoxOctant, Is.EqualTo(7f), "supports north-west, DPS south-east");
            Assert.That(lpdu.DarkestDanceTank, Is.EqualTo(AsuMech.Core.Game.Party.PartyRole.MainTank));
            Assert.That(lpdu.BaitsDarkestDanceAcrossTheCenter, Is.True);
        });
    }
}
