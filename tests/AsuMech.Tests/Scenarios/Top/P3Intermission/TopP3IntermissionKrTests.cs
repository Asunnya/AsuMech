using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top;
using AsuMech.Scenarios.Top.P3Intermission;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P3Intermission;

public class TopP3IntermissionKrTests
{
    private static readonly int Kr = TopKrTests.StratOf<TopP3IntermissionScenario>();
    private static readonly PartyRole[] SpreadsWestToEast = [RegenHealer, OffTank, MeleeDpsB, ShieldHealer];

    private static void Deal(TopP3IntermissionStateOverrides o)
    {
        foreach (var role in SpreadsWestToEast) o.Debuff[role] = SniperDebuff.Spread;
        foreach (var role in new[] { MainTank, CasterDps }) o.Debuff[role] = SniperDebuff.Stack;
        foreach (var role in new[] { MeleeDpsA, PhysRangedDps }) o.Debuff[role] = SniperDebuff.None;
    }

    [Test]
    public void LinesUpInThePriorityAndSpreadsKeepThatOrder([Values(1, 2, 3)] int seed)
    {
        var spots = BotSpots.At<TopP3IntermissionScenario>(seed, [9f, 17f], Kr, o => Deal((TopP3IntermissionStateOverrides)o));
        Assert.That(PerRole.All.OrderBy(role => spots[9f][role].X), Is.EqualTo(TopKr.Priority));
        float[] homes = [270f, 210f, 150f, 90f];
        foreach (var (role, home) in SpreadsWestToEast.Zip(homes))
            Assert.That(MathF.Abs(TopCompass.Turn(home, TopCompass.Bearing(spots[17f][role]))), Is.LessThan(12f), $"{role} at home");
        Assert.That(spots[17f][MainTank].X, Is.LessThan(0f), "first stack north-west");
        Assert.That(spots[17f][CasterDps].X, Is.GreaterThan(0f), "second stack north-east");
        Assert.That(spots[17f][MeleeDpsA].X, Is.LessThan(0f), "first unmarked with the first stack");
    }

    [Test]
    public void ASpreadTakingTheNextOnesHomeKillsBoth()
        => Negative<TopP3IntermissionScenario>(OffTank, Kr)
            .Seed(1)
            .Overrides<TopP3IntermissionStateOverrides>(Deal)
            .At(29.05f, p => p.Member(OffTank)!.SetPosition(p.Member(MeleeDpsB)!.Position))
            .ShouldKill(ActionId.SniperCannon, OffTank, MeleeDpsB);
}
