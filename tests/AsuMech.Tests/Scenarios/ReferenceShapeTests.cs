using AsuMech.Core.Game;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// Every area the sim resolves against the reference shape of the same action (sources in
// datalogs/reference-shapes or $ANOMECH_REFERENCE_SHAPES). A difference fails unless
// reference-shape-baseline.txt accepts it with a reason.
public class ReferenceShapeTests
{
    private static string BaselinePath
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AsuMech.sln"))) dir = dir.Parent;
            return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("AsuMech.sln not found above the test binaries"),
                "tests", "AsuMech.Tests", "Scenarios", "reference-shape-baseline.txt");
        }
    }

    private static Dictionary<string, HashSet<string>> Accepted()
        => File.ReadAllLines(BaselinePath).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('\t')).Where(f => f.Length >= 3)
            .GroupBy(f => f[0]).ToDictionary(g => g.Key, g => g.Select(f => f[1]).ToHashSet());

    private static IEnumerable<TestCaseData> Scenarios()
        => ScenarioCatalog.Create().Scenarios.Where(s => s.AiStrats.Count > 0).Select(s => s.GetType()).Distinct().OrderBy(t => t.Name)
            .Select(t => new TestCaseData(t).SetName(t.Name));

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

    [TestCaseSource(nameof(Scenarios))]
    public void EveryAreaMatchesItsReferenceShape(Type scenarioType)
    {
        var root = ReferenceShapes.Dir();
        if (root is null) Assert.Ignore("no reference sources in datalogs/reference-shapes or $ANOMECH_REFERENCE_SHAPES");
        var reference = ReferenceShapes.Load(root!);

        var seen = new Dictionary<uint, List<AoeShape>>();
        void OnQuery(AoeQuery q)
        {
            if (!seen.TryGetValue(q.ActionId, out var list)) seen[q.ActionId] = list = [];
            foreach (var shape in ReferenceShapes.SimShapes(q))
                if (!list.Contains(shape)) list.Add(shape);
        }
        AoeQuery.Evaluated += OnQuery;
        ScenarioRun run;
        try { run = ScenarioRun.Execute(scenarioType, 0, 1, new ScenarioRunOptions { WriteArtifactsOnFailure = false }); }
        finally { AoeQuery.Evaluated -= OnQuery; }
        Assume.That(run.Failure, Is.Null, () => run.Failure!);

        var problems = new Dictionary<string, string>();
        var compared = 0;
        var unknown = new List<string>();
        foreach (var (id, shapes) in seen.OrderBy(s => s.Key))
        {
            var name = $"{Natives.Data.ActionName(id)} ({id})";
            if (shapes.Count == 0) continue;
            if (!reference.TryGetValue(id, out var theirs)) { unknown.Add(name); continue; }
            compared++;
            if (shapes.Any(s => theirs.Any(t => t.Shape.Matches(s)))) continue;
            problems[$"shape {id}"] = $"{name}: sim {string.Join(" / ", shapes)}, reference {string.Join("; ", theirs.Select(t => $"{t.Shape} ({t.Source})"))}";
        }
        TestContext.Out.WriteLine($"{scenarioType.Name}: {compared} areas compared, {unknown.Count} without a reference shape");
        if (unknown.Count > 0) TestContext.Out.WriteLine("no reference shape: " + string.Join(", ", unknown));

        var accepted = Accepted().GetValueOrDefault(scenarioType.Name, []);
        var unexpected = problems.Where(p => !accepted.Contains(p.Key)).Select(p => $"[{p.Key}] {p.Value}")
            .Concat(accepted.Where(k => !problems.ContainsKey(k)).Select(k => $"[{k}] accepted in reference-shape-baseline.txt but no longer differs"))
            .ToList();
        Assert.That(unexpected, Is.Empty, () => string.Join(Environment.NewLine, unexpected));
    }
}
