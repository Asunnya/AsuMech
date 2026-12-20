using AsuMech.Core.Game.Party;
using AsuMech.Learn;

namespace AsuMech.Windows.Learn;

internal enum RestartKind { Practice, Lesson, Drill }

internal readonly record struct RestartPlan(RestartKind Kind, LearnLevel Level = default, PartyRole Role = default);

// What a hand restart brings back: the running lesson at its level and seat, the drill (its runner
// takes the new run over), or a plain Practice run.
internal static class LessonRestart
{
    public static RestartPlan For(LearnSession? current, bool drilling)
        => current is { Ended: false } session
            ? For(lessonRunning: true, drilling || session.Drill != null, session.Level, session.Role)
            : For(lessonRunning: false, drilling, default, default);

    public static RestartPlan For(bool lessonRunning, bool drilling, LearnLevel level, PartyRole role)
    {
        if (drilling) return new RestartPlan(RestartKind.Drill);
        return lessonRunning ? new RestartPlan(RestartKind.Lesson, level, role) : new RestartPlan(RestartKind.Practice);
    }
}
