using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Trace;
using AsuMech.Core.Native.Implementations;
using AsuMech.Core.Native.Implementations.Interop;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Multiplayer;
using AsuMech.Network;
using AsuMech.Windows.Asu;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Windows;

public sealed partial class ConfigWindow
{
    private const int ScaleStepPercent = 5;
    private const float SliderPx = 170f;

    private bool accentUnsaved;
    private int? scaleDraft;
    private bool confirmClearRecordings;
    private bool showRecordingsOverride;

    private void Switch(string label, bool value, Action<bool> set, string? note = null, string? tag = null, string? tooltip = null)
    {
        if (!SettingsRows.Switch(label, ref value, note, tag, tooltip)) return;
        set(value);
        configuration.Save();
    }

    private void Text(string label, string hint, string value, Action<string> set, int maxLength, string? note = null, string? tooltip = null, bool password = false)
    {
        if (!SettingsRows.Text(label, hint, ref value, maxLength, note, tooltip, password)) return;
        set(value);
        configuration.Save();
    }

    private void DrawGeneral()
    {
        SettingsRows.Section("Starting");
        Switch("Open the sim menu when you enter an inn", configuration.OpenSimMenuOnInn, on => configuration.OpenSimMenuOnInn = on);
        Switch("Leave the sim when a ready check comes in", configuration.LeaveSimOnReadyCheck, on => configuration.LeaveSimOnReadyCheck = on,
            "The game can't show a ready check during a run. Off, you get a chat alert instead.");
        Switch("Allow starting from FC private chambers", configuration.AllowFcChambers, on => configuration.AllowFcChambers = on,
            "Furniture may be missing until you walk out and back in.", "Experimental");

        SettingsRows.Section("Other plugins");
        Switch("Splatoon and other plugins see the fight", configuration.MirrorPullState, on => configuration.MirrorPullState = on,
            "Their layouts and scripts for the fight load and reset between pulls. Applies from the next zone-in.",
            SplatoonLoaded() ? "Splatoon loaded" : null,
            "During a run, reports the fight's zone, combat, duty and phase scene to other plugins.");
    }

    private void DrawWindowPage()
    {
        var newLayout = configuration.UseNewLayout;
        if (SettingsRows.Switch("Use the new main window", ref newLayout, tag: "Preview")) plugin.SetNewLayout(newLayout);
        if (!configuration.UseNewLayout) return;

        SettingsRows.Section("Look");
        DrawAccentColor();
        DrawWindowScale();

        SettingsRows.Section("Behavior");
        Switch("Minimize when the fight starts", configuration.MinimizeWhenFightStarts, on => configuration.MinimizeWhenFightStarts = on,
            "The main window shrinks to one line on the first start after you enter the arena. Later starts there leave it as you have it.");
    }

    // Saved once the picker is let go, not on every drag frame.
    private void DrawAccentColor()
    {
        var changed = configuration.AccentColor != Configuration.DefaultAccentColor;
        SettingsRows.Row("Main color", ControlWidth(ImGui.GetFrameHeight(), changed), () =>
        {
            if (changed && ResetButton("accent"))
            {
                configuration.AccentColor = Configuration.DefaultAccentColor;
                accentUnsaved = true;
            }
            var color = AsuTheme.Rgb(configuration.AccentColor);
            var rgb = new Vector3(color.X, color.Y, color.Z);
            if (!ImGui.ColorEdit3("##accent", ref rgb, ImGuiColorEditFlags.NoInputs)) return;
            configuration.AccentColor = AsuTheme.ToRgb(rgb);
            accentUnsaved = true;
        });
        if (!ImGui.IsMouseDown(ImGuiMouseButton.Left)) SaveAccent();
    }

    // Applied on release: resizing mid-drag would move the slider out from under the mouse.
    private void DrawWindowScale()
    {
        var width = SliderPx * SettingsRows.Scale;
        var changed = configuration.WindowScalePercent != 100 && scaleDraft == null;
        SettingsRows.Row("Window size", ControlWidth(width, changed), () =>
        {
            if (changed && ResetButton("scale"))
            {
                configuration.WindowScalePercent = 100;
                configuration.Save();
            }
            var percent = scaleDraft ?? AsuTheme.ScalePercent;
            ImGui.SetNextItemWidth(width);
            if (ImGui.SliderInt("##scale", ref percent, AsuTheme.MinScalePercent, AsuTheme.MaxScalePercent, "%d%%"))
                scaleDraft = (int)MathF.Round(percent / (float)ScaleStepPercent) * ScaleStepPercent;
            if (!ImGui.IsItemDeactivated() || scaleDraft is not { } draft) return;
            scaleDraft = null;
            configuration.WindowScalePercent = draft;
            configuration.Save();
        }, "Scales the main window and this one.", tooltip: "Ctrl+click to type a value.");
    }

    private static float ControlWidth(float control, bool withReset)
        => withReset ? control + ImGui.GetStyle().ItemSpacing.X + Flow.ButtonWidth("Reset") : control;

    private static bool ResetButton(string id)
    {
        var clicked = ImGui.Button($"Reset##{id}");
        ImGui.SameLine();
        return clicked;
    }

    // Also on close and unload: a pick still held in memory is lost when the plugin reloads.
    private void SaveAccent()
    {
        if (!accentUnsaved) return;
        configuration.Save();
        accentUnsaved = false;
    }

    private void DrawFight()
    {
        SettingsRows.Section("Your actions");
        Switch("Resolve your own actions", configuration.EnableUserActions, on =>
        {
            configuration.EnableUserActions = on;
            if (on) Natives.UserActions.Enable();
            else Natives.UserActions.Disable();
        });
        if (configuration.EnableUserActions)
            using (SettingsRows.Nested())
            {
                SettingsRows.Row("Slidecast window", 150f * SettingsRows.Scale, () =>
                {
                    var threshold = configuration.CastInterruptThreshold;
                    if (!ImGui.InputFloat("##slidecast", ref threshold, 0.05f, 0.1f, "%.2f s")) return;
                    configuration.CastInterruptThreshold = Math.Clamp(threshold, 0f, 5f);
                    configuration.Save();
                });
                Switch("Require tank mitigation", configuration.EnableTankMitigation, on => configuration.EnableTankMitigation = on,
                    "Some tankbusters check your mitigation, depending on the scenario.");
            }

        SettingsRows.Section("On screen and sound");
        Switch("Show success and failure marks", configuration.EnableMechanicResultMarks, on => configuration.EnableMechanicResultMarks = on);
        Switch("Hide \"Duty Commenced\"", configuration.HideDutyCommenced, on => configuration.HideDutyCommenced = on,
            "The duty timer doesn't show either.");
        Switch("Hide the bots", configuration.HideBots, on => configuration.HideBots = on,
            "Only on your screen. They still move, soak and take hits, and other players stay visible.");
        Switch("Show speed control", configuration.ShowSpeedControl, on => configuration.ShowSpeedControl = on,
            "Under God mode in the main window. Bots can die at other speeds, since they still run at normal speed.");
        Switch("Suppress scenario music", configuration.SuppressBgm, on => configuration.SuppressBgm = on);
    }

    private void DrawLearn()
    {
        SettingsRows.Section("During any run");
        Switch("Explain the targeted bot", configuration.ShowBotInspector, on => configuration.ShowBotInspector = on,
            "Target a bot to see which strat call sent it there, and the lesson's rule for that step.");
        Switch("Show a real pull's party beside the sim", configuration.ShowGhost, on => configuration.ShowGhost = on,
            "Rings where a real group stood at each moment. A reference, not the answer.");
        if (configuration.ShowGhost)
            using (SettingsRows.Nested())
            {
                Text("Recording", ".csv, .csv.gz or ACT .log", configuration.GhostSource, path => configuration.GhostSource = path, 400, Learn.GhostOverlay.Status);
                SettingsRows.Row("Pull", 110f * SettingsRows.Scale, () =>
                {
                    var pull = configuration.GhostPull;
                    if (!ImGui.InputInt("##ghost-pull", ref pull)) return;
                    configuration.GhostPull = Math.Max(1, pull);
                    configuration.Save();
                });
                Switch("Only my seat", configuration.GhostOnlyMine, on => configuration.GhostOnlyMine = on);
            }

        SettingsRows.Section("During a lesson, never in Exam");
        Switch("Show the next casts", configuration.ShowTimelinePanel, on => configuration.ShowTimelinePanel = on,
            "Top right, with a countdown and the lesson's steps among the casts.");
        DrawHazardLevels();
    }

    private void DrawHazardLevels()
    {
        string[] levels = ["Observe", "Guided", "Assisted"];
        var width = levels.Sum(Flow.ButtonWidth) + ImGui.GetStyle().ItemSpacing.X * (levels.Length - 1);
        SettingsRows.Row("Show the areas about to hit", width, () =>
        {
            LevelChip(levels[0], configuration.ShowHazardsObserve, on => configuration.ShowHazardsObserve = on);
            ImGui.SameLine();
            LevelChip(levels[1], configuration.ShowHazardsGuided, on => configuration.ShowHazardsGuided = on);
            ImGui.SameLine();
            LevelChip(levels[2], configuration.ShowHazardsAssisted, on => configuration.ShowHazardsAssisted = on);
        }, "The outline is the one the sim checks you against, red when you're inside it.");
    }

    private void LevelChip(string label, bool on, Action<bool> set)
    {
        using var pill = AsuTheme.PushPill();
        using var fill = on ? AsuTheme.PushAccentButton() : null;
        if (!ImGui.Button(label)) return;
        set(!on);
        configuration.Save();
    }

    // Zoning into a savage, ultimate or extreme asks in chat; the recorder itself never starts
    // while a scenario is loaded.
    private void DrawRecordings()
    {
        var recorder = Plugin.Recorder;
        ImGui.TextWrapped(recorder.Recording ? $"Recording: {recorder.Rows} rows, {recorder.Elapsed:mm\\:ss} -- {recorder.Path}"
            : recorder.Armed ? "Armed: starts as soon as you're in the duty."
            : recorder.Path is { } last ? $"Idle. Last recording: {last}" : "Idle.");
        if (recorder.MissingHooks.Count > 0)
            ImGui.TextColored(new Vector4(1f, 0.6f, 0.3f, 1f), $"Not recorded this build: {string.Join(", ", recorder.MissingHooks)}");

        SettingsRows.Section("Recording");
        Switch("Ask to record real pulls", configuration.AskToRecordPulls, on => configuration.AskToRecordPulls = on,
            "A chat line asks when you enter a savage, ultimate or extreme.",
            tooltip: "It offers Yes / No / Always here. Every cast, ability, status, spawn and position goes to a CSV in the SimTimeline format, for replay-diff against the scenario. /asu rec starts one anywhere.");
        if (configuration.RecordAlwaysTerritories.Count is > 0 and var always
            && SettingsRows.Button($"Always recording in {always} dut{(always == 1 ? "y" : "ies")}", "Forget"))
        {
            configuration.RecordAlwaysTerritories.Clear();
            configuration.Save();
        }
        Text("Folder", "plugin config folder/replays", configuration.PullRecordingsDir, dir => configuration.PullRecordingsDir = dir, 260);
        DrawSavedRecordings(recorder);
        Switch("Also save my combat parser's log", configuration.AttachParserLog, on => configuration.AttachParserLog = on,
            "The part of its network log the pull covers, with player names and chat left out.",
            tooltip: "Every recording comes with a network .log of the pull written by AsuMech. With this on and a combat parser running, the parser's own is saved beside it as _parser.log. Player names become \"player 1\", \"player 2\"... as in the recording.");
        if (configuration.AttachParserLog)
            using (SettingsRows.Nested())
                Text("Parser log folder", "found on its own", configuration.ParserLogDir, dir => configuration.ParserLogDir = dir, 260,
                    tooltip: "Only needed when your parser keeps its network logs somewhere other than its default folder.");

        SettingsRows.Section("Sending");
        Switch("Send finished recordings to the study server", configuration.UploadRecordings, on => configuration.UploadRecordings = on,
            "Whoever studies the fight gets your pulls. A sent file leaves your disk unless you keep a copy.");
        if (configuration.UploadRecordings)
            using (SettingsRows.Nested())
                DrawRecordingsServer();
    }

    private void DrawRecordingsServer()
    {
        Switch("Keep a copy after sending", configuration.KeepRecordingsAfterUpload, on => configuration.KeepRecordingsAfterUpload = on);
        var (relay, _) = configuration.RecordingsDestination();
        if (relay.Length > 0)
        {
            var peerId = RelayWire.PeerId(RelayWire.RelayCredential(configuration.EnsurePeerSecret(), relay)).ToString();
            if (SettingsRows.Button("Your id on the server", "Copy my id", tooltip: $"{peerId} on {relay}: what its operator puts in --recordings-from to allow you."))
                ImGui.SetClipboardText(peerId);
        }
        else ImGui.TextDisabled("No recordings server in this build.");

        var another = showRecordingsOverride || configuration.RecordingsRelayUrl.Length > 0;
        if (!another)
        {
            if (SettingsRows.Button("Another server", "Set up")) showRecordingsOverride = true;
            return;
        }
        Text("Another server", "wss://host (empty = built-in)", configuration.RecordingsRelayUrl, url =>
        {
            configuration.RecordingsRelayUrl = url;
            showRecordingsOverride = true;
        }, 200);
        Text("Its password", "Server password", configuration.RecordingsRelayToken, token => configuration.RecordingsRelayToken = token, 200, password: true);
    }

    private void DrawSavedRecordings(PullRecorder recorder)
    {
        const string delete = "Delete all", confirm = "Really delete?", cancel = "Cancel";
        var files = RecordingFiles.List(recorder.Directory);
        if (files.Count == 0)
        {
            confirmClearRecordings = false;
            SettingsRows.Row("No recordings on your disk", 0f, () => { });
            return;
        }
        var megabytes = files.Sum(f => f.Length) / (1024f * 1024f);
        var width = confirmClearRecordings ? Flow.ButtonWidth(confirm) + ImGui.GetStyle().ItemSpacing.X + Flow.ButtonWidth(cancel) : Flow.ButtonWidth(delete);
        SettingsRows.Row($"{files.Count} recording{(files.Count == 1 ? "" : "s")} on your disk", width, () =>
        {
            if (!confirmClearRecordings)
            {
                if (ImGui.Button(delete)) confirmClearRecordings = true;
                return;
            }
            using (AsuTheme.PushTextColor(AsuTheme.Bad))
                if (ImGui.Button(confirm))
                {
                    var deleted = RecordingFiles.DeleteAll(recorder.Directory, recorder.Writing);
                    confirmClearRecordings = false;
                    Plugin.ChatGui.Print($"[AsuMech] Deleted {deleted} recording{(deleted == 1 ? "" : "s")}.");
                }
            ImGui.SameLine();
            if (ImGui.Button(cancel)) confirmClearRecordings = false;
        }, $"{megabytes:0.0} MB");
    }

    private void DrawMultiplayer()
    {
        SettingsRows.Section("Server");
        if (Plugin.Multiplayer.InSession)
            ImGui.TextDisabled("Changes apply the next time you host or join.");

        var activeUrl = configuration.ActiveRelayUrl();
        var valid = MultiplayerUi.IsPlausibleRelayUrl(activeUrl);
        // Only a server the player typed in, or asked about, is contacted from here: opening Settings
        // mustn't contact the default server for someone who never uses multiplayer. The Multiplayer
        // screen asks.
        var ask = configuration.UseCustomRelay || (askedForLocations && !RelayGroups.Known);
        (RelayServerStatus.Reachability State, bool RequiresPassword)? status =
            !valid ? null : ask ? RelayServerStatus.Of(activeUrl) : RelayServerStatus.Known(activeUrl);
        var needsPassword = status?.RequiresPassword ?? false;

        foreach (var builtIn in DefaultRelay.All)
        {
            var picked = !configuration.UseCustomRelay && configuration.BuiltInRelay == builtIn.Choice;
            if (SettingsRows.Radio(builtIn.Name, picked, tag: builtIn.Choice == BuiltInRelayChoice.Everscloset ? "Default" : null))
                UseBuiltInRelay(builtIn.Choice);
            if (!picked) continue;
            using (SettingsRows.Nested())
            {
                if (status is { } builtInStatus) MultiplayerUi.DrawServerStatus(builtInStatus.State);
                DrawLocations(builtIn.Location);
                DrawHostOn();
            }
        }

        if (SettingsRows.Radio("Custom server", configuration.UseCustomRelay)) UseCustomRelay(true);
        if (!configuration.UseCustomRelay) return;
        using (SettingsRows.Nested())
        {
            if (status is { } customStatus) MultiplayerUi.DrawServerStatus(customStatus.State);
            Text("Address", "relay.example.com:7890", customRelayUrl, url =>
            {
                customRelayUrl = configuration.RelayServerUrl = url;
                // Shows the password saved for this server, if any. Hidden rather than cleared while
                // the address points elsewhere, so a typo doesn't lose it.
                relayPassword = configuration.TokenForRelay(url);
            }, 256);
            if (!valid && !string.IsNullOrWhiteSpace(customRelayUrl))
                ImGui.TextColored(MultiplayerUi.BadColor, "Doesn't look like a valid server address.");
            DrawLocations(null);
            if (needsPassword && !Configuration.IsBuiltInRelay(activeUrl))
                Text("Password", "Server password", relayPassword, password =>
                {
                    configuration.RelayAccessToken = relayPassword = password;
                    configuration.RelayTokenOrigin = Configuration.OriginOf(configuration.ActiveRelayUrl());
                }, 128, password: true);
            DrawHostOn();
            MultiplayerUi.DrawLink("How to run your own server", MultiplayerUi.RelayReadmeUrl);
        }
    }

    // A default server may run in several locations, which only its list says: until that's
    // fetched, naming the one built in would read as the only one. Pings come from the
    // Multiplayer screen; Settings never measures them.
    private void DrawLocations(string? builtIn)
    {
        if (!RelayGroups.Known)
        {
            if (builtIn != null && SettingsRows.Button("Locations", "Connect", "Asks the server which locations it has.")) askedForLocations = true;
            return;
        }
        if (RelayGroups.Current is not { Members.Length: > 1 } group)
        {
            if ((RelayGroups.Current?.Members[0].Location ?? builtIn) is { } location) ImGui.TextDisabled($"Location: {location}");
            return;
        }
        ImGui.TextDisabled("Locations:");
        foreach (var member in group.Members) ImGui.BulletText($"{member.Location}{MultiplayerUi.PingSuffix(member.Url)}");
    }

    private void DrawHostOn()
    {
        if (RelayGroups.Current is not { Members.Length: > 1 } group) return;
        const string closest = "Closest (automatic)";
        var chosen = group.Members.FirstOrDefault(m => RelayGroups.SameServer(m.Url, configuration.HostRelayUrl));
        SettingsRows.Row("Host on", 240f * SettingsRows.Scale, () =>
        {
            if (!ImGui.BeginCombo("##hostOn", chosen?.Location ?? closest)) return;
            if (ImGui.Selectable(closest, chosen is null)) SetHostOn("");
            foreach (var member in group.Members)
                if (ImGui.Selectable($"{member.Location}{MultiplayerUi.PingSuffix(member.Url)}###hostOn{member.Number}", member == chosen))
                    SetHostOn(member.Url);
            ImGui.EndCombo();
        }, "Where sessions you host run. Players who join are connected there automatically.");
    }

    private void SetHostOn(string url)
    {
        configuration.HostRelayUrl = url;
        configuration.Save();
    }

    private void UseCustomRelay(bool custom)
    {
        configuration.UseCustomRelay = custom;
        configuration.Save();
        relayPassword = configuration.TokenForRelay(configuration.ActiveRelayUrl());
    }

    private void UseBuiltInRelay(BuiltInRelayChoice choice)
    {
        configuration.BuiltInRelay = choice;
        UseCustomRelay(false);
    }

    private void DrawAdvanced()
    {
        SettingsRows.Section("Firewall");
        DrawFirewallOpcodes();

        SettingsRows.Section("Logs");
        Switch("Event logging", configuration.EnableEventLogging, on =>
        {
            configuration.EnableEventLogging = on;
            if (on) Plugin.LogManager.Open();
            else Plugin.LogManager.Close();
        }, "Writes what happens in each run to a file.");
        if (SettingsRows.Button("Logs folder", "Open")) Plugin.LogManager.OpenLogsFolder();
#if DEBUG
        DrawSafeMode();
#endif
    }

    private void DrawFirewallOpcodes()
    {
        const string refresh = "Refresh opcodes";
        var blocked = RunsBlocked;
        var status = OpcodeUpdater.Downloading ? "Fetching them..."
            : blocked ?? (configuration.ZoneFirewallOpcodesFrom is { Length: > 0 } from
                ? $"{(from == "stored" ? "An earlier patch's" : from == "community table" ? "The community opcode table's" : $"Patch {from}'s")} (Hyperborea has none for this patch yet)."
                : "This patch's.");
        if (OpcodeUpdater.LastFailure is { } failed && !OpcodeUpdater.Downloading) status += $"\nLast try: {failed}.";
        using var warning = blocked == null ? null : AsuTheme.PushTextColor(AsuTheme.Bad);
        SettingsRows.Row("Firewall opcodes", Flow.ButtonWidth(refresh), () =>
        {
            ImGui.BeginDisabled(OpcodeUpdater.Downloading || OpcodeUpdater.Instance == null || ZoneControl.StayUnderway);
            if (ImGui.Button(refresh)) OpcodeUpdater.Instance?.Refresh();
            ImGui.EndDisabled();
        }, status, tooltip: "Fetches the firewall's opcodes from Hyperborea's list again, e.g. once it publishes this patch's.");
    }

#if DEBUG
    private void DrawSafeMode()
    {
        SettingsRows.Section("Debug");
        var safeMode = configuration.SafeMode;
        if (!SettingsRows.Switch("Safe mode", ref safeMode, safeMode
                ? "Cuts you off from server traffic while in the sim zone: no party changes, ready checks or duty pops."
                : "Off: server packets reach the engine, so party updates, ready checks and duty pops show, and the sim zone breaks more easily. You still can't send anything to the server."))
            return;
        configuration.SafeMode = safeMode;
        configuration.Save();
    }
#endif

    private static bool SplatoonLoaded()
        => Plugin.PluginInterface.InstalledPlugins.Any(p => p.InternalName == "Splatoon" && p.IsLoaded);
}
