using System.Collections.Generic;
using System.Linq;
using AsuMech.Learn;
using AsuMech.Learn.Toolbox;
using AsuMech.Learn.Tools;
using AsuMech.Scenarios;
using NUnit.Framework;

namespace AsuMech.Tests.Learn.Toolbox;

// A lesson's toolbox block points at pages that exist, from steps that exist. The oracle drops a
// dangling link silently, so this is where one shows up.
public class LessonToolboxLinksTests
{
    [Test]
    public void EveryLinkedPageExistsAndEveryStepKeyNamesALessonStep()
    {
        var problems = new List<string>();
        foreach (var (lesson, link) in LessonLoader.All.SelectMany(l => l.Toolboxes.Select(t => (l, t))))
        {
            var at = $"{lesson.Scenario}/{lesson.Strat}";
            var plan = ToolboxPlans.Load(link.PlanId);
            if (plan is null) { problems.Add($"{at}: plan {link.PlanId} is not embedded"); continue; }
            var steps = lesson.Steps.ToLookup(s => MasteryStore.StepId(s.Key), s => s.Key);
            foreach (var (key, page) in link.Steps)
            {
                var part = ToolboxStepKey.Parse(key);
                var named = steps[part.StepId].ToList();
                if (named.Count == 0) problems.Add($"{at}: step {key} is not in the lesson");
                if (part.Line is { } line && named.All(k => k.Line != line)) problems.Add($"{at}: step {key} names a line no step has");
                if (part.From is { } from && (!float.IsFinite(from) || named.All(k => from <= (k.Time ?? k.From)))) problems.Add($"{at}: step {key} starts no later than the step itself");
                if (page < 0 || page >= plan.Steps.Count) problems.Add($"{at}: step {key} → page {page}, plan has {plan.Steps.Count}");
            }
            foreach (var page in link.Pages ?? [])
                if (page < 0 || page >= plan.Steps.Count) problems.Add($"{at}: extra page {page}, plan has {plan.Steps.Count}");
            var slots = plan.Steps.SelectMany(s => s.Objects).Where(o => o.Kind == "player").Select(o => o.Key).ToHashSet();
            foreach (var (role, slot) in link.RoleMap)
                if (slots.Count > 0 && !slots.Contains(slot)) problems.Add($"{at}: {role} → {slot}, the plan has {string.Join(",", slots.Order())}");
        }
        Assert.That(problems, Is.Empty, string.Join("\n", problems));
    }

    // A lesson that lists its mechanic's pages has had its links read over: the viewer must follow
    // the run through it, not sit on one page.
    [Test]
    public void ALessonThatListsItsPagesLinksAtLeastAThirdOfItsSteps()
    {
        var thin = LessonLoader.All
            .SelectMany(l => l.Toolboxes.Where(t => t.Pages is { Count: > 0 }).Select(t => (Lesson: l, Link: t)))
            .Select(x => (x.Lesson, x.Link, Drawn: DrawnSteps(x.Lesson, x.Link)))
            .Where(x => x.Drawn.Count(x.Link.Links) * 3 < x.Drawn.Count)
            .Select(x => $"{x.Lesson.Scenario}/{x.Lesson.Strat}: {x.Link.PlanId}");
        Assert.That(thin, Is.Empty);
    }

    // The taught steps of the mechanics a plan links: a phase's other mechanics have plans of their own, or none.
    private static List<string> DrawnSteps(Lesson lesson, LessonToolbox link)
    {
        var mechanics = link.Steps.Keys.Select(k => k.Split('@')[0]).ToHashSet();
        return lesson.Steps.Where(s => !s.Skip && mechanics.Contains(s.Key.Cls)).Select(s => MasteryStore.StepId(s.Key)).Distinct().ToList();
    }

    // Plans of different mechanics share one run: each step opens one plan, and no two pin a roll to different values.
    [Test]
    public void ThePlansOfOneLessonNeitherShareAStepNorPinARollTwice()
    {
        var problems = LessonLoader.All.Where(l => l.MoreToolboxes != null).SelectMany(l =>
            l.Toolboxes.SelectMany(t => t.Steps.Keys.Select(k => ToolboxStepKey.Parse(k).StepId).Distinct()).GroupBy(id => id).Where(g => g.Count() > 1).Select(g => $"{l.Scenario}/{l.Strat}: {g.Key} is in two plans")
                .Concat(l.Toolboxes.SelectMany(t => t.Example ?? []).GroupBy(kv => kv.Key).Where(g => g.Select(kv => kv.Value).Distinct().Count() > 1).Select(g => $"{l.Scenario}/{l.Strat}: {g.Key} is pinned twice")));
        Assert.That(problems, Is.Empty);
    }

    // A page that depends on a roll names one the run reports.
    [Test]
    public void EveryRollAFruPageDependsOnIsReported()
    {
        var problems = new List<string>();
        foreach (var lesson in LessonLoader.All.Where(l => l.Scenario.StartsWith("Fru")))
        {
            var scenario = ScenarioCatalog.Create().Scenarios.Single(s => s.GetType().Name == lesson.Scenario);
            var rolls = new Dictionary<string, string>();
            ScenarioRun.Execute(scenario.GetType(), 0, 1, new ScenarioRunOptions
            {
                StopAt = 1f, WriteArtifactsOnFailure = false,
                Probe = p => { if (p.Game.ActiveScenario is { } running) rolls = StateSnapshot.Of(running); },
            });
            problems.AddRange(lesson.Toolboxes.SelectMany(t => t.Steps.Keys).Where(k => k.Contains('|')).SelectMany(k => k.Split('|')[1].Split('&')).Select(c => c.Split('=')[0]).Distinct()
                .Where(name => !rolls.ContainsKey(name)).Select(name => $"{lesson.Scenario}/{lesson.Strat}: {name}"));
        }
        Assert.That(problems, Is.Empty);
    }
}
