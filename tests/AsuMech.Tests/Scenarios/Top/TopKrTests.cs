using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top;
using AsuMech.Scenarios.Top.P1Pantokrator;
using AsuMech.Scenarios.Top.P1ProgramLoop;
using AsuMech.Scenarios.Top.P2LimitlessSynergy;
using AsuMech.Scenarios.Top.P2Opener;
using AsuMech.Scenarios.Top.P2PartySynergy;
using AsuMech.Scenarios.Top.P3HelloWorld;
using AsuMech.Scenarios.Top.P3Intermission;
using AsuMech.Scenarios.Top.P3Monitors;
using AsuMech.Scenarios.Top.P4BlueScreen;
using AsuMech.Scenarios.Top.P5Delta;
using AsuMech.Scenarios.Top.P5Omega;
using AsuMech.Scenarios.Top.P5Sigma;
using AsuMech.Scenarios.Top.P6AlphaOmega;
using AsuMech.Scenarios.Top.P6WaveCannon2;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests.Scenarios.Top;

public class TopKrTests
{
    public static int StratOf<TScenario>() where TScenario : IScenario, new()
        => new TScenario().AiStrats.Select((ai, index) => (ai, index)).Single(s => s.ai.Name == TopKr.Name).index;

    private static readonly IScenario[] Scenarios =
    [
        new TopP1ProgramLoopScenario(), new TopP1PantokratorScenario(), new TopP2OpenerScenario(),
        new TopP2PartySynergyScenario(), new TopP2LimitlessSynergyScenario(),
        new TopP3IntermissionScenario(), new TopP3HelloWorldScenario(), new TopP3MonitorsScenario(),
        new TopP4BlueScreenScenario(), new TopP5DeltaScenario(), new TopP5SigmaScenario(),
        new TopP5OmegaScenario(), new TopP6AlphaOmegaScenario(), new TopP6WaveCannon2Scenario(),
    ];

    [TestCaseSource(nameof(Scenarios))]
    public void EveryScenarioListsTheStratOnceAndLast(IScenario scenario)
    {
        var names = scenario.AiStrats.Select(ai => ai.Name).ToList();
        Assert.That(names.Count(name => name == TopKr.Name), Is.EqualTo(1));
        Assert.That(names[^1], Is.EqualTo(TopKr.Name));
    }

    [Test]
    public void TheLaterOfEachPairInThePriorityTakesTheOtherSide()
    {
        PartyRole[][] pairs = [[ShieldHealer, CasterDps], [OffTank, MainTank], [MeleeDpsA, RegenHealer], [PhysRangedDps, MeleeDpsB]];
        var later = TopKr.SplitByInLine(number => pairs[number - 1]);
        Assert.That(later.Where(split => split.Value).Select(split => split.Key),
            Is.EquivalentTo(new[] { ShieldHealer, OffTank, MeleeDpsA, PhysRangedDps }));
    }

    public static void ExpectAt(IReadOnlyDictionary<PartyRole, Vector2> spots, PartyRole role, Vector2 expected, float within = 1f)
        => Assert.That(Vector2.Distance(spots[role], expected), Is.LessThan(within),
            $"{role} at ({spots[role].X:F1},{spots[role].Y:F1}), expected ({expected.X:F1},{expected.Y:F1})");
}
