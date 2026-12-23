using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Umad.P2Forsaken;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class UmadP2ForsakenLineupTests
{
    private const float LinedUp = 8f;

    [TestCase("Kroxy-Rinon 341 (melee flex)", new[] { MeleeDpsB, CasterDps }, new[] { MeleeDpsA, PhysRangedDps })]
    [TestCase("South Flex 341", new[] { MeleeDpsA, PhysRangedDps }, new[] { MeleeDpsB, CasterDps })]
    public void DpsPairsLineUpOnTheirPlansHalf(string strat, PartyRole[] northEast, PartyRole[] southEast)
    {
        var spots = LineupOf(strat);
        Assert.Multiple(() =>
        {
            foreach (var role in northEast) Assert.That(spots[role] is { X: > 1f, Z: < -1f }, $"{role} stands at {spots[role]}, not north-east");
            foreach (var role in southEast) Assert.That(spots[role] is { X: > 1f, Z: > 1f }, $"{role} stands at {spots[role]}, not south-east");
        });
    }

    private static Dictionary<PartyRole, Vector3> LineupOf(string strat)
    {
        var index = ScenarioCatalog.Create().Scenarios.OfType<UmadP2ForsakenScenario>().Single().AiStrats.ToList().FindIndex(a => a.Name == strat);
        var spots = new Dictionary<PartyRole, Vector3>();
        ScenarioRun.Execute(typeof(UmadP2ForsakenScenario), index, 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = LinedUp + 1f,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (!p.Crossed(LinedUp)) return;
                foreach (var role in Enum.GetValues<PartyRole>()) spots[role] = p.Member(role)!.Position;
            },
        });
        return spots;
    }
}
