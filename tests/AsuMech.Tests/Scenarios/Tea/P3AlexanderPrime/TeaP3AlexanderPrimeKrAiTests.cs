using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TeaP3AlexanderPrimeKrAiTests
{
    [TestCase(MeleeDpsA, MeleeDpsB)]
    [TestCase(MeleeDpsB, CasterDps)]
    [TestCase(PhysRangedDps, CasterDps)]
    public void EnumerationsPutTheTanksWestTheHealersEastAndTheUnmarkedSouth(PartyRole west, PartyRole east)
    {
        var resolved = new HashSet<PartyRole>();
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), TeaKrStratTests.StratOf(typeof(TeaP3AlexanderPrimeScenario)), 6, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                ((TeaP3AlexanderPrimeStateOverrides)o).Enumeration[west] = true;
                ((TeaP3AlexanderPrimeStateOverrides)o).Enumeration[east] = true;
            },
            Probe = p =>
            {
                bool Near(PartyRole role, float x, float z) => p.Member(role) is { } m && MathF.Abs(m.Position.X - x) < 0.6f && MathF.Abs(m.Position.Z - z) < 0.6f;
                if (Near(west, -5.9f, -0.2f) && Near(east, 5.9f, -0.2f) && Near(MainTank, -6.6f, 1.3f) && Near(ShieldHealer, 6.6f, 1.3f)
                    && TeaP3AlexanderPrimeState.Dps.Where(r => r != west && r != east).All(r => p.Member(r) is { } m && m.Position.Z > 6f))
                    resolved.Add(west);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(resolved, Does.Contain(west));
    }
}
