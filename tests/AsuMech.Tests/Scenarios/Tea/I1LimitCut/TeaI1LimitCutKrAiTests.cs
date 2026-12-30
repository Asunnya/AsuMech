using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.I1LimitCut;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TeaI1LimitCutKrAiTests
{
    private static readonly int Kr = TeaKrStratTests.StratOf(typeof(TeaI1LimitCutScenario));

    private static ScenarioRun Run(int seed, PartyRole player, Action<TeaI1LimitCutStateOverrides> pin, float? stopAt = null, Action<ScenarioProbe>? probe = null)
        => ScenarioRun.Execute(typeof(TeaI1LimitCutScenario), Kr, seed, new ScenarioRunOptions
        {
            PlayerRole = player, StopAt = stopAt, Probe = probe, Overrides = o => pin((TeaI1LimitCutStateOverrides)o),
        });

    // Wider: `-- 'TestRunParameters.Parameter(name="SunnySeeds", value="50")'`.
    [Test]
    public void NumberSixOnTheLampClearsFromEverySeat([Values] PartyRole player)
    {
        var seeds = TestContext.Parameters.Get("SunnySeeds", 2);
        var failed = Enumerable.Range(1, seeds).Select(k => Run(1000 * (int)player + k, player, o => o.SixOnTheLamp = true)).Where(run => !run.Passed).ToList();
        Assert.That(failed, Is.Empty, () => $"{failed.Count}/{seeds} seeds failed:{Environment.NewLine}" + string.Join(Environment.NewLine, failed));
    }

    [Test]
    public void OnlyNumberSixWalksDifferentlyOnTheLamp()
    {
        Dictionary<int, List<Vector2>> Walks(bool lamp)
        {
            var walks = Enumerable.Range(1, 8).ToDictionary(n => n, _ => new List<Vector2>());
            var run = Run(4, MainTank, o => o.SixOnTheLamp = lamp, 26f, p =>
            {
                var state = p.Game.Catalog.Scenarios.OfType<TeaI1LimitCutScenario>().Single().LastState!;
                foreach (var t in (float[])[17f, 19f, 20f, 21f, 22f, 23f, 25f])
                    if (p.Crossed(t))
                        for (var n = 1; n <= 8; n++)
                        {
                            var at = p.Member(state.Numbers[n - 1])!.Position;
                            walks[n].Add(new Vector2(at.X, at.Z));
                        }
            });
            Assert.That(run.Passed, run.ToString);
            return walks;
        }

        var (stepping, standing) = (Walks(false), Walks(true));
        float Apart(int n) => stepping[n].Zip(standing[n], Vector2.Distance).Max();
        Assert.Multiple(() =>
        {
            Assert.That(Apart(6), Is.GreaterThan(1.5f));
            foreach (var n in (int[])[1, 2, 3, 4, 5, 7, 8]) Assert.That(Apart(n), Is.LessThan(0.5f), $"number {n}");
        });
    }

    [Test]
    public void APeerIsToldWhichNumberSixIsPlayed([Values] bool lamp)
    {
        bool? told = null;
        Run(3, MeleeDpsA, o => o.SixOnTheLamp = lamp, 1f, p =>
        {
            if (!p.Crossed(0.5f)) return;
            var scenario = p.Game.Catalog.Scenarios.OfType<TeaI1LimitCutScenario>().Single();
            told = ((TeaI1LimitCutState?)scenario.StartReplay(scenario.BuildReplayStateMessage()!, 0, MainTank, p.World))?.SixOnTheLamp;
        });
        Assert.That(told, Is.EqualTo(lamp));
    }
}
