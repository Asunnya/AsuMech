using System.Numerics;
using AsuMech.Scenarios;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Umad.P3BlackHole;
using static AsuMech.Core.Game.Party.PartyRole;
using Scenario = AsuMech.Scenarios.Umad.P3BlackHole.UmadP3BlackHoleScenario;

namespace AsuMech.Tests;

// Big Kefka pinned north for the stomps, so his west is the map's west.
public class UmadP3BlackHoleLpduAiTests
{
    private const float FirstTowersLand = 150.6f;
    private static readonly int Lpdu = new Scenario().AiStrats.Select(a => a.Name).ToList().IndexOf("EU · LPDU");

    [TestCase(MeleeDpsA, new[] { MainTank, OffTank }, new[] { RegenHealer, ShieldHealer })]
    [TestCase(MainTank, new[] { MeleeDpsA, MeleeDpsB }, new[] { PhysRangedDps, CasterDps })]
    public void TheTowerRoleSplitsTanksOrMeleesWestHealersOrRangedEast(PartyRole firstStack, PartyRole[] west, PartyRole[] east)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(Scenario), Lpdu, seed: 1, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (UmadP3BlackHoleStateOverrides)o;
                overrides.KefkaPositions[4] = Direction.N;
                overrides.StackTargets = firstStack.IsDps() ? [firstStack, MainTank] : [firstStack, MeleeDpsA];
            },
            Probe = p =>
            {
                if (!p.Crossed(FirstTowersLand)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString());
        foreach (var role in west) Assert.That(at[role].X, Is.LessThan(-8f), $"{role} at {at[role]}");
        foreach (var role in east) Assert.That(at[role].X, Is.GreaterThan(8f), $"{role} at {at[role]}");
    }
}
