using System.Reflection;
using System.Text.RegularExpressions;
using AsuMech.Core.Game;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// Every id a scenario names or sends is a real row of the game's sheets, and every area agrees with
// the omen the game draws for it: a fanNNN omen is a cone of NNN degrees, a sircle_OOII omen a donut
// (or circleOOII) whose inner radius is II/OO of its outer one, general02 a line and general_1 a circle. A mismatch fails unless game-data-baseline.txt
// accepts it with a reason.
public class GameDataIdTests
{
    private const string OmenDir = "vfx/omen/eff/";
    private static readonly Regex FanOmen = new(@"fan(?<angle>\d{3})");
    private static readonly Regex DonutOmen = new(@"(si(r)?cle_|circle)(?<outer>\d{2})(?<inner>\d{2})");
    private static readonly Regex RectOmen = new(@"^general02");
    private static readonly Regex CircleOmen = new(@"^(general_1|gl_circle)");

    private static readonly Dictionary<string, (string Sheet, Func<uint, bool> Exists)> IdClasses = new()
    {
        ["ActionId"] = ("Action", DataminingGameData.ActionExists),
        ["StatusId"] = ("Status", id => SimOnlyStatus.Is((ushort)id) || DataminingGameData.StatusExists(id)),
        ["BNpcBaseId"] = ("BNpcBase", DataminingGameData.BNpcBaseExists),
        ["BNpcNameId"] = ("BNpcName", DataminingGameData.BNpcNameExists),
        ["TetherId"] = ("Channeling", DataminingGameData.ChannelingExists),
        ["LockonId"] = ("Lockon", DataminingGameData.LockonExists),
        ["KnockbackId"] = ("Knockback", DataminingGameData.KnockbackExists),
    };

    private static string BaselinePath
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AsuMech.sln"))) dir = dir.Parent;
            return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("AsuMech.sln not found above the test binaries"),
                "tests", "AsuMech.Tests", "Scenarios", "game-data-baseline.txt");
        }
    }

    private static Dictionary<string, HashSet<string>> Accepted()
        => File.ReadAllLines(BaselinePath).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('\t')).Where(f => f.Length >= 3)
            .GroupBy(f => f[0]).ToDictionary(g => g.Key, g => g.Select(f => f[1]).ToHashSet());

    private static IEnumerable<TestCaseData> Scenarios()
        => ScenarioCatalog.Create().Scenarios.Where(s => s.AiStrats.Count > 0).Select(s => s.GetType()).Distinct().OrderBy(t => t.Name)
            .Select(t => new TestCaseData(t).SetName(t.Name));

    private static IEnumerable<Type> IdClassTypes()
        => typeof(ScenarioCatalog).Assembly.GetTypes()
            .Where(t => t.IsNested && IdClasses.ContainsKey(t.Name) && t.Namespace?.StartsWith("AsuMech.Scenarios", StringComparison.Ordinal) == true);

    private static string Owner(Type idClass) => idClass.DeclaringType!.Name;

    [Test]
    public void EveryBaselineLineNamesAScenarioOrConstantsClassAndGivesAReason()
    {
        var names = ScenarioCatalog.Create().Scenarios.Select(s => s.GetType().Name).Concat(IdClassTypes().Select(Owner)).ToHashSet();
        foreach (var line in File.ReadAllLines(BaselinePath).Where(l => l.Length > 0 && !l.StartsWith('#')))
        {
            var fields = line.Split('\t');
            Assert.That(fields, Has.Length.EqualTo(3), line);
            Assert.That(names, Does.Contain(fields[0]), line);
            Assert.That(fields[2].Trim(), Is.Not.Empty, line);
        }
    }

    [Test]
    public void EveryIdConstantNamesARow()
    {
        FakeGame.Install();
        var accepted = Accepted();
        var problems = new List<string>();
        var checkedCount = 0;
        foreach (var idClass in IdClassTypes().OrderBy(t => t.FullName))
        {
            var (sheet, exists) = IdClasses[idClass.Name];
            foreach (var field in idClass.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.FieldType != typeof(uint) && field.FieldType != typeof(ushort) && field.FieldType != typeof(int) && field.FieldType != typeof(byte)) continue;
                var id = Convert.ToUInt32(field.GetValue(null));
                if (id == 0) continue;
                checkedCount++;
                if (exists(id)) continue;
                var key = $"{idClass.Name}.{field.Name}";
                if (accepted.GetValueOrDefault(Owner(idClass), []).Contains(key)) continue;
                problems.Add($"{Owner(idClass)}\t{key}\t{sheet} has no row {id}");
            }
        }
        TestContext.Out.WriteLine($"{checkedCount} id constants checked");
        Assert.That(problems, Is.Empty, () => string.Join("\n", problems));
    }

    [TestCaseSource(nameof(Scenarios))]
    public void EveryIdAndAreaTheSimSendsMatchesTheGameData(Type scenarioType)
    {
        var shapes = new Dictionary<uint, List<AoeShape>>();
        void OnQuery(AoeQuery q)
        {
            if (!shapes.TryGetValue(q.ActionId, out var list)) shapes[q.ActionId] = list = [];
            foreach (var shape in ReferenceShapes.SimShapes(q))
                if (!list.Contains(shape)) list.Add(shape);
        }
        IReadOnlyList<Dictionary<string, string>> rows = [];
        IReadOnlySet<string> vfx = new HashSet<string>();
        AoeQuery.Evaluated += OnQuery;
        ScenarioRun run;
        try
        {
            run = ScenarioRun.Execute(scenarioType, 0, 1, new ScenarioRunOptions
            {
                WriteArtifactsOnFailure = false,
                Finished = fake => (rows, vfx) = (fake.Timeline.Rows.ToList(), fake.Vfx.Paths.ToHashSet()),
            });
        }
        finally { AoeQuery.Evaluated -= OnQuery; }
        Assume.That(run.Failure, Is.Null, () => run.Failure!);

        var problems = new Dictionary<string, string>();
        foreach (var row in rows)
        {
            var id = row["id"];
            switch (row["kind"])
            {
                case "cast" or "ability" or "impact" when uint.TryParse(id, out var action) && !DataminingGameData.ActionExists(action):
                    problems.TryAdd($"action {action}", $"{row["kind"]} of action {action} by {row["actor_name"]}: no Action row");
                    break;
                case "status_gain" when ushort.TryParse(id, out var status) && !SimOnlyStatus.Is(status) && !DataminingGameData.StatusExists(status):
                    problems.TryAdd($"status {status}", $"status {status} on {row["actor_name"]}: no Status row");
                    break;
                case "spawn" when uint.TryParse(id, out var bnpc) && !DataminingGameData.BNpcBaseExists(bnpc):
                    problems.TryAdd($"bnpc {bnpc}", $"spawn of {row["actor_name"]} with BNpcBase {bnpc}: no BNpcBase row");
                    break;
                case "ac" or "ac_target" when id == "0x22" && Param(row, 0) is var lockon && !DataminingGameData.LockonExists(lockon):
                    problems.TryAdd($"lockon {lockon}", $"head marker {lockon} on {row["actor_name"]}: no Lockon row");
                    break;
                case "ac" or "ac_target" when id == "0x23" && Param(row, 1) is var tether && !DataminingGameData.ChannelingExists(tether):
                    problems.TryAdd($"tether {tether}", $"tether {tether} from {row["actor_name"]}: no Channeling row");
                    break;
            }
        }

        var omens = DataminingGameData.OmenPaths();
        foreach (var path in vfx.Where(p => p.StartsWith(OmenDir, StringComparison.Ordinal)))
        {
            var name = Path.GetFileNameWithoutExtension(path[OmenDir.Length..]);
            if (!omens.Contains(name)) problems.TryAdd($"omen {name}", $"omen {path}: no Omen row has this path");
        }

        var compared = 0;
        foreach (var (actionId, sim) in shapes.OrderBy(s => s.Key))
        {
            if (sim.Count == 0 || Natives.Data.Action(actionId) is not { } action) continue;
            if (action.OmenPath is not { Length: > 0 } omen || OmenShape(omen, action.EffectRange) is not { } drawn) continue;
            compared++;
            if (sim.Any(s => Agrees(s, drawn))) continue;
            problems[$"shape {actionId}"] = $"{action.Name} ({actionId}): sim {string.Join(" / ", sim)}, omen {omen} draws {drawn}";
        }
        TestContext.Out.WriteLine($"{scenarioType.Name}: {rows.Count} rows, {compared} areas compared with their omen");

        var accepted = Accepted().GetValueOrDefault(scenarioType.Name, []);
        var unexpected = problems.Where(p => !accepted.Contains(p.Key)).Select(p => $"{scenarioType.Name}\t{p.Key}\t{p.Value}").ToList();
        Assert.That(unexpected, Is.Empty, () => string.Join("\n", unexpected));
    }

    // A fan omen says the cone's angle and a sircle omen the donut's proportions; the radius comes from the sheet.
    internal static AoeShape? OmenShape(string omen, float outer)
    {
        if (FanOmen.Match(omen) is { Success: true } fan)
            return new AoeShape(ShapeKind.Cone, outer, int.Parse(fan.Groups["angle"].Value) / 2f);
        if (DonutOmen.Match(omen) is { Success: true } donut && int.Parse(donut.Groups["outer"].Value) is var o and > 0)
            return new AoeShape(ShapeKind.Donut, outer * int.Parse(donut.Groups["inner"].Value) / o, outer);
        if (RectOmen.IsMatch(omen)) return new AoeShape(ShapeKind.Rect, outer);
        if (CircleOmen.IsMatch(omen)) return new AoeShape(ShapeKind.Circle, outer);
        return null;
    }

    [TestCase("gl_fan060_1bf", "cone r40 60°")]
    [TestCase("m0070_fan120_0h", "cone r40 120°")]
    [TestCase("gl_sircle_2010bf", "donut 20-40")]
    [TestCase("gl_sicle_4010r1", "donut 10-40")]
    [TestCase("gl_circle4006_o0g", "donut 6-40")]
    [TestCase("general02f", "rect 40x0")]
    [TestCase("general_1bf", "circle r40")]
    public void OmenNameGivesItsShape(string omen, string shape)
        => Assert.That(OmenShape(omen, 40f)?.ToString(), Is.EqualTo(shape));

    [Test]
    public void ADonutWhoseInnerRadiusDisagreesWithItsOmenIsCaught()
    {
        var drawn = OmenShape("gl_sircle_4008bf", 40f)!;
        Assert.Multiple(() =>
        {
            Assert.That(Agrees(new AoeShape(ShapeKind.Donut, 8f, 40f), drawn), Is.True);
            Assert.That(Agrees(new AoeShape(ShapeKind.Donut, 6f, 40f), drawn), Is.False);
            Assert.That(Agrees(new AoeShape(ShapeKind.Cone, 40f, 15f), OmenShape("gl_fan060_1bf", 40f)!), Is.False);
        });
    }

    private static bool Agrees(AoeShape sim, AoeShape drawn) => drawn.Kind switch
    {
        ShapeKind.Cone => sim.Kind == ShapeKind.Cone && MathF.Abs(sim.B - drawn.B) <= 1.5f,
        ShapeKind.Rect or ShapeKind.Circle => sim.Kind == drawn.Kind,
        _ => sim.Kind == drawn.Kind && MathF.Abs(sim.A - drawn.A) <= MathF.Max(0.25f, 0.03f * drawn.B),
    };

    private static uint Param(Dictionary<string, string> row, int index)
    {
        var values = row.GetValueOrDefault("p", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        return index < values.Length ? Convert.ToUInt32(values[index], 16) : 0;
    }
}
