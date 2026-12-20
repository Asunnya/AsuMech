using AsuMech.Core.Game.Party;
using AsuMech.Learn;

namespace AsuMech.Windows.Learn;

// Learn is a plain run that stays on the Learn tab; Drill is a plain run the drill runner takes over.
internal enum StartKind { Practice, Learn, Lesson, Drill }

internal readonly record struct StartPlan(StartKind Kind, LearnLevel Level = default, PartyRole Role = default);

internal readonly record struct RunningLesson(LearnLevel Level, PartyRole Role);

// A running lesson restarts at its own level and seat, whichever tab is showing.
internal static class LearnStart
{
    public static StartPlan For(bool learnTab, bool hasLesson, LearnLevel pickedLevel, PartyRole pickedRole, bool drilling, RunningLesson? running)
    {
        if (drilling) return new StartPlan(StartKind.Drill);
        if (running is { } lesson) return new StartPlan(StartKind.Lesson, lesson.Level, lesson.Role);
        if (!learnTab) return new StartPlan(StartKind.Practice);
        return hasLesson ? new StartPlan(StartKind.Lesson, pickedLevel, pickedRole) : new StartPlan(StartKind.Learn);
    }

    public static RunningLesson? Running(LearnSession? current)
        => current is { Ended: false } session ? new RunningLesson(session.Level, session.Role) : null;

    public static bool Drilling(LearnSession? current, bool drillActive)
        => drillActive || current is { Ended: false, Drill: not null };
}
