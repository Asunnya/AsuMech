using System.Collections.Generic;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios;

// The mechanic timeline for one encounter fragment. Shared identity lives on the owning
// IZone (via Phase.Zone) and IPhase; a scenario declares only what is its own.
public interface IScenario : IWorldEventListener
{
    string Name { get; }

    // Its phase — usually `=> TopZone.P5`.
    IPhase Phase { get; }

    bool SupportsSolo => false;

    // False for a part another part already plays in full, so Whole phase and Run to end skip it.
    bool InWholeRun => true;

    // A finish goes straight on into the next part of the phase, one step of Whole phase.
    bool ContinuesIntoNextPart => false;

    // Core replication works for any scenario; this also needs the debug-bot AI replay plumbing
    // (IMultiplayerReplayable).
    bool SupportsMultiplayer => false;

    // Selectable strats. Run's selectedAi indexes this (null = solo); region buttons derive
    // from each strat's IScenarioAi.Group.
    IReadOnlyList<IScenarioAi> AiStrats { get; }

    // Seconds from start to clear, for display only; null when nobody has measured it.
    float? Duration => null;

    // How far into the phase's track the real fight is when this scenario starts.
    float BgmSecondsAtStart => 0f;

    void Run(SimWorld world, int? selectedAi);
    void Tick(float delta, float elapsed) { }

    // The fight-wide rolls only: one setting the whole sim shares.
    void DrawSettings() { }

    // Mechanic roles a single player carries -- a Limit Cut number, an Accretion, a tether. Not
    // part of DrawSettings: these are per seat, and mixing them into the fight-wide panel is
    // what made them hard to read. Drawn in their own dialog instead.
    bool HasPerPlayerSettings => false;
    void DrawPerPlayerSettings() { }

    // Stays editable while a multiplayer fight is running, unlike DrawSettings (e.g. a bot
    // tank's mitigation plan).
    void DrawMultiplayerSettings() { }

    // The overrides object DrawSettings edits, for the lobby's read-only summary
    // (ScenarioSettingsSummary); null when there is nothing to configure.
    object? SettingsOverrides => null;

    // The lobby's lines, for a scenario whose settings need their own wording.
    IReadOnlyList<string> SettingsSummary => ScenarioSettingsSummary.Describe(SettingsOverrides);

    // Per-player settings the fight can't produce together (see SettingsConflicts). A start is
    // refused while this is non-empty, rather than running something the host didn't ask for.
    IReadOnlyList<string> SettingsConflicts => [];

    // Deterministic instance-progress replay (native DirectorUpdate/AddEffect calls) with no
    // host-only dependency, so ScenarioSession.Start schedules it for a peer too.
    void RunInstanceEvents(SimWorld world) { }
}

public static class ScenarioExtensions
{
    // Menu label, e.g. "P5 Delta".
    public static string DisplayName(this IScenario scenario)
    {
        var phase = scenario.Phase;
        return string.IsNullOrEmpty(phase.Name) ? scenario.Name : $"{phase.Name} {scenario.Name}";
    }

    public static string FullName(this IScenario scenario)
        => $"{scenario.Phase.Zone.Name} — {scenario.DisplayName()}";
}
