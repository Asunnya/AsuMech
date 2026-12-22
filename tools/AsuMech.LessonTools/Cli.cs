using System.Numerics;
using AsuMech.Learn;
using AsuMech.Learn.Tools;
using AsuMech.Learn.Toolbox;
using AsuMech.Learn.Mitigation;
using AsuMech.Learn.Sources;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Trace;
using AsuMech.Scenarios;
using AsuMech.Tests;
using AsuMech.Tests.Learn.Tools;
using System.Text.Json;

namespace AsuMech.LessonTools;

// record   --scenario <TypeName> [--strat N] [--seeds 1,2,3] --out dump.json [--example "Prop=value;Prop=value" | --lesson lesson.json]   --example/--lesson pin the rolls
// skeleton --dump dump.json --out lesson.json
// rekey    --lesson lesson.json [--dump dump.json] [--out lesson.json] [--since <commit>] [--force] [--no-run]   keys follow their calls from the strat file they were
//          taken from (git); --since: start from that commit's lesson and strat; --force: first candidate of every ambiguous step; --no-run: no recording to confirm with
// rekey-all [--write] [--family Dsr] [--since <commit>] [--force] [--no-run]   the same for every embedded lesson, only reporting without --write
// check    --lesson lesson.json --dump dump.json
// toolbox-import --plan <id|file.json> --zone <ZoneType> [--layout <name>] --lesson lesson.json --dump dump.json --out-plan plans/<id>.json [--write]
// mit-timeline --scenario <TypeName> --out Timelines/<TypeName>.json         cast timeline from a headless run
// mit-timeline --all [--out AsuMech/Learn/Mitigation/Timelines] [--check]   every catalog scenario; --check only reports drift against the embedded ones
// mit-import --plan <name> --sheet-id <google id> --tabs "Garuda=UwuP1GarudaScenario,Ifrit=UwuP2IfritScenario" --out Plans/<name>.json [--csv-dir dir]
//   a tab with sections: "The Ultima Weapon=DefaultScenario[Section A=ScenarioA;Section B=ScenarioB]"
//   one exported CSV instead of a sheet: --csv <file> --scenario <TypeName or TypeName[sections]> (--tabs not needed)
//   --accept-unresolved records the rows still unresolved as known (read them first); CI fails on any other
// skeleton-all --out <dir> [--seeds 1] [--scenario <substring>] [--force]   every catalog strat without a lesson
// mine     --dump dump.json [--zone <ZoneType> --layout <name>]              which rolls pick each step's spot, per role
// cues     --dump dump.json [--window 8]                                     what preceded each order
// oracle   --plan plans/<id>.json --lesson lesson.json --dump dump.json [--write] [--pinned-dump dump.json]   example seed + toolbox vs strat residuals; the pinned dump scores the lesson's example
// author   --scenario <TypeName> [--strat N] [--seeds 1..8] --out <dir> [--plan <id|url|file> [--layout <name>]] [--lesson existing.json]   --lesson lends its toolbox example
//          record -> skeleton -> mine -> cues [-> toolbox-import -> oracle] -> <dir>/<Scenario>.<strat>.context.md
// context  --dump dump.json --lesson lesson.json --out context.md [--plan plans/<id>.json] [--zone <ZoneType> --layout <name>]
// draft    --dump dump.json --lesson lesson.json --out lesson.json [--zone <ZoneType> --layout <name>]   rule/cue/roles/tolerance/skip from the mined data
// author-all --out <dir> [--seeds 1..12] [--scenario <substring>|--family <Family>] [--layout <name>] [--plans "UwuP2IfritScenario=562530446784261,..."] [--force]
//          author (with draft) for every catalog strat without an embedded lesson, in the Lessons layout; plans and layouts
//          come from Learn/Toolbox/plans.json unless --plans/--layout say otherwise
//          context: the context file again from an existing dump (after a miner change or a lesson edit), no recording
// wtfdig-fetch --fight umad [--path src/routes/ultimates/umad] [--branch main] --out AsuMech/Learn/Sources/wtfdig/umad.json   data.ts (+ mits.ts) -> JSON, no code run
// mit-import --plan <name> --wtfdig umad --mit-plan ikuya --tabs "p1=UmadP1TeleTrouncingScenario,p3=UmadP3LimitCutScenario|UmadP3BlackHoleScenario" --out Plans/<name>.json
//   a phase tag shared by several scenarios: each gets the rows that anchor on its own timeline
// slides-fetch --deck <google id|url|file.pptx> --out <dir> [--zone <ZoneType> [--layout <name>]]   text, notes and images per slide; XIVPlan links found become plans
// example  --plan plans/<id>.json --lesson lesson.json --dump dump.json [--write]   the plan's roll as overrides values (adds -> spots/bearings, buffs -> targets)
// overrides-check --scenario <TypeName> [--strat N] [--seed 1]   pin each roll to its own value and see whether the seed's other rolls move
// links    --file AsuMech/Scenarios/Raidsplan/DSR.txt [--resolve]   every plan link, Strategy Board code, slides deck and sheet in a guide's text, with its heading; --resolve follows tinyurl
// learn-ready --scenario <TypeName> [--strat N] [--no-run]   what the chain can read from the scenario and how it degrades (runs overrides-check too)
// status [--family <Family>] [--metrics] [--write-baseline]   scenario × strat × lesson × toolbox × example × mit × draft; --metrics per family; --write-baseline refreshes tests/.../lessons-baseline.txt
// scenario-skeleton --log <act log> --territory <id> --pull N --family <Family> --phase <Phase> [--t0 pull|first-cast|<s>] [--cx 100 --cz 100] [--out <dir>]
//          <Family>Constants.cs, <Family>Actions.cs and <Phase>Scenario.cs from the pull: ids, one EnemyAction per action (shape from the sheet, Size from the public modules or UNVERIFIED), the timeline as logged; rolls are TODO
// static-diff --scenario <TypeName> --replay <recording .csv/.csv.gz | ACT .log> [--pull N] [--strat N] [--role R|all] [--seeds 1..8]
//          per lesson step, where the real pull's player of each seat was when the strat has them settled, against the nearest spot the strat
//          gives that seat over the seeds; exit 1 when any step differs
// patch-diff --to <commit> [--from <commit>]   what the catalog's EnemyActions and the mitigation actions/statuses change between two
//          xivapi/ffxiv-datamining commits (name, cast, shape, range, width, recast, omen; status name and stacks); --from defaults to
//          the tests' DataminingCommit; exit 1 when anything changed
// crosscheck --fight m11s [--source all|bossmod|reborn] [--update] [--out AsuMech/Learn/Sources/modules]   public hint modules (text, no compiler) -> one JSON per fight; --update moves the commit pins to the repos' heads
// storyboard --scenario <TypeName> [--strat N] [--seed 1] [--role MainTank] --out <file.html>   the headless run drawn from above: a time slider, every area as it resolves, a panel per resolve
// sim-timeline --scenario <TypeName> [--strat N] [--seed 1] --out <file.csv>   the headless run's own SimTimeline CSV, the shape a recording has
// replay-diff --scenario <TypeName> --replay <file.csv|.csv.gz> [--strat N] [--seed 1] [--pull N] [--t0 s] [--window 3] [--slack 0.25]   headless run vs a recorded pull, cast by cast; exit 1 past the slack
// recording-parity [--scenario <TypeName>] [--seeds 3]   every recorded pull of the scenario's stretch (all scenarios with recordings when none given) against
//          headless runs, action by action: damage, lethality, statuses, knockbacks, hit counts, which classes a status lands on
// mit-timeline --from-replay <file.csv|.csv.gz> --scenario <TypeName> [--pull N] --out Timelines/<TypeName>.json   the recorded pull's casts, on the scenario's clock
// rekey-all [--write]                                        re-records every embedded lesson's strat (1 seed) and follows moved lines; --write rewrites the lesson files; orphans fail
// recue-all [--write]                                        re-picks cues drafted from the party's own Sprint, invulns or nameless hits; --write rewrites the lesson files
internal static class Cli
{
    public static int Run(string[] args)
    {
        if (args.Length == 0) return Usage();
        var opts = Parse(args.Skip(1));
        try
        {
            return args[0] switch
            {
                "record" => Record(opts),
                "skeleton" => Skeleton(opts),
                "rekey" => Rekey(opts),
                "check" => Check(opts),
                "skeleton-all" => SkeletonAll(opts),
                "toolbox-import" => ToolboxImportCmd(opts),
                "mit-timeline" => MitTimeline(opts),
                "mit-import" => MitImport(opts),
                "mine" => Mine(opts),
                "cues" => Cues(opts),
                "oracle" => Oracle(opts),
                "align" => Align(opts),
                "author" => Author(opts),
                "context" => Context(opts),
                "draft" => Draft(opts),
                "author-all" => AuthorAll(opts),
                "learn-ready" => LearnReady(opts),
                "links" => Links(opts),
                "example" => ExampleCmd(opts),
                "overrides-check" => OverridesCheckCmd(opts),
                "wtfdig-fetch" => WtfdigFetch(opts),
                "slides-fetch" => SlidesFetch(opts),
                "status" => Status(opts),
                "rekey-all" => RekeyAll(opts),
                "recue-all" => RecueAll(opts),
                "replay-diff" => ReplayDiffCmd(opts),
                "recording-parity" => RecordingParityCmd(opts),
                "sim-timeline" => SimTimelineCmd(opts),
                "crosscheck" => Crosscheck(opts),
                "patch-diff" => PatchDiffCmd(opts),
                "static-diff" => StaticDiffCmd(opts),
                "scenario-skeleton" => ScenarioSkeletonCmd(opts),
                "storyboard" => StoryboardCmd(opts),
                _ => Usage(),
            };
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e.Message);
            return 2;
        }
    }

    private static int Usage()
    {
        Console.Error.WriteLine("usage: learn-ready|status|author|author-all|draft|context|record|skeleton|rekey|check|mine|cues|oracle|toolbox-import|mit-timeline|mit-import (see Cli.cs)");
        return 1;
    }

    private static Dictionary<string, string> Parse(IEnumerable<string> args)
    {
        var opts = new Dictionary<string, string>();
        string? key = null;
        foreach (var a in args)
        {
            if (a.StartsWith("--")) { key = a[2..]; opts[key] = ""; }
            else if (key != null) { opts[key] = a; key = null; }
        }
        return opts;
    }

    private static string Need(Dictionary<string, string> opts, string name)
        => opts.TryGetValue(name, out var v) && v.Length > 0 ? v : throw new ArgumentException($"--{name} is required");

    private static int Record(Dictionary<string, string> opts)
    {
        var scenario = Need(opts, "scenario");
        var strat = opts.TryGetValue("strat", out var s) ? int.Parse(s) : 0;
        var seeds = Seeds(opts, "1,2,3");
        var dump = OrderRecorder.Record(scenario, strat, seeds, Console.Error, Example(opts));
        File.WriteAllText(Need(opts, "out"), dump.ToJson());
        Console.WriteLine($"{dump.Orders.Count} orders from {seeds.Count} seeds × 8 roles -> {opts["out"]}");
        return 0;
    }

    private static int Skeleton(Dictionary<string, string> opts)
    {
        var dump = OrderDump.Parse(File.ReadAllText(Need(opts, "dump")));
        var lesson = LessonSkeleton.Generate(dump);
        File.WriteAllText(Need(opts, "out"), LessonSkeleton.ToJson(lesson));
        Console.WriteLine($"{lesson.Steps.Count} steps -> {opts["out"]}; write a rule or skip for each.");
        return 0;
    }

    private const int RekeySeeds = 12;

    private static int Rekey(Dictionary<string, string> opts)
    {
        var path = Need(opts, "lesson");
        var history = OpenHistory();
        var dump = opts.TryGetValue("dump", out var d) && d.Length > 0 ? OrderDump.Parse(File.ReadAllText(d)) : null;
        var target = opts.TryGetValue("out", out var o) && o.Length > 0 ? o : path;
        return RekeyOne(path, Path.GetFileName(path), target, dump, opts, history, new LineMapCache()).Clean ? 0 : 3;
    }

    private static LessonHistory OpenHistory()
    {
        var history = new LessonHistory(RepoRoot());
        if (history.Unavailable is { } why) Console.WriteLine($"no history to follow ({why}): keys are matched by time only, and anything two calls could answer is refused");
        var built = File.GetLastWriteTimeUtc(typeof(Game).Assembly.Location);
        var newer = Directory.EnumerateFiles(Path.Combine(RepoRoot(), "AsuMech", "Scenarios"), "*Ai.cs", SearchOption.AllDirectories).Where(f => File.GetLastWriteTimeUtc(f) > built).Select(Path.GetFileName).ToList();
        if (newer.Count > 0) Console.WriteLine($"warning: edited after this tool was built, rebuild it or the recorded lines are the old ones: {string.Join(", ", newer.Take(5))}{(newer.Count > 5 ? ", ..." : "")}");
        return history;
    }

    // Follows one lesson's keys; `target` null only reports. Steps the first seed leaves open are
    // looked for on more seeds before anything is said about them.
    private static (int Moved, bool Written, bool Clean) RekeyOne(string path, string name, string? target, OrderDump? dump, Dictionary<string, string> opts, LessonHistory history, LineMapCache maps)
    {
        var bytes = File.ReadAllBytes(path);
        var lesson = LessonLoader.Parse(File.ReadAllText(path));
        var versions = history.Versions(path, lesson, opts.TryGetValue("since", out var since) && since.Length > 0 ? since : null);
        RekeyResult Follow() => LessonRekey.Follow(lesson, versions, history.StratFiles, dump, maps);
        if (dump is null && !opts.ContainsKey("no-run"))
        {
            var scenario = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType().Name == lesson.Scenario);
            var strat = scenario?.AiStrats.ToList().FindIndex(a => a.Name == lesson.Strat) ?? -1;
            if (strat < 0) { Console.WriteLine($"{name}: no scenario/strat {lesson.Scenario} / {lesson.Strat}"); return (0, false, false); }
            var first = lesson.Toolbox?.ExampleSeed ?? 1;
            dump = OrderRecorder.Record(lesson.Scenario, strat, [first], TextWriter.Null);
            foreach (var seeds in Enumerable.Range(1, RekeySeeds).Where(s => s != first).Chunk(3))
            {
                if (Follow().Steps.All(s => s.Triggered == true)) break;
                dump.Orders.AddRange(OrderRecorder.Record(lesson.Scenario, strat, seeds, TextWriter.Null).Orders);
            }
        }

        var result = Follow();
        var ambiguous = result.Of(RekeyStatus.Ambiguous).ToList();
        if (opts.ContainsKey("force") && ambiguous.Count > 0) result = result.Forced();
        var open = result.Of(RekeyStatus.Ambiguous).ToList();
        var orphans = result.Of(RekeyStatus.Orphan).ToList();
        var twins = LessonRekey.UnclaimedTwins(lesson with { Steps = result.Steps.Select(s => s.Step with { Key = s.Key }).ToList() }, history.StratFiles, dump).ToList();

        string At(LessonStepKey key) => $"{(key.Time is { } t ? $"{t:0.##}" : $"{key.From:0.##}-{key.To:0.##}")} line {key.Line}";
        string Label(RekeyedStep s) => $"step {s.Index} \"{s.Step.Title}\" ({At(s.Step.Key)})";
        string Source(LessonStepKey key) => history.StratFiles(key.Cls).Select(f => key.Line is { } l && l <= f.Lines.Length ? f.Lines[l - 1].Trim() : null).FirstOrDefault(l => l != null && LessonSkeleton.LooksLikeCall(l)) ?? "";
        var untriggered = result.Untriggered.ToList();
        if (result.Moved + ambiguous.Count + orphans.Count + untriggered.Count + twins.Count > 0)
            Console.WriteLine($"{name}: {result.Moved} key(s) moved, {orphans.Count} orphan(s), {ambiguous.Count} ambiguous, {untriggered.Count} not run by the recorded seeds");
        foreach (var s in result.Steps.Where(s => s.Moved)) Console.WriteLine($"  moved      {Label(s)} -> {At(s.Key)}: {Source(s.Key)}{(ambiguous.Any(a => a.Index == s.Index) ? "   (forced)" : s.Note is { } note ? $"   ({note})" : "")}");
        foreach (var s in orphans) Console.WriteLine($"  orphan     {Label(s)}: {s.Note}");
        foreach (var s in open)
        {
            Console.WriteLine($"  ambiguous  {Label(s)}: {s.Note}");
            foreach (var c in s.Candidates) Console.WriteLine($"               {At(c)}: {Source(c)}");
        }
        foreach (var s in untriggered) Console.WriteLine($"  not run    {Label(s)}: its call is still there, no recorded seed takes it");
        foreach (var (key, line, text) in twins) Console.WriteLine($"  shared key {At(key)}: one of its steps may be line {line}: {text}");

        if (target is null) return (result.Moved, false, open.Count + orphans.Count == 0);
        if (open.Count > 0)
        {
            Console.WriteLine($"  not written: settle the ambiguous step(s) by hand, with --since <commit whose keys were right>, or take the first candidates with --force");
            return (result.Moved, false, false);
        }
        var write = result.Moved > 0 || Path.GetFullPath(target) != Path.GetFullPath(path);
        if (write) File.WriteAllBytes(target, LessonFile.WithKeys(bytes, result.Steps.Select(s => s.Key).ToList()));
        return (result.Moved, write, orphans.Count == 0);
    }

    // Deterministic part of a lesson for every strat in the catalog: dump + skeleton per strat,
    // laid out as Learn/Lessons expects. The text still has to be written.
    private static int SkeletonAll(Dictionary<string, string> opts)
    {
        var outDir = Need(opts, "out");
        var seeds = (opts.TryGetValue("seeds", out var sd) && sd.Length > 0 ? sd : "1").Split(',').Select(int.Parse).ToList();
        var filter = opts.TryGetValue("scenario", out var f) ? f : "";
        var force = opts.ContainsKey("force");
        var written = 0;
        foreach (var scenario in ScenarioCatalog.Create().Scenarios)
        {
            var typeName = scenario.GetType().Name;
            if (filter.Length > 0 && !typeName.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
            for (var i = 0; i < scenario.AiStrats.Count; i++)
            {
                var strat = scenario.AiStrats[i];
                if (!force && LessonLoader.For(scenario, strat) != null) continue;
                var family = scenario.GetType().Namespace!.Split('.')[2];
                var dir = Path.Combine(outDir, family);
                Directory.CreateDirectory(dir);
                var stem = Path.Combine(dir, $"{typeName.Replace("Scenario", "")}.{Slug(strat.Name)}");
                Console.Error.WriteLine($"{typeName} / {strat.Name}");
                var dump = OrderRecorder.Record(typeName, i, seeds, TextWriter.Null);
                File.WriteAllText(stem + ".dump.json", dump.ToJson());
                File.WriteAllText(stem + ".json", LessonSkeleton.ToJson(LessonSkeleton.Generate(dump)));
                written++;
            }
        }
        Console.WriteLine($"{written} skeleton(s) -> {outDir}");
        return 0;
    }

    // A saved toolbox file, a bare toolbox id, or a plan link of a known host -> (id, raw toolbox JSON).
    private static (string Id, byte[] Raw) FetchPlan(string planArg)
    {
        if (File.Exists(planArg))
            return (Path.GetFileName(planArg).Split('.').FirstOrDefault(p => p.All(char.IsDigit) && p.Length >= 6) ?? Path.GetFileNameWithoutExtension(planArg), File.ReadAllBytes(planArg));
        var plan = PlanRef.Parse(planArg);
        using var http = new HttpClient();
        switch (plan.Host)
        {
            case RaidplanHost.Toolbox:
                return (plan.Id, http.GetByteArrayAsync($"https://ff14.toolboxgaming.space/strats/{plan.Id}.json").GetAwaiter().GetResult());
            case RaidplanHost.RaidplanIo:
                using (var api = JsonDocument.Parse(http.GetStringAsync($"https://raidplan.io/api/plan/{plan.Id}").GetAwaiter().GetResult()))
                {
                    var docUrl = api.RootElement.GetProperty("plan").GetProperty("doc_url").GetString() ?? throw new InvalidOperationException("api/plan has no doc_url");
                    return (plan.Id, http.GetByteArrayAsync(docUrl).GetAwaiter().GetResult());
                }
            case RaidplanHost.Xivplan:
                return (plan.Id, System.Text.Encoding.UTF8.GetBytes(plan.Url));
            case RaidplanHost.Stgy when plan.Url.Contains("[stgy:", StringComparison.Ordinal):
                return (plan.Id, System.Text.Encoding.UTF8.GetBytes(plan.Url));
            case RaidplanHost.Stgy:
            {
                // "<fight>/<id>" or "strategy/<id>" fetches one strategy; "<fight>" alone the popular feed.
                var parts = plan.Id.Split('/');
                var url = parts.Length == 2 ? $"https://api.ffxivstrats.io/strategy/{parts[1]}"
                    : $"https://api.ffxivstrats.io/fights/{parts[0]}/feed?type=strategy&sort=popular&offset=0&limit=20";
                return ($"stgy-{plan.Id.Replace('/', '-')}", http.GetByteArrayAsync(url).GetAwaiter().GetResult());
            }
            default:
                throw new ArgumentException($"no importer for {planArg}");
        }
    }

    private static IRaidplanProvider ProviderFor(string planArg)
        => Raidplans.For(!File.Exists(planArg) ? PlanRef.Parse(planArg).Host
            : planArg.Contains("raidplan", StringComparison.OrdinalIgnoreCase) ? RaidplanHost.RaidplanIo
            : planArg.Contains("stgy", StringComparison.OrdinalIgnoreCase) ? RaidplanHost.Stgy
            : planArg.EndsWith(".xivplan", StringComparison.OrdinalIgnoreCase) || planArg.Contains("xivplan", StringComparison.OrdinalIgnoreCase) ? RaidplanHost.Xivplan : RaidplanHost.Toolbox);

    // A guide pasted as text (the Raidsplan folder): what in it the chain can use, each with the
    // nearest heading above it, so registering it in plans.json is a copy.
    private static int Links(Dictionary<string, string> opts)
    {
        var text = File.ReadAllText(Need(opts, "file"));
        var resolve = opts.ContainsKey("resolve");
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true });
        var heading = "";
        var found = 0;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            var urls = System.Text.RegularExpressions.Regex.Matches(line, @"https?://[^\s)\]""]+").Select(m => m.Value.TrimEnd('.', ',')).ToList();
            var codes = Learn.Toolbox.Stgy.StgyCode.Pattern.Matches(line).Select(m => m.Value).ToList();
            if (urls.Count == 0 && codes.Count == 0)
            {
                if (!line.StartsWith('[')) heading = line.Length > 60 ? line[..60] : line;
                continue;
            }
            foreach (var url in urls)
            {
                var target = url;
                if (resolve && (url.Contains("tinyurl.com", StringComparison.OrdinalIgnoreCase) || url.Contains("bit.ly", StringComparison.OrdinalIgnoreCase)))
                {
                    try
                    {
                        using var response = http.Send(new HttpRequestMessage(HttpMethod.Head, url));
                        target = response.RequestMessage?.RequestUri?.ToString() ?? url;
                    }
                    catch (HttpRequestException) { }
                }
                var kind = PlanRef.Parse(target).Host switch
                {
                    RaidplanHost.Toolbox => "toolbox", RaidplanHost.RaidplanIo => "raidplan.io", RaidplanHost.Xivplan => "xivplan", RaidplanHost.Stgy => "strategy board",
                    _ when target.Contains("docs.google.com/presentation", StringComparison.OrdinalIgnoreCase) => "slides (slides-fetch)",
                    _ when target.Contains("docs.google.com/spreadsheets", StringComparison.OrdinalIgnoreCase) => "sheet (mit-import --sheet-id)",
                    _ => "other",
                };
                Console.WriteLine($"{kind,-28} {heading,-60} {target}");
                found++;
            }
            foreach (var code in codes)
            {
                Console.WriteLine($"{"strategy board",-28} {heading,-60} {code[..Math.Min(40, code.Length)]}… ({code.Length} chars)");
                found++;
            }
        }
        Console.WriteLine($"{found} link(s)");
        return 0;
    }

    private static int LearnReady(Dictionary<string, string> opts)
    {
        var name = Need(opts, "scenario");
        var scenario = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType().Name == name) ?? throw new ArgumentException($"no scenario type named {name}");
        var strat = opts.TryGetValue("strat", out var st) && st.Length > 0 ? int.Parse(st) : 0;
        var dump = opts.ContainsKey("no-run") || scenario.AiStrats.Count == 0 ? null : OrderRecorder.Record(name, strat, [1], TextWriter.Null);
        var pins = opts.ContainsKey("no-run") || scenario.SettingsOverrides is null ? null : OverridesCheck.Run(scenario.GetType(), strat);
        var rows = LearnReadiness.Check(scenario, dump, pins);
        var family = Glossary.FamilyOf(scenario.GetType());
        var modules = ModuleSource.LoadForFamily(family);
        var data = dump is null ? null : Core.Native.Interfaces.Natives.Data;
        rows.AddRange(ModuleCrosscheck.Summarize(family, modules is null ? [] : ModuleCrosscheck.Check(family, modules, data, MitTimelines.Load(name)), modules));
        Console.Write(LearnReadiness.Table(scenario, rows));
        return rows.Any(r => r.Status == Readiness.Missing) ? 1 : 0;
    }

    private static int OverridesCheckCmd(Dictionary<string, string> opts)
    {
        var name = Need(opts, "scenario");
        var type = typeof(Game).Assembly.GetTypes().FirstOrDefault(t => t.Name == name) ?? throw new ArgumentException($"no scenario type named {name}");
        var strat = opts.TryGetValue("strat", out var st) && st.Length > 0 ? int.Parse(st) : 0;
        var seed = opts.TryGetValue("seed", out var sd) && sd.Length > 0 ? int.Parse(sd) : 1;
        var report = OverridesCheck.Run(type, strat, seed);
        Console.Write(report.Table());
        return report.Clean ? 0 : 1;
    }

    private static int ExampleCmd(Dictionary<string, string> opts)
    {
        var plan = ToolboxPlan.Parse(File.ReadAllText(Need(opts, "plan")));
        var lessonPath = Need(opts, "lesson");
        var lesson = LessonLoader.Parse(File.ReadAllText(lessonPath));
        var dump = OrderDump.Parse(File.ReadAllText(Need(opts, "dump")));
        if (lesson.Toolbox is not { } link) throw new ArgumentException("the lesson has no toolbox block; run toolbox-import --write first");
        var scenario = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType().Name == lesson.Scenario) ?? throw new ArgumentException($"no scenario {lesson.Scenario}");
        var extraction = ExtractExample(plan, lesson, link, dump, scenario);
        if (extraction is null) { Console.WriteLine("the scenario has no SettingsOverrides: nothing to pin"); return 1; }
        foreach (var pin in extraction.Pins) Console.WriteLine($"{pin.Property} = {pin.Value}   ({pin.How})");
        foreach (var skip in extraction.Skipped) Console.WriteLine($"not pinned: {skip}");
        if (opts.ContainsKey("write") && extraction.Pins.Count > 0)
        {
            File.WriteAllText(lessonPath, LessonSkeleton.ToJson(lesson with { Toolbox = link with { Example = extraction.Example } }));
            Console.WriteLine($"example written to {lessonPath}");
        }
        return 0;
    }

    private static ExampleExtraction? ExtractExample(ToolboxPlan plan, Lesson lesson, LessonToolbox link, OrderDump dump, IScenario scenario)
    {
        if (scenario.SettingsOverrides is not { } overrides) return null;
        var state = scenario.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)
            .Select(f => f.FieldType).FirstOrDefault(t => t.Name.EndsWith("State", StringComparison.Ordinal));
        return ExampleExtractor.Extract(plan, lesson, link, dump, overrides.GetType(), state);
    }

    private static int Status(Dictionary<string, string> opts)
    {
        var rows = LearnStatus.Rows(ScenarioCatalog.Create());
        if (opts.TryGetValue("family", out var family) && family.Length > 0) rows = rows.Where(r => r.Family.Equals(family, StringComparison.OrdinalIgnoreCase)).ToList();
        Console.Write(LearnStatus.Table(rows));
        if (opts.ContainsKey("metrics")) Console.Write(LearnStatus.Metrics(LessonLoader.All));
        if (opts.ContainsKey("write-baseline"))
        {
            var path = Path.Combine(RepoRoot(), "tests", "AsuMech.Tests", "Learn", "lessons-baseline.txt");
            File.WriteAllLines(path, new[] { "# scenario<TAB>strat of every embedded lesson; LessonQualityTests fails when one disappears. Refresh with: status --write-baseline" }
                .Concat(LessonLoader.All.OrderBy(l => l.Scenario).ThenBy(l => l.Strat).Select(l => $"{l.Scenario}\t{l.Strat}")));
            Console.WriteLine($"baseline -> {path} ({LessonLoader.All.Count} lessons)");
        }
        return 0;
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AsuMech.sln"))) dir = dir.Parent;
        return dir?.FullName ?? Directory.GetCurrentDirectory();
    }

    // After a strat edit: every embedded lesson's keys follow the moved lines.
    private static int RekeyAll(Dictionary<string, string> opts)
    {
        var lessonsDir = Path.Combine(RepoRoot(), "AsuMech", "Learn", "Lessons");
        var files = Directory.EnumerateFiles(lessonsDir, "*.json", SearchOption.AllDirectories).Where(f => !f.EndsWith(Glossary.FileName, StringComparison.OrdinalIgnoreCase))
            .Where(f => !opts.TryGetValue("family", out var family) || family.Length == 0 || Path.GetFileName(Path.GetDirectoryName(f)!).Equals(family, StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f, StringComparer.Ordinal).ToList();
        var history = OpenHistory();
        var maps = new LineMapCache();
        var results = files.Select(f => RekeyOne(f, Path.GetRelativePath(lessonsDir, f), opts.ContainsKey("write") ? f : null, null, opts, history, maps)).ToList();
        Console.WriteLine($"{files.Count} lessons, {results.Count(r => r.Moved > 0)} with moved keys, {results.Count(r => r.Written)} rewritten, {results.Count(r => !r.Clean)} need a look");
        return results.All(r => r.Clean) ? 0 : 3;
    }

    // Re-picks the cues drafted from events CueExtractor now rules out (the party's own Sprint,
    // invulns, nameless hits) on every lesson; --write saves them.
    private static int RecueAll(Dictionary<string, string> opts)
    {
        var write = opts.ContainsKey("write");
        var lessonsDir = Path.Combine(RepoRoot(), "AsuMech", "Learn", "Lessons");
        var files = Directory.EnumerateFiles(lessonsDir, "*.json", SearchOption.AllDirectories).Where(f => !f.EndsWith(Glossary.FileName, StringComparison.OrdinalIgnoreCase)).ToList();
        var total = 0;
        foreach (var file in files)
        {
            var lesson = LessonLoader.Parse(File.ReadAllText(file));
            if (!lesson.Steps.Any(s => s.Cue != null || s.Title?.StartsWith("After ", StringComparison.Ordinal) == true)) continue;
            var scenario = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType().Name == lesson.Scenario);
            var strat = scenario?.AiStrats.ToList().FindIndex(a => a.Name == lesson.Strat) ?? -1;
            if (scenario is null || strat < 0) { Console.WriteLine($"{Path.GetFileName(file)}: no scenario/strat {lesson.Scenario} / {lesson.Strat}"); continue; }
            var dump = OrderRecorder.Record(lesson.Scenario, strat, [lesson.Toolbox?.ExampleSeed ?? 1], TextWriter.Null);
            var family = Glossary.FamilyOf(scenario.GetType());
            var (recued, changed) = LessonDraft.Recue(lesson, dump, ModuleSource.LoadForFamily(family));
            if (changed == 0) continue;
            total += changed;
            Console.WriteLine($"{Path.GetRelativePath(lessonsDir, file)}: {changed} cue(s)");
            foreach (var (before, after) in lesson.Steps.Zip(recued.Steps).Where(p => p.First.Cue != p.Second.Cue || p.First.Title != p.Second.Title))
                Console.WriteLine($"    {before.Cue} -> {after.Cue ?? "(none)"}{(before.Title != after.Title ? $"   [{after.Title}]" : "")}");
            if (write) File.WriteAllText(file, LessonSkeleton.ToJson(recued));
        }
        Console.WriteLine($"{total} cue(s) {(write ? "rewritten" : "to rewrite (--write)")}");
        return 0;
    }

    private static float ArenaYalms(IZone zone) => zone.Arena switch
    {
        Core.Game.Geometry.SquareArena square => square.HalfWidth * 2f,
        Core.Game.Geometry.CircleArena circle => circle.Radius * 2f,
        _ => 40f,
    };

    private static WaymarkLayout BestLayout(IRaidplanProvider provider, byte[] raw, string id, IReadOnlyList<WaymarkLayout> layouts)
    {
        var fits = new List<(WaymarkLayout Layout, float Residual)>();
        foreach (var layout in layouts)
        {
            try { fits.Add((layout, provider.Convert(raw, id, layout).Report.Residual)); }
            catch (Exception e) { Console.Error.WriteLine($"layout {layout.Name}: {e.Message}"); }
        }
        if (fits.Count == 0) return layouts[0];
        var best = fits.MinBy(f => f.Residual);
        Console.WriteLine($"layout: {best.Layout.Name} fits the plan's A-D best ({string.Join(", ", fits.Select(f => $"{f.Layout.Name} {f.Residual:F2} m"))}); pass --layout to override");
        return best.Layout;
    }

    private static int ToolboxImportCmd(Dictionary<string, string> opts)
    {
        var planArg = Need(opts, "plan");
        // Several links separated by ',' become one plan, as `author` merges them.
        var parts = planArg.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToList();
        var (id, raw) = FetchPlan(parts[0]);
        var provider = ProviderFor(parts[0]);
        var zoneName = Need(opts, "zone");
        var zone = ScenarioCatalog.Create().Zones.FirstOrDefault(z => z.GetType().Name == zoneName)
                   ?? throw new ArgumentException($"no zone type named {zoneName}");
        // Without --layout, the zone's preset the plan's own A-D fit best: a plan drawn on another
        // tier's marks calibrates to a tiny scale and every object lands on the centre.
        var layout = opts.TryGetValue("layout", out var l) && l.Length > 0
            ? zone.WaymarkPresets.FirstOrDefault(w => w.Name.Equals(l, StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException($"no layout {l}")
            : zone.WaymarkPresets.Count == 1 ? zone.WaymarkPresets[0] : BestLayout(provider, raw, id, zone.WaymarkPresets);
        var (plan, report) = provider.Convert(raw, id, layout, ArenaYalms(zone));
        if (parts.Count > 1)
        {
            var converted = new List<ToolboxPlan> { plan };
            foreach (var part in parts.Skip(1))
            {
                var (partId, partRaw) = FetchPlan(part);
                var (partPlan, partReport) = ProviderFor(part).Convert(partRaw, partId, layout, ArenaYalms(zone));
                Console.WriteLine($"part {partId}: {partReport.StepsRecovered} steps, residual {partReport.Residual:F2} m{(partReport.Warnings.Count > 0 ? "; " + string.Join("; ", partReport.Warnings) : "")}");
                converted.Add(partPlan);
            }
            plan = ToolboxPlan.Merge(converted);
            id = plan.Id;
        }
        Console.WriteLine($"plan {id} \"{plan.Label}\" by {plan.Author}: {report.StepsRecovered} steps{(report.Truncated ? " (recovered from a truncated file)" : "")}");
        Console.WriteLine($"calibration: {report.Scale:F3} yalm/unit against layout {layout.Name}, residual {report.Residual:F2} m");
        Console.WriteLine($"roles: {string.Join(", ", report.RoleMap.Select(kv => $"{kv.Key}={kv.Value}"))}");
        foreach (var w in report.Warnings) Console.WriteLine($"warning: {w}");

        var outPlan = Need(opts, "out-plan");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPlan))!);
        File.WriteAllText(outPlan, plan.ToJson());
        Console.WriteLine($"compact plan -> {outPlan} ({new FileInfo(outPlan).Length / 1024} KiB)");

        if (!opts.TryGetValue("lesson", out var lessonPath) || !opts.TryGetValue("dump", out var dumpPath)) return 0;
        var lesson = LessonLoader.Parse(File.ReadAllText(lessonPath));
        var dump = OrderDump.Parse(File.ReadAllText(dumpPath));
        var refined = ToolboxImport.RefineRoleMap(plan, dump, report.RoleMap, out var openerResidual);
        if (!refined.OrderBy(kv => kv.Key).SequenceEqual(report.RoleMap.OrderBy(kv => kv.Key)))
            Console.WriteLine($"roles by opener: {string.Join(", ", refined.Select(kv => $"{kv.Key}={kv.Value}"))} (mean {openerResidual:F1} m; confirm against the plan's notes)");
        var alignment = ToolboxImport.Align(plan, lesson, dump, refined);
        var steps = new Dictionary<string, int>();
        foreach (var (tb, stepId, distance) in alignment)
        {
            var label = plan.Steps[tb].Label;
            Console.WriteLine(stepId is null ? $"  {tb,2} {label,-40} unmatched ({distance:F1} m)" : $"  {tb,2} {label,-40} -> {stepId} ({distance:F1} m)");
            if (stepId != null) steps.TryAdd(stepId, tb);
        }
        var roleMap = refined.ToDictionary(kv => kv.Value, kv => kv.Key);
        var linked = lesson with { Toolbox = new LessonToolbox(id, roleMap, steps) };
        if (opts.ContainsKey("write"))
        {
            File.WriteAllText(lessonPath, LessonSkeleton.ToJson(linked));
            Console.WriteLine($"toolbox block written to {lessonPath}");
        }
        else Console.WriteLine("(add --write to store the toolbox block in the lesson)");
        return 0;
    }

    private static Type ScenarioType(string name)
        => typeof(Game).Assembly.GetTypes().FirstOrDefault(t => t.Name == name) ?? throw new ArgumentException($"no scenario type named {name}");

    private static List<Dictionary<string, string>> ReplayPull(Dictionary<string, string> opts)
    {
        var rows = Recording.Load(Need(opts, "replay"));
        var pulls = Recording.Pulls(rows);
        var pull = opts.TryGetValue("pull", out var p) && p.Length > 0 ? int.Parse(p) : 1;
        if (pull < 1 || pull > pulls.Count) throw new ArgumentException($"--pull {pull}: the recording has {pulls.Count} pull(s)");
        Console.Error.WriteLine($"recording: territory {Recording.Territory(rows)?.ToString() ?? "?"}, {rows.Count} rows, {pulls.Count} pull(s); using pull {pull} ({pulls[pull - 1].Count} rows)");
        return pulls[pull - 1];
    }

    // Each source is one sparse clone under tools/AsuMech.LessonTools/obj/sources/<source>/, kept at
    // the pinned commit; the fight's folder is all that is checked out.
    private static int Crosscheck(Dictionary<string, string> opts)
    {
        var fight = Need(opts, "fight").ToLowerInvariant();
        var fightsPath = Path.Combine(RepoRoot(), "AsuMech", "Learn", "Sources", "modules", "fights.json");
        var table = ModuleFights.Parse(File.ReadAllText(fightsPath));
        if (!table.Fights.TryGetValue(fight, out var entry)) throw new ArgumentException($"{fight} isn't in {fightsPath}; known: {string.Join(", ", table.Fights.Keys)}");
        var only = opts.TryGetValue("source", out var so) && so.Length > 0 && so != "all" ? so : null;
        var update = opts.ContainsKey("update");
        var module = new ModuleSource { Fight = fight };
        foreach (var (sourceName, path) in entry.Paths)
        {
            if (only != null && sourceName != only) continue;
            var repo = table.Sources[sourceName];
            var dir = Path.Combine(RepoRoot(), "tools", "AsuMech.LessonTools", "obj", "sources", sourceName);
            if (!Directory.Exists(Path.Combine(dir, ".git")))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dir)!);
                Git(null, "clone", "-q", "--filter=blob:none", "--no-checkout", repo.Repo, dir);
            }
            var commit = path.Commit;
            if (update)
            {
                Git(dir, "fetch", "-q", "origin");
                commit = Git(dir, "rev-parse", "origin/HEAD").Trim();
                entry.Paths[sourceName] = path with { Commit = commit };
            }
            Git(dir, "sparse-checkout", "set", "--no-cone", $"/{path.Path}/");
            Git(dir, "checkout", "-q", commit);
            var folder = Path.Combine(dir, path.Path.Replace('/', Path.DirectorySeparatorChar));
            var files = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Select(f => (Path.GetRelativePath(folder, f).Replace('\\', '/'), File.ReadAllText(f))).ToList();
            var block = ModuleSource.ParseFolder(sourceName, repo.Repo, path.Path, commit, repo.License, files);
            module.Sources.Add(block);
            Console.WriteLine($"{sourceName} @{commit[..8]} {path.Path}: {files.Count} files; enums {string.Join(", ", block.Enums.Select(e => $"{e.Key} {e.Value.Count}"))}; "
                              + $"{block.Actions.Count(a => a.Shape != null)}/{block.Actions.Count} action facts, {block.Shapes.Count} code shapes, {block.States.Count} states, {block.Unparsed.Count} unparsed");
            foreach (var u in block.Unparsed.Take(10)) Console.WriteLine($"    unparsed {u}");
        }
        var outDir = opts.TryGetValue("out", out var o) && o.Length > 0 ? o : Path.Combine(RepoRoot(), "AsuMech", "Learn", "Sources", "modules");
        Directory.CreateDirectory(outDir);
        var outPath = Path.Combine(outDir, $"{fight}.json");
        File.WriteAllText(outPath, module.ToJson());
        if (update) File.WriteAllText(fightsPath, table.ToJson());
        Console.WriteLine($"-> {outPath}{(update ? $" (pins updated in {fightsPath})" : "")}");
        return 0;
    }

    private static string Git(string? dir, params string[] args)
    {
        var info = new System.Diagnostics.ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        if (dir != null) { info.ArgumentList.Add("-C"); info.ArgumentList.Add(dir); }
        foreach (var a in args) info.ArgumentList.Add(a);
        using var process = System.Diagnostics.Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException($"git {string.Join(' ', args)} failed: {error.Trim()}");
        return output;
    }

    private static int ScenarioSkeletonCmd(Dictionary<string, string> opts)
    {
        var log = Need(opts, "log");
        var territory = uint.Parse(Need(opts, "territory"));
        var pulls = ActLog.Pulls(log, territory);
        if (pulls.Count == 0) throw new ArgumentException($"no pull in territory {territory} in {log}");
        var index = opts.TryGetValue("pull", out var p) && p.Length > 0 ? int.Parse(p) : pulls.Count;
        var pull = pulls.FirstOrDefault(x => x.Index == index) ?? throw new ArgumentException($"pull {index} not found; the log has {string.Join(", ", pulls.Select(x => $"{x.Index} ({x.Duration:0}s {(x.Clear ? "clear" : "wipe")})"))}");
        var family = Need(opts, "family");
        var phase = Need(opts, "phase");
        var cx = opts.TryGetValue("cx", out var cxs) && cxs.Length > 0 ? float.Parse(cxs, System.Globalization.CultureInfo.InvariantCulture) : 100f;
        var cz = opts.TryGetValue("cz", out var czs) && czs.Length > 0 ? float.Parse(czs, System.Globalization.CultureInfo.InvariantCulture) : 100f;
        var t0Text = opts.TryGetValue("t0", out var t) && t.Length > 0 ? t : "pull";
        var t0 = t0Text switch
        {
            "pull" => 0f,
            "first-cast" => pull.FirstCastAt ?? 0f,
            _ => float.Parse(t0Text, System.Globalization.CultureInfo.InvariantCulture),
        };
        FakeGame.Install();
        var files = ScenarioSkeleton.Generate(pull, family, phase, new Vector3(cx, 0f, cz), t0, Core.Native.Interfaces.Natives.Data, ModuleSource.LoadForFamily(family));
        var outDir = opts.TryGetValue("out", out var o) && o.Length > 0 ? o : Path.Combine("work", "skeleton", family);
        Directory.CreateDirectory(Path.Combine(outDir, phase));
        File.WriteAllText(Path.Combine(outDir, $"{family}Constants.cs"), files.Constants);
        File.WriteAllText(Path.Combine(outDir, $"{family}Actions.cs"), files.Actions);
        File.WriteAllText(Path.Combine(outDir, phase, $"{family}{phase}Scenario.cs"), files.Scenario);
        Console.WriteLine($"pull {pull.Index}: {pull.Duration:0}s, {(pull.Clear ? "clear" : "wipe")}, {pull.Events.Count} events, t0 {t0:0.00}s; {ScenarioSkeleton.TimelineOf(files.Scenario).Count} timeline lines -> {outDir}");
        foreach (var note in files.Notes) Console.WriteLine($"  note: {note}");
        Console.WriteLine($"  TODO lines: {files.Scenario.Split('\n').Count(l => l.Contains("TODO")) + files.Actions.Split('\n').Count(l => l.Contains("TODO") || l.Contains("UNVERIFIED"))}");
        return 0;
    }

    private static int StaticDiffCmd(Dictionary<string, string> opts)
    {
        var name = Need(opts, "scenario");
        var scenario = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType().Name == name) ?? throw new ArgumentException($"no scenario type named {name}");
        var strat = opts.TryGetValue("strat", out var st) && st.Length > 0 ? int.Parse(st) : 0;
        var zone = scenario.Phase.Zone;
        var pull = opts.TryGetValue("pull", out var p) && p.Length > 0 ? int.Parse(p) : 1;
        var track = AsuMech.Learn.Ghost.GhostTrack.Load(Need(opts, "replay"), zone.TerritoryId, pull, zone.Origin);
        var timeline = MitTimelines.Load(name) ?? CastTimelines.Record(scenario.GetType(), strat, 1);
        if (!track.Align(timeline)) throw new ArgumentException($"none of {name}'s casts are in that pull: nothing to line up on");
        Console.WriteLine($"pull {pull}: {track.Lanes.Count} players ({string.Join(", ", track.Lanes.Select(l => $"{l.Label}={(l.Role?.ToString() ?? "?")}"))}), aligned on {track.AlignedOn}, {track.Offset:+0.0;-0.0}s into the pull");
        var seeds = Seeds(opts, "1..8");
        var dump = OrderRecorder.Record(name, strat, seeds, TextWriter.Null);
        var lesson = LessonLoader.For(scenario, scenario.AiStrats[strat]);
        var roles = opts.TryGetValue("role", out var r) && r.Length > 0 && r != "all" ? [Enum.Parse<Core.Game.Party.PartyRole>(r, true)] : Enum.GetValues<Core.Game.Party.PartyRole>();
        var rows = AsuMech.Learn.Ghost.StaticDiff.Compare(track, lesson, dump.Orders, roles);
        Console.Write(AsuMech.Learn.Ghost.StaticDiff.Report(rows));
        return rows.Any(x => x.Differs) ? 1 : 0;
    }

    private static int PatchDiffCmd(Dictionary<string, string> opts)
    {
        var targets = File.ReadAllText(Path.Combine(RepoRoot(), "tests", "AsuMech.Tests", "Datamining.targets"));
        var pinned = System.Text.RegularExpressions.Regex.Match(targets, "<DataminingCommit>([0-9a-f]+)</DataminingCommit>").Groups[1].Value;
        var from = opts.TryGetValue("from", out var f) && f.Length > 0 ? f : pinned;
        var to = Need(opts, "to");
        var cache = Path.Combine(RepoRoot(), "tools", "AsuMech.LessonTools", "obj", "datamining");
        var actionsFrom = DataminingSheet.FetchAsync(from, "Action", cache).GetAwaiter().GetResult();
        var actionsTo = DataminingSheet.FetchAsync(to, "Action", cache).GetAwaiter().GetResult();
        var statusesFrom = DataminingSheet.FetchAsync(from, "Status", cache).GetAwaiter().GetResult();
        var statusesTo = DataminingSheet.FetchAsync(to, "Status", cache).GetAwaiter().GetResult();
        var actions = PatchDiff.CatalogActions();
        var statuses = PatchDiff.MitigationStatuses();
        var changes = PatchDiff.Compare(actionsFrom, actionsTo, statusesFrom, statusesTo, actions, statuses);
        Console.WriteLine($"{from[..Math.Min(8, from.Length)]} -> {to[..Math.Min(8, to.Length)]}: {actions.Count} actions and {statuses.Count} statuses compared");
        Console.Write(PatchDiff.Table(changes));
        return changes.Count == 0 ? 0 : 1;
    }

    private static int StoryboardCmd(Dictionary<string, string> opts)
    {
        var type = ScenarioType(Need(opts, "scenario"));
        var strat = opts.TryGetValue("strat", out var s) && s.Length > 0 ? int.Parse(s) : 0;
        var seed = opts.TryGetValue("seed", out var sd) && sd.Length > 0 ? int.Parse(sd) : 1;
        var role = opts.TryGetValue("role", out var r) && r.Length > 0 ? Enum.Parse<PartyRole>(r) : PartyRole.MainTank;
        var outPath = Need(opts, "out");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        File.WriteAllText(outPath, Storyboard.Render(type, strat, seed, role));
        Console.WriteLine($"-> {outPath}");
        return 0;
    }

    private static int SimTimelineCmd(Dictionary<string, string> opts)
    {
        var type = ScenarioType(Need(opts, "scenario"));
        var strat = opts.TryGetValue("strat", out var s) && s.Length > 0 ? int.Parse(s) : 0;
        var seed = opts.TryGetValue("seed", out var sd) && sd.Length > 0 ? int.Parse(sd) : 1;
        var rows = CastTimelines.SimRows(type, strat, seed, out var failure);
        if (failure != null) Console.Error.WriteLine($"run: {failure}");
        var outPath = Need(opts, "out");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        File.WriteAllText(outPath, SimTimeline.ToCsv(rows));
        Console.WriteLine($"{rows.Count} rows ({rows.Count(r => r.GetValueOrDefault("kind") == "cast")} casts) -> {outPath}");
        return 0;
    }

    private static int ReplayDiffCmd(Dictionary<string, string> opts)
    {
        var type = ScenarioType(Need(opts, "scenario"));
        var strat = opts.TryGetValue("strat", out var s) && s.Length > 0 ? int.Parse(s) : 0;
        var seed = opts.TryGetValue("seed", out var sd) && sd.Length > 0 ? int.Parse(sd) : 1;
        var real = ReplayPull(opts);
        var sim = CastTimelines.SimRows(type, strat, seed, out var failure);
        if (failure != null) Console.Error.WriteLine($"run: {failure}");
        float? t0 = opts.TryGetValue("t0", out var t) && t.Length > 0 ? float.Parse(t, System.Globalization.CultureInfo.InvariantCulture) : null;
        var window = opts.TryGetValue("window", out var w) && w.Length > 0 ? float.Parse(w, System.Globalization.CultureInfo.InvariantCulture) : ReplayDiff.DefaultWindow;
        var slack = opts.TryGetValue("slack", out var sl) && sl.Length > 0 ? float.Parse(sl, System.Globalization.CultureInfo.InvariantCulture) : ReplayDiff.DefaultSlack;
        var diff = ReplayDiff.Compare(sim, real, t0, window);
        Console.Write(diff.Report(slack));
        return diff.WithinSlack(slack) ? 0 : 1;
    }

    private static int RecordingParityCmd(Dictionary<string, string> opts)
    {
        var seeds = opts.TryGetValue("seeds", out var sd) && sd.Length > 0 ? int.Parse(sd) : 3;
        var types = opts.TryGetValue("scenario", out var name) && name.Length > 0 ? [ScenarioType(name)] : RecordingParityRun.ScenariosWithRecordings().ToList();
        var hard = 0;
        foreach (var type in types)
        {
            var result = RecordingParityRun.Run(type, seeds);
            if (result.Pulls.Count == 0) continue;
            Console.WriteLine($"== {type.Name}: {result.Pulls.Count} recorded pull(s){(result.SimFailure is null ? "" : $"; run: {result.SimFailure}")}");
            if (opts.ContainsKey("verbose")) Console.Write(result.Summary);
            Console.Write(RecordingParity.Report(result.Findings));
            hard += result.Findings.Count(f => f.Strength == ParityStrength.Hard);
        }
        return hard == 0 ? 0 : 1;
    }

    private static int MitTimeline(Dictionary<string, string> opts)
    {
        if (opts.ContainsKey("all")) return MitTimelineAll(opts);
        var scenario = Need(opts, "scenario");
        var type = ScenarioType(scenario);
        CastTimeline timeline;
        string? failure;
        if (opts.TryGetValue("from-replay", out var replay) && replay.Length > 0)
        {
            opts["replay"] = replay;
            var real = ReplayPull(opts);
            var diff = ReplayDiff.Compare(CastTimelines.SimRows(type, 0, 1, out failure), real);
            if (diff.AlignedOn is null) throw new ArgumentException("the recorded pull has none of the scenario's casts");
            // On the scenario's clock, and only the stretch the scenario covers.
            var shifted = real.Where(r => r.GetValueOrDefault("kind") is "cast" or "ability" && r.GetValueOrDefault("actor", "").StartsWith('4'))
                .Select(r => new Dictionary<string, string>(r) { ["t"] = SimTimeline.F(SimTimeline.Time(r) - diff.Offset, "F3") })
                .Where(r => SimTimeline.Time(r) >= -ReplayDiff.DefaultWindow).ToList();
            timeline = CastTimeline.FromTimelineCsv(scenario, SimTimeline.ToCsv(shifted));
            Console.Error.WriteLine(diff.Report());
        }
        else timeline = CastTimelines.Record(type, 0, 1, out failure);
        if (failure != null) Console.Error.WriteLine($"run: {failure}");
        var outPath = Need(opts, "out");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        File.WriteAllText(outPath, timeline.ToJson());
        Console.WriteLine($"{timeline.Casts.Count} casts ({string.Join(", ", timeline.Names)}) -> {outPath}");
        return 0;
    }

    // Every catalog scenario with a strat, recorded once; a timeline is written when missing or
    // when the run drifted from the embedded one (--check only says so).
    private static int MitTimelineAll(Dictionary<string, string> opts)
    {
        var outDir = opts.TryGetValue("out", out var o) && o.Length > 0 ? o : "AsuMech/Learn/Mitigation/Timelines";
        var check = opts.ContainsKey("check");
        var filter = opts.TryGetValue("scenario", out var f) ? f : "";
        Directory.CreateDirectory(outDir);
        var written = 0;
        var drifted = 0;
        foreach (var scenario in ScenarioCatalog.Create().Scenarios)
        {
            var type = scenario.GetType();
            if (scenario.AiStrats.Count == 0) continue;
            if (filter.Length > 0 && !type.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
            var timeline = CastTimelines.Record(type, 0, 1, out var failure);
            var embedded = MitTimelines.Load(type.Name);
            var drift = embedded?.Drift(timeline) ?? [];
            var status = embedded is null ? "new" : drift.Count == 0 ? "ok" : $"drifted ({drift.Count})";
            Console.WriteLine($"{type.Name,-36} {timeline.Casts.Count,3} casts  {status}{(failure != null ? $"  run: {failure}" : "")}");
            foreach (var d in drift.Take(8)) Console.WriteLine($"    {d}");
            if (drift.Count > 0) drifted++;
            if (check || (embedded != null && drift.Count == 0)) continue;
            File.WriteAllText(Path.Combine(outDir, $"{type.Name}.json"), timeline.ToJson());
            written++;
        }
        Console.WriteLine(check ? $"{drifted} drifted" : $"{written} timeline(s) written to {outDir}, {drifted} had drifted");
        return check && drifted > 0 ? 1 : 0;
    }

    // Each tab is fetched as CSV from the sheet (or read from --csv-dir/<Tab>.csv) and anchored on
    // the embedded timeline of its scenario. Everything the importer couldn't read is listed; a plan
    // with leftovers is written anyway so the aliases can be grown and the import rerun.
    private static int MitImport(Dictionary<string, string> opts)
    {
        var name = Need(opts, "plan");
        if (opts.TryGetValue("wtfdig", out var fight) && fight.Length > 0) return MitImportWtfdig(opts, name, fight);
        var csvFile = opts.TryGetValue("csv", out var cf) && cf.Length > 0 ? cf : null;
        var tabs = csvFile != null
            ? new Dictionary<string, string> { [Path.GetFileNameWithoutExtension(csvFile)] = Need(opts, "scenario") }
            : Need(opts, "tabs").Split(',').Select(t => t.Split('=', 2)).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
        var sheetId = opts.TryGetValue("sheet-id", out var sid) ? sid : "";
        var csvDir = opts.TryGetValue("csv-dir", out var dir) ? dir : "";
        var title = opts.TryGetValue("title", out var t) && t.Length > 0 ? t : name;
        var credits = (opts.TryGetValue("credits", out var c) ? c : "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
        var scenarios = new Dictionary<string, MitScenario>();
        var unresolved = new List<string>();
        using var http = new HttpClient();
        foreach (var (tab, scenarioType) in tabs)
        {
            var csvPath = Path.Combine(csvDir, tab.Replace(' ', '_') + ".csv");
            string csv;
            if (csvFile != null) csv = File.ReadAllText(csvFile);
            else if (csvDir.Length > 0 && File.Exists(csvPath)) csv = File.ReadAllText(csvPath);
            else if (sheetId.Length > 0)
                csv = http.GetStringAsync($"https://docs.google.com/spreadsheets/d/{sheetId}/gviz/tq?tqx=out:csv&sheet={Uri.EscapeDataString(tab)}").GetAwaiter().GetResult();
            else throw new ArgumentException($"no CSV for tab {tab}: pass --sheet-id or --csv-dir");
            var bracket = scenarioType.IndexOf('[');
            if (bracket > 0)
            {
                var defaultScenario = scenarioType[..bracket].Trim();
                var sections = scenarioType[(bracket + 1)..].TrimEnd(']').Split(';').Select(s => s.Split('=', 2)).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
                foreach (var (scenario, imported) in MitSheetImport.ImportSections(csv, defaultScenario, sections, MitTimelines.Load, MitAliases.Default))
                {
                    scenarios[scenario] = imported;
                    Console.WriteLine($"{tab} -> {scenario}: {imported.Mechanics.Count} mechanics, {imported.Mechanics.Count(m => m.Anchor != null)} anchored");
                }
                continue;
            }
            var timeline = MitTimelines.Load(scenarioType) ?? throw new ArgumentException($"no embedded timeline for {scenarioType}; run mit-timeline first");
            var scenario1 = MitSheetImport.Import(csv, timeline, MitAliases.Default);
            scenarios[scenarioType] = scenario1;
            Console.WriteLine($"{tab} -> {scenarioType}: {scenario1.Mechanics.Count} mechanics, {scenario1.Mechanics.Count(m => m.Anchor != null)} anchored");
        }
        var sourceUrl = opts.TryGetValue("url", out var sourceArg) && sourceArg.Length > 0 ? sourceArg : sheetId.Length > 0 ? $"https://docs.google.com/spreadsheets/d/{sheetId}" : "";
        var plan = new MitPlan(name, new MitSource(title, sourceUrl, credits, DateTime.UtcNow.ToString("yyyy-MM-dd")), scenarios);
        foreach (var u in plan.UnresolvedTexts()) Console.WriteLine($"unresolved: {u}");
        if (opts.ContainsKey("accept-unresolved")) plan = plan with { KnownUnresolved = plan.UnresolvedTexts().Distinct().ToList() };
        var outPath = Need(opts, "out");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        File.WriteAllText(outPath, plan.ToJson());
        Console.WriteLine($"plan -> {outPath}; {plan.UnresolvedTexts().Count()} unresolved");
        return 0;
    }

    // WTFDIG's mits.ts, already converted (wtfdig-fetch), rendered as the sheet grid per phase tag and
    // anchored on each scenario's timeline like any sheet.
    private static int MitImportWtfdig(Dictionary<string, string> opts, string name, string fight)
    {
        var source = WtfdigSource.Load(fight) ?? throw new ArgumentException($"no embedded WTFDIG source for {fight}; run wtfdig-fetch first");
        var planName = Need(opts, "mit-plan");
        if (source.Mits[planName] is null) throw new ArgumentException($"{fight} has no mit plan {planName}; it has {string.Join(", ", source.Mits.Select(kv => kv.Key))}");
        var tabs = Need(opts, "tabs").Split(',').Select(t => t.Split('=', 2)).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
        var scenarios = new Dictionary<string, MitScenario>();
        foreach (var (tag, scenarioTypes) in tabs)
        {
            var csv = WtfdigSource.GridToCsv(source.MitGrid(planName, tag));
            var types = scenarioTypes.Split('|').Select(t => t.Trim()).ToList();
            var imported = types.ToDictionary(t => t, t => MitSheetImport.Import(csv, MitTimelines.Load(t) ?? throw new ArgumentException($"no embedded timeline for {t}; run mit-timeline first"), MitAliases.Default));
            foreach (var (scenarioType, scenario) in imported)
            {
                // A phase split over several scenarios: a row that anchors in a sibling belongs there, not here.
                var others = imported.Where(kv => kv.Key != scenarioType).Select(kv => kv.Value).ToList();
                var kept = scenario.Mechanics.Where(m => m.Anchor != null || others.All(o => o.Mechanics.FirstOrDefault(x => x.Label == m.Label)?.Anchor is null)).ToList();
                scenarios[scenarioType] = new MitScenario(kept);
                Console.WriteLine($"{tag} -> {scenarioType}: {kept.Count} mechanics, {kept.Count(m => m.Anchor != null)} anchored");
            }
        }
        var label = source.Mits[planName]!["label"]?.GetValue<string>() ?? planName;
        var url = source.Mits[planName]!["url"]?.GetValue<string>() ?? source.Url;
        var plan = new MitPlan(name, new MitSource(label, url, [$"WTFDIG ({source.Url}, MIT)"], DateTime.UtcNow.ToString("yyyy-MM-dd")), scenarios);
        foreach (var u in plan.UnresolvedTexts()) Console.WriteLine($"unresolved: {u}");
        if (opts.ContainsKey("accept-unresolved")) plan = plan with { KnownUnresolved = plan.UnresolvedTexts().Distinct().ToList() };
        var outPath = Need(opts, "out");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        File.WriteAllText(outPath, plan.ToJson());
        Console.WriteLine($"plan -> {outPath}; {plan.UnresolvedTexts().Count()} unresolved");
        return 0;
    }

    // A public Google Slides deck exported as PPTX (no login), split per slide; a slide whose text or
    // notes carries an XIVPlan link gets that scene imported as a plan when a zone is given.
    private static int SlidesFetch(Dictionary<string, string> opts)
    {
        var deck = Need(opts, "deck");
        var outDir = Need(opts, "out");
        Directory.CreateDirectory(outDir);
        byte[] pptx;
        if (File.Exists(deck)) pptx = File.ReadAllBytes(deck);
        else
        {
            using var http = new HttpClient();
            pptx = http.GetByteArrayAsync(PptxDeck.ExportUrl(deck)).GetAwaiter().GetResult();
            File.WriteAllBytes(Path.Combine(outDir, "deck.pptx"), pptx);
        }
        var slides = PptxDeck.Read(pptx);
        var layout = Layout(opts);
        var plans = 0;
        foreach (var slide in slides)
        {
            var stem = Path.Combine(outDir, $"slide{slide.Number:00}");
            File.WriteAllText(stem + ".txt", $"# {slide.Title}\n\n{string.Join("\n", slide.Texts)}\n\n## notes\n{slide.Notes}\n\n## links\n{string.Join("\n", slide.Links)}\n");
            foreach (var (name, bytes) in slide.Images) File.WriteAllBytes($"{stem}.{name}", bytes);
            var xivplan = slide.Links.FirstOrDefault(XivplanProvider.Looks);
            Console.WriteLine($"slide {slide.Number,2}: {slide.Title,-40} {slide.Texts.Count} texts, {slide.Images.Count} images{(xivplan != null ? ", XIVPlan link" : "")}");
            if (xivplan is null || layout is null) continue;
            var plan = PlanRef.Parse(xivplan);
            var (converted, report) = Raidplans.Convert(plan, System.Text.Encoding.UTF8.GetBytes(xivplan), layout);
            File.WriteAllText(stem + ".plan.json", converted.ToJson());
            foreach (var w in report.Warnings) Console.WriteLine($"   warning: {w}");
            plans++;
        }
        Console.WriteLine($"{slides.Count} slides -> {outDir}{(layout is null ? " (pass --zone to import XIVPlan links)" : $", {plans} plan(s)")}");
        return 0;
    }

    private static int WtfdigFetch(Dictionary<string, string> opts)
    {
        var fight = Need(opts, "fight");
        var path = opts.TryGetValue("path", out var p) && p.Length > 0 ? p.Trim('/') : $"src/routes/ultimates/{fight}";
        var branch = opts.TryGetValue("branch", out var b) && b.Length > 0 ? b : "main";
        using var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("AsuMech.LessonTools");
        var commit = "";
        try
        {
            using var doc = JsonDocument.Parse(http.GetStringAsync($"https://api.github.com/repos/mczub/wtfdig/commits/{branch}").GetAwaiter().GetResult());
            commit = doc.RootElement.GetProperty("sha").GetString() ?? "";
        }
        catch (HttpRequestException e) { Console.Error.WriteLine($"commit lookup failed: {e.Message}"); }
        var raw = $"https://raw.githubusercontent.com/mczub/wtfdig/{(commit.Length > 0 ? commit : branch)}/{path}";
        var data = http.GetStringAsync($"{raw}/data.ts").GetAwaiter().GetResult();
        string? mits = null;
        try { mits = http.GetStringAsync($"{raw}/mits.ts").GetAwaiter().GetResult(); }
        catch (HttpRequestException) { }
        var json = WtfdigSource.Convert(fight, data, mits, commit, $"https://github.com/mczub/wtfdig/tree/{(commit.Length > 0 ? commit[..7] : branch)}/{path}");
        var outPath = opts.TryGetValue("out", out var o) && o.Length > 0 ? o : $"AsuMech/Learn/Sources/wtfdig/{fight}.json";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
        File.WriteAllText(outPath, json);
        var source = WtfdigSource.Parse(json);
        Console.WriteLine($"{fight} @ {(commit.Length > 0 ? commit[..7] : branch)}: strats {string.Join(", ", source.StratNames)}; {source.Mechanics().Count} mechanics for {source.DefaultStrat}; mit plans {string.Join(", ", source.Mits.Select(kv => kv.Key))}{(mits is null ? " (no mits.ts)" : "")} -> {outPath} ({new FileInfo(outPath).Length / 1024} KiB)");
        return 0;
    }

    private static string Slug(string name)
        => string.Join('-', System.Text.RegularExpressions.Regex.Split(name.ToLowerInvariant(), "[^a-z0-9]+").Where(p => p.Length > 0));

    private static int Check(Dictionary<string, string> opts)
    {
        var lesson = LessonLoader.Parse(File.ReadAllText(Need(opts, "lesson")));
        var dump = OrderDump.Parse(File.ReadAllText(Need(opts, "dump")));
        var errors = LessonLoader.Validate(lesson, ScenarioCatalog.Create().Scenarios).ToList();
        var (uncovered, untriggered) = LessonSkeleton.Coverage(lesson, dump);
        errors.AddRange(uncovered.Select(o => $"no step for {o.Cls} @{o.Time} ({o.Source})"));
        errors.AddRange(untriggered.Select(s => $"nothing triggers step \"{s.Title}\" ({s.Key.Time ?? s.Key.From})"));
        foreach (var e in errors) Console.WriteLine(e);
        Console.WriteLine(errors.Count == 0 ? "ok" : $"{errors.Count} problem(s)");
        return errors.Count == 0 ? 0 : 3;
    }

    // --example "SuparnaSongBearing=270;SatinPlumesFirst=[(16,-4),(-4,16)]" or the toolbox example of --lesson.
    private static IReadOnlyDictionary<string, string>? Example(Dictionary<string, string> opts)
    {
        if (opts.TryGetValue("example", out var text) && text.Length > 0)
            return text.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2)).Where(p => p.Length == 2).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
        if (opts.TryGetValue("lesson", out var path) && path.Length > 0 && File.Exists(path))
            return LessonLoader.Parse(File.ReadAllText(path)).Toolbox?.Example;
        return null;
    }

    private static List<int> Seeds(Dictionary<string, string> opts, string fallback)
    {
        var text = opts.TryGetValue("seeds", out var sd) && sd.Length > 0 ? sd : fallback;
        var range = text.Split("..");
        return range.Length == 2 ? Enumerable.Range(int.Parse(range[0]), int.Parse(range[1]) - int.Parse(range[0]) + 1).ToList() : text.Split(',').Select(int.Parse).ToList();
    }

    private static WaymarkLayout? Layout(Dictionary<string, string> opts, IZone? zone = null)
    {
        if (zone is null)
        {
            if (!opts.TryGetValue("zone", out var zoneName) || zoneName.Length == 0) return null;
            zone = ScenarioCatalog.Create().Zones.FirstOrDefault(z => z.GetType().Name == zoneName) ?? throw new ArgumentException($"no zone type named {zoneName}");
        }
        return opts.TryGetValue("layout", out var l) && l.Length > 0
            ? zone.WaymarkPresets.FirstOrDefault(w => w.Name.Equals(l, StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException($"no layout {l}")
            : zone.WaymarkPresets.FirstOrDefault();
    }

    private static int Mine(Dictionary<string, string> opts)
    {
        var dump = OrderDump.Parse(File.ReadAllText(Need(opts, "dump")));
        var rules = RuleMiner.Mine(dump, Layout(opts));
        foreach (var r in rules)
        {
            var spots = r.Fixed ? r.Spots[0].Label
                : r.Fields.Count > 0 ? $"by {string.Join(" & ", r.Fields)}: {string.Join("; ", r.SpotByValue.Select(kv => $"{kv.Key} -> {kv.Value}"))}"
                : $"unexplained: {string.Join("; ", r.Spots.Select(s => $"{s.Label} (seeds {string.Join(",", s.Seeds)})"))}";
            Console.WriteLine($"{r.Cls}@{r.Time:0.##} L{r.Line} {r.Role,-14} {spots}");
        }
        return 0;
    }

    private static int Cues(Dictionary<string, string> opts)
    {
        var dump = OrderDump.Parse(File.ReadAllText(Need(opts, "dump")));
        var window = opts.TryGetValue("window", out var w) && w.Length > 0 ? float.Parse(w, System.Globalization.CultureInfo.InvariantCulture) : CueExtractor.WindowSeconds;
        var modules = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType().Name == dump.Scenario) is { } sc ? ModuleSource.LoadForFamily(Glossary.FamilyOf(sc.GetType())) : null;
        var nameless = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var ((cls, line, role), list) in CueExtractor.Extract(dump, window).OrderBy(kv => kv.Key.Line))
        {
            Console.WriteLine($"{cls} L{line} {role}");
            foreach (var c in list.Take(6))
            {
                var named = LessonDraft.NameCue(c, modules);
                Console.WriteLine($"   {c.Kind} {named}{(c.Target is { } t ? " on " + t : "")} {c.SecondsBefore:0.0}s before{(c.Stable ? "" : $" ({c.Seeds}/{c.OfSeeds})")}");
                if (c.Kind is "marker" or "tether") nameless[c.Name] = named;
            }
        }
        if (nameless.Count > 0)
        {
            Console.WriteLine(modules is null ? "glossary candidates (no public module for this family; run crosscheck):" : "glossary candidates (names from the public modules, wording is yours):");
            foreach (var (raw, named) in nameless) Console.WriteLine($"   \"{raw}\": \"{(named == raw ? "" : named)}\"");
        }
        return 0;
    }

    private static int Oracle(Dictionary<string, string> opts)
    {
        var plan = ToolboxPlan.Parse(File.ReadAllText(Need(opts, "plan")));
        var lessonPath = Need(opts, "lesson");
        var lesson = LessonLoader.Parse(File.ReadAllText(lessonPath));
        var dump = OrderDump.Parse(File.ReadAllText(Need(opts, "dump")));
        if (lesson.Toolbox is not { } link) throw new ArgumentException("the lesson has no toolbox block; run toolbox-import --write first");
        var report = ToolboxOracle.Check(plan, lesson, link, dump);
        PrintOracle(report);
        if (opts.TryGetValue("pinned-dump", out var pinnedPath) && pinnedPath.Length > 0)
        {
            var pinned = ToolboxOracle.Check(plan, lesson, link, OrderDump.Parse(File.ReadAllText(pinnedPath)));
            Console.WriteLine($"with the example pinned (seed {pinned.ExampleSeed}): {pinned.TotalResidual:F1} m total, {pinned.Disagreements.Count()} disagree");
        }
        if (opts.ContainsKey("write"))
        {
            File.WriteAllText(lessonPath, LessonSkeleton.ToJson(lesson with { Toolbox = link with { ExampleSeed = report.ExampleSeed, Residual = MeanResidual(report) } }));
            Console.WriteLine($"exampleSeed {report.ExampleSeed} written to {lessonPath}");
        }
        return report.Disagreements.Any() ? 1 : 0;
    }

    // Links an embedded plan's steps to a lesson that has the plan but no step map (or a stale one), by the
    // lesson's own role map; the oracle then scores the result.
    private static int Align(Dictionary<string, string> opts)
    {
        var plan = ToolboxPlan.Parse(File.ReadAllText(Need(opts, "plan")));
        var lessonPath = Need(opts, "lesson");
        var lesson = LessonLoader.Parse(File.ReadAllText(lessonPath));
        var dump = OrderDump.Parse(File.ReadAllText(Need(opts, "dump")));
        if (lesson.Toolbox is not { } link) throw new ArgumentException("the lesson has no toolbox block; run toolbox-import --write first");
        var slotByRole = link.RoleMap.ToDictionary(kv => kv.Value, kv => kv.Key);
        var steps = new Dictionary<string, int>();
        foreach (var (tb, stepId, distance) in ToolboxImport.Align(plan, lesson, dump, slotByRole))
        {
            var label = plan.Steps[tb].Label;
            Console.WriteLine(stepId is null ? $"  {tb,2} {label,-40} unmatched ({distance:F1} m)" : $"  {tb,2} {label,-40} -> {stepId} ({distance:F1} m)");
            if (stepId != null) steps.TryAdd(stepId, tb);
        }
        var linked = link with { Steps = steps };
        var report = ToolboxOracle.Check(plan, lesson, linked, dump);
        PrintOracle(report);
        Console.WriteLine($"{steps.Count} of {lesson.Steps.Count(s => !s.Skip)} lesson steps linked");
        if (opts.ContainsKey("write"))
        {
            File.WriteAllText(lessonPath, LessonSkeleton.ToJson(lesson with { Toolbox = linked with { ExampleSeed = report.ExampleSeed, Residual = MeanResidual(report) } }));
            Console.WriteLine($"step map written to {lessonPath}");
        }
        else Console.WriteLine("(add --write to store the step map in the lesson)");
        return 0;
    }

    private static float MeanResidual(OracleReport report) => report.Steps.Count == 0 ? 0f : report.TotalResidual / report.Steps.Count;

    private static void PrintOracle(OracleReport report)
    {
        Console.WriteLine($"example seed {report.ExampleSeed}: {string.Join(", ", report.ResidualBySeed.OrderBy(kv => kv.Value).Select(kv => $"{kv.Key}={kv.Value:F1}"))} (total m)");
        foreach (var s in report.Steps)
            Console.WriteLine($"  {s.ToolboxStep,2} {s.Label,-40} {s.StepId,-28} {s.Residual,5:F1} m {(s.Agrees ? "" : "DISAGREES: " + string.Join(", ", s.RolesOff.Select(kv => $"{kv.Key} {kv.Value:F1}")))}");
    }

    // The whole deterministic chain for one strat; the context file is what the author reads.
    private static int Author(Dictionary<string, string> opts)
    {
        var scenario = Need(opts, "scenario");
        var strat = opts.TryGetValue("strat", out var st) && st.Length > 0 ? int.Parse(st) : 0;
        var outDir = Need(opts, "out");
        Directory.CreateDirectory(outDir);
        var registered = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType().Name == scenario) is { } found && strat < found.AiStrats.Count
            ? PlanRegistry.AllFor(scenario, found.AiStrats[strat].Name) : [];
        var planArg = opts.TryGetValue("plan", out var pl) && pl.Length > 0 ? pl : registered.Count > 0 ? string.Join(",", registered.Select(r => r.Url)) : null;
        var layoutName = opts.TryGetValue("layout", out var l) && l.Length > 0 ? l : registered.FirstOrDefault()?.Layout;
        var existing = opts.TryGetValue("lesson", out var lp) && lp.Length > 0 ? LessonLoader.Parse(File.ReadAllText(lp)) : null;
        var stem = AuthorOne(scenario, strat, Seeds(opts, "1..8"), outDir, null, planArg, layoutName, Console.Error, existing);
        Console.WriteLine($"dump     {stem}.dump.json");
        Console.WriteLine($"lesson   {stem}.lesson.json");
        Console.WriteLine($"context  {stem}.context.md");
        return 0;
    }

    // record -> skeleton -> mine -> cues -> draft [-> toolbox import -> oracle] -> context. Returns the file stem.
    private static string AuthorOne(string scenarioTypeName, int strat, List<int> seeds, string outDir, string? stemName, string? planArg, string? layoutName, TextWriter log, Lesson? existingLesson = null)
    {
        var dump = OrderRecorder.Record(scenarioTypeName, strat, seeds, log);
        var stem = Path.Combine(outDir, stemName ?? $"{dump.Scenario}.{strat}");
        File.WriteAllText(stem + ".dump.json", dump.ToJson());
        var lesson = LessonSkeleton.Generate(dump);

        var type = typeof(Game).Assembly.GetTypes().First(t => t.Name == dump.Scenario);
        var zone = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType() == type)?.Phase.Zone;
        var layout = zone is null ? null : layoutName is null ? zone.WaymarkPresets.FirstOrDefault()
            : zone.WaymarkPresets.FirstOrDefault(w => w.Name.Equals(layoutName, StringComparison.OrdinalIgnoreCase)) ?? zone.WaymarkPresets.FirstOrDefault();
        var rules = RuleMiner.Mine(dump, layout);
        var cues = CueExtractor.Extract(dump);
        lesson = LessonDraft.Draft(lesson, dump, rules, cues, Glossary.Load(Glossary.FamilyOf(type)), ModuleSource.LoadForFamily(Glossary.FamilyOf(type)));

        ToolboxPlan? plan = null;
        OracleReport? oracle = null;
        ExampleExtraction? extraction = null;
        string? planProblem = null;
        if (planArg != null && layout != null)
        {
            // Several links (plan parts) separated by ',' become one plan; a part that will not import is dropped with a note.
            var parts = planArg.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToList();
            var converted = new List<ToolboxPlan>();
            ImportReport? report = null;
            foreach (var part in parts)
            {
                try
                {
                    var (partId, raw) = FetchPlan(part);
                    var (partPlan, partReport) = ProviderFor(part).Convert(raw, partId, layout, zone is null ? null : ArenaYalms(zone));
                    converted.Add(partPlan);
                    report ??= partReport;
                    foreach (var w in partReport.Warnings) log.WriteLine($"plan {partId}: {w}");
                }
                catch (Exception e) when (e is InvalidOperationException or HttpRequestException or System.Text.Json.JsonException or InvalidDataException or ArgumentException)
                {
                    planProblem = $"{part}: {e.Message}";
                    log.WriteLine($"plan skipped: {planProblem}");
                }
            }
            if (converted.Count == 0) goto NoPlan;
            plan = ToolboxPlan.Merge(converted);
            var id = plan.Id;
            File.WriteAllText(Path.Combine(outDir, $"{id}.json"), plan.ToJson());
            var refined = ToolboxImport.RefineRoleMap(plan, dump, report!.RoleMap, out _);
            var steps = new Dictionary<string, int>();
            foreach (var (tb, stepId, _) in ToolboxImport.Align(plan, lesson, dump, refined))
                if (stepId != null) steps.TryAdd(stepId, tb);
            var link = new LessonToolbox(id, refined.ToDictionary(kv => kv.Value, kv => kv.Key), steps);
            oracle = ToolboxOracle.Check(plan, lesson, link, dump);
            lesson = lesson with { Toolbox = link with { ExampleSeed = oracle.ExampleSeed, Residual = MeanResidual(oracle) } };
            log.WriteLine($"toolbox {id}: {plan.Steps.Count} steps, {steps.Count} aligned, example seed {oracle.ExampleSeed}, {oracle.Disagreements.Count()} disagree");
            // A lesson that already pins the plan's rolls is scored again with them pinned: that is
            // the roll the player will replay, so the residual that matters is this one.
            var previous = existingLesson ?? LessonLoader.All.FirstOrDefault(l => l.Scenario == dump.Scenario && l.Strat == dump.Strat);
            var example = previous?.Toolbox?.Example is { Count: > 0 } kept ? kept : null;
            if (example is null && ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType() == type) is { } catalogScenario)
            {
                extraction = ExtractExample(plan, lesson, lesson.Toolbox!, dump, catalogScenario);
                if (extraction is { Pins.Count: > 0 }) example = extraction.Example;
                if (extraction != null) log.WriteLine($"example from the plan: {extraction.Pins.Count} pinned ({string.Join(", ", extraction.Pins.Select(p => p.Property))}), {extraction.Skipped.Count} left out");
            }
            if (example is { Count: > 0 })
            {
                var pinnedDump = OrderRecorder.Record(scenarioTypeName, strat, [oracle.ExampleSeed], TextWriter.Null, example);
                File.WriteAllText(stem + ".pinned.dump.json", pinnedDump.ToJson());
                var pinned = ToolboxOracle.Check(plan, lesson, lesson.Toolbox!, pinnedDump);
                lesson = lesson with { Toolbox = lesson.Toolbox! with { Example = new Dictionary<string, string>(example), Residual = MeanResidual(pinned) } };
                oracle = pinned;
                log.WriteLine($"example pinned ({string.Join(", ", example.Keys)}): {pinned.TotalResidual:F1} m total, {pinned.Disagreements.Count()} disagree");
            }
        }
        NoPlan:
        var wtfdig = WtfdigSource.Load(Glossary.FamilyOf(type).ToLowerInvariant());
        var texts = wtfdig?.Mechanics();
        if (wtfdig != null && texts is { Count: > 0 } && lesson.Sources.All(s => !s.Url.Contains("wtfdig", StringComparison.OrdinalIgnoreCase)))
            lesson = lesson with { Sources = [.. lesson.Sources, new LessonSource($"WTFDIG ({wtfdig.DefaultStrat}), MIT", wtfdig.Url)] };
        File.WriteAllText(stem + ".lesson.json", LessonSkeleton.ToJson(lesson));
        File.WriteAllText(stem + ".context.md", LessonContext.Write(dump, lesson, rules, cues, oracle, plan, layout, texts, extraction));
        return stem;
    }

    private static int Draft(Dictionary<string, string> opts)
    {
        var dump = OrderDump.Parse(File.ReadAllText(Need(opts, "dump")));
        var lesson = LessonLoader.Parse(File.ReadAllText(Need(opts, "lesson")));
        var type = typeof(Game).Assembly.GetTypes().FirstOrDefault(t => t.Name == dump.Scenario);
        var zone = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType() == type)?.Phase.Zone;
        var layout = Layout(opts, zone);
        var glossary = type is null ? Glossary.Empty : Glossary.Load(Glossary.FamilyOf(type));
        var drafted = LessonDraft.Draft(lesson, dump, RuleMiner.Mine(dump, layout), CueExtractor.Extract(dump), glossary, ModuleSource.LoadForFamily(Glossary.FamilyOf(type)));
        var outPath = Need(opts, "out");
        File.WriteAllText(outPath, LessonSkeleton.ToJson(drafted));
        Console.WriteLine($"draft    {outPath} ({drafted.Steps.Count(s => s.Skip)} skipped, {drafted.Steps.Count(s => s.Cue != null)} with a cue)");
        return 0;
    }

    private static int AuthorAll(Dictionary<string, string> opts)
    {
        var outDir = Need(opts, "out");
        var seeds = Seeds(opts, "1..12");
        var filter = opts.TryGetValue("scenario", out var f) ? f : "";
        var familyFilter = opts.TryGetValue("family", out var fam) ? fam : "";
        var force = opts.ContainsKey("force");
        var layoutName = opts.TryGetValue("layout", out var l) && l.Length > 0 ? l : null;
        var plans = (opts.TryGetValue("plans", out var pl) ? pl : "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Split('=')).Where(x => x.Length == 2).ToDictionary(x => x[0].Trim(), x => x[1].Trim());
        var written = 0;
        foreach (var scenario in ScenarioCatalog.Create().Scenarios)
        {
            var typeName = scenario.GetType().Name;
            var family = Glossary.FamilyOf(scenario.GetType());
            if (filter.Length > 0 && !typeName.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
            if (familyFilter.Length > 0 && !family.Equals(familyFilter, StringComparison.OrdinalIgnoreCase)) continue;
            for (var i = 0; i < scenario.AiStrats.Count; i++)
            {
                var strat = scenario.AiStrats[i];
                if (!force && LessonLoader.For(scenario, strat) != null) continue;
                var dir = Path.Combine(outDir, family);
                Directory.CreateDirectory(dir);
                Console.Error.WriteLine($"{typeName} / {strat.Name}");
                var registered = PlanRegistry.AllFor(typeName, strat.Name);
                try
                {
                    var stem = AuthorOne(typeName, i, seeds, dir, $"{typeName.Replace("Scenario", "")}.{Slug(strat.Name)}",
                        plans.GetValueOrDefault(typeName) ?? (registered.Count > 0 ? string.Join(",", registered.Select(r => r.Url)) : null),
                        layoutName ?? registered.FirstOrDefault()?.Layout, TextWriter.Null);
                    Console.WriteLine($"{stem}.lesson.json");
                    written++;
                }
                catch (Exception e)
                {
                    Console.WriteLine($"FAILED {typeName} / {strat.Name}: {e.Message}");
                }
            }
        }
        Console.WriteLine($"{written} lesson draft(s) -> {outDir}");
        return 0;
    }

    private static int Context(Dictionary<string, string> opts)
    {
        var dump = OrderDump.Parse(File.ReadAllText(Need(opts, "dump")));
        var lesson = LessonLoader.Parse(File.ReadAllText(Need(opts, "lesson")));
        var type = typeof(Game).Assembly.GetTypes().FirstOrDefault(t => t.Name == dump.Scenario);
        var zone = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.GetType() == type)?.Phase.Zone;
        var layout = Layout(opts, zone);
        var plan = opts.TryGetValue("plan", out var planPath) && planPath.Length > 0 ? ToolboxPlan.Parse(File.ReadAllText(planPath)) : null;
        var oracle = plan != null && lesson.Toolbox is { } link ? ToolboxOracle.Check(plan, lesson, link, dump) : null;
        var outPath = Need(opts, "out");
        File.WriteAllText(outPath, LessonContext.Write(dump, lesson, RuleMiner.Mine(dump, layout), CueExtractor.Extract(dump), oracle, plan, layout));
        Console.WriteLine($"context  {outPath}");
        return 0;
    }
}
