using System.Globalization;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Tea;
using AsuMech.Scenarios.Tea.P2BjCc;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Tea.TeaConstants;

namespace AsuMech.Tests;

// The Tollgate strat: both robots stacked in the centre, the MT on Cruise Chaser.
public class TeaP2BjCcTollgateAiTests
{
    private static readonly int Strat = new TeaP2BjCcScenario().AiStrats.ToList().FindIndex(ai => ai is TeaP2BjCcTollgateAi);

    // Wider: `-- 'TestRunParameters.Parameter(name="SunnySeeds", value="50")'`.
    [Test]
    public void EverySeatClears([Values] PartyRole player)
    {
        var seeds = TestContext.Parameters.Get("SunnySeeds", 2);
        var stopAt = TestContext.Parameters.Get("StopAt") is { } text ? float.Parse(text, CultureInfo.InvariantCulture) : (float?)null;
        var failed = Enumerable.Range(1, seeds).Select(k => 1000 * (int)player + k)
            .Select(seed => ScenarioRun.Execute(typeof(TeaP2BjCcScenario), Strat, seed, new ScenarioRunOptions { PlayerRole = player, StopAt = stopAt }))
            .Where(run => !run.Passed).ToList();
        Assert.That(failed, Is.Empty, () => $"{failed.Count}/{seeds} failed:{Environment.NewLine}" + string.Join(Environment.NewLine, failed));
    }

    [Explicit]
    [Test]
    public void Trace()
    {
        var seed = TestContext.Parameters.Get("Seed", 1);
        var next = 0f;
        var run = ScenarioRun.Execute(typeof(TeaP2BjCcScenario), Strat, seed, new ScenarioRunOptions
        {
            PlayerRole = (PartyRole)(seed / 1000),
            Probe = p =>
            {
                if (p.Time < next) return;
                next = p.Time + 0.5f;
                string At(SimCharacter? m) => m is null ? "-" : $"{m.Position.X,5:F1},{m.Position.Z,5:F1}";
                string Nisi(SimCharacter m) => string.Concat(Enum.GetValues<NisiLetter>().Where(l => m.HasStatus(StatusId.FinalDecreeNisi(l))).Select(l => l.ToString()[..1]));
                var robots = p.World.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId is BNpcBaseId.BruteJustice or BNpcBaseId.CruiseChaser or BNpcBaseId.PlasmaShield)
                    .Select(e => $"{e.BNpcBaseId}[{At(e)} r{e.HitboxRadius:F1} f{float.RadiansToDegrees(e.Rotation):F0}]");
                TestContext.Out.WriteLine($"{p.Time,6:F1} " + string.Join(" ", PerRole.All.Select(r => $"{new[] { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" }[(int)r]}({At(p.Member(r))}){Nisi(p.Member(r)!)}")) + " " + string.Join(" ", robots));
            },
        });
        TestContext.Out.WriteLine(run);
    }
}
