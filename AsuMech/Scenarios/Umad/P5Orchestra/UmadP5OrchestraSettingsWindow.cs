using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Umad.P5Orchestra;

public sealed class UmadP5OrchestraSettingsWindow
{
    public UmadP5OrchestraStateOverrides Overrides { get; } = new();

    // UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.RegenHealer;

    // Index-aligned with OrchestraJob, after Random.
    private static readonly string[] JobLabels = ["Random", "Hit first, then out", "Bait the second"];

    // Solo, the player's own job sits in this panel; a host assigns seats from the Multiplayer window.
    public void Draw()
    {
        if (PerRole.SeatsActive)
        {
            SettingsGrid.FightOnlyNote();
            return;
        }
        if (ImGui.Button("Auto")) Overrides.Holy.Mine = null;
        if (!SettingsGrid.Begin("##p5orchestra")) return;
        DrawJob();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) Overrides.Holy.Clear();
        if (SettingsGrid.Begin("##p5orchestraplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##orchestraseat", editingSeat);
            DrawJob();
            SettingsGrid.ForcedRecapRow("Holies set:", Overrides.Holy);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawJob()
    {
        SettingsGrid.Row($"{(PerRole.SeatsActive ? "" : "Your ")}Holy (not tanks):");
        var index = Overrides.Holy.Effective(editingSeat) is { } job ? (int)job + 1 : 0;
        SettingsGrid.ItemWidth(180);
        if (ImGui.Combo("##orchestrajob", ref index, JobLabels, JobLabels.Length))
            Overrides.Holy.Set(editingSeat, index == 0 ? null : (OrchestraJob)(index - 1));
    }
}
