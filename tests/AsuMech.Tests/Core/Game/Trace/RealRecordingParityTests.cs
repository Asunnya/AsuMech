using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// Every scenario with recorded pulls of its stretch of the fight against them (RecordingParity):
// a HARD difference fails unless recording-parity-baseline.txt accepts it with a reason, and an
// accepted one that no longer shows fails too, so the list stays true. Runs on the machine that
// has the recordings, not in CI.
public class RealRecordingParityTests
{
    private static string BaselinePath
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AsuMech.sln"))) dir = dir.Parent;
            return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("AsuMech.sln not found above the test binaries"),
                "tests", "AsuMech.Tests", "Core", "Game", "Trace", "recording-parity-baseline.txt");
        }
    }

    // Scenario -> accepted finding keys.
    private static Dictionary<string, HashSet<string>> Accepted()
        => File.ReadAllLines(BaselinePath).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('\t')).Where(f => f.Length >= 3)
            .GroupBy(f => f[0]).ToDictionary(g => g.Key, g => g.Select(f => f[1]).ToHashSet());

    public static IEnumerable<TestCaseData> Cases()
        => RecordingParityRun.ReplaysDir() is null ? [] : RecordingParityRun.ScenariosWithRecordings().Select(t => new TestCaseData(t).SetName($"{t.Name} vs its recordings"));

    [Test]
    public void EveryBaselineLineNamesAScenarioAndGivesAReason()
    {
        var names = ScenarioCatalog.Create().Scenarios.Select(s => s.GetType().Name).ToHashSet();
        foreach (var line in File.ReadAllLines(BaselinePath).Where(l => l.Length > 0 && !l.StartsWith('#')))
        {
            var fields = line.Split('\t');
            Assert.That(fields, Has.Length.EqualTo(3), line);
            Assert.That(names, Does.Contain(fields[0]), line);
            Assert.That(fields[2].Trim(), Is.Not.Empty, line);
        }
    }

    [TestCaseSource(nameof(Cases))]
    public void TheScenarioDoesWhatItsRecordingsDo(Type scenarioType)
    {
        FakeGame.Install();
        var result = RecordingParityRun.Run(scenarioType);
        if (result.Pulls.Count == 0) Assert.Ignore("no recorded pull lines up with the scenario");
        TestContext.Out.WriteLine($"{result.Pulls.Count} pull(s): {string.Join(", ", result.Pulls)}");
        TestContext.Out.Write(RecordingParity.Report(result.Findings));
        TestContext.Out.Write(result.Summary);
        var accepted = Accepted().GetValueOrDefault(scenarioType.Name) ?? [];
        var hard = result.Findings.Where(f => f.Strength == ParityStrength.Hard).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(hard.Where(f => !accepted.Contains(f.Key)).Select(f => f.Message), Is.Empty,
                "fix the scenario, or add `<Scenario>\\t<key>\\t<why>` to recording-parity-baseline.txt");
            Assert.That(accepted.Where(k => !hard.Any(f => f.Key == k)), Is.Empty, "accepted but no longer found: drop it from the baseline");
        });
    }
}
