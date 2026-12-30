using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Dsr.P5Death;

public sealed class DsrP5DeathSettingsWindow
{
    private static readonly string[] SlotLabels =
        ["My role's spot (NAUR H1 M1 R1 T1 | T2 R2 M2 H2, OCE H1 T1 R1 M1 | M2 R2 T2 H2, KR T1 T2 H1 H2 | M1 M2 R1 R2)", "1 (left end)", "2", "3", "4 (left centre)", "5 (right centre)", "6", "7", "8 (right end)"];

    public DsrP5DeathStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own spot sits in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        if (PerRole.SeatsActive) return;
        if (ImGui.Button("Auto")) Overrides.PlayerCongaSlot.Mine = null;

        if (SettingsGrid.Begin("##dsrp5death"))
        {
            DrawCongaSpot("Conga spot:");
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) Overrides.PlayerCongaSlot.Clear();
        if (SettingsGrid.Begin("##dsrp5deathplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp5seat", editingSeat);
            DrawCongaSpot("conga spot:");
            SettingsGrid.ForcedRecapRow("Spots set (0 is the left end):", Overrides.PlayerCongaSlot);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawCongaSpot(string label)
    {
        SettingsGrid.Row(label);
        var idx = Overrides.PlayerCongaSlot.Effective(editingSeat) is { } slot ? slot + 1 : 0;
        SettingsGrid.ItemWidth(260);
        if (ImGui.Combo("##dsrconga", ref idx, SlotLabels, SlotLabels.Length))
            Overrides.PlayerCongaSlot.Set(editingSeat, idx == 0 ? null : idx - 1);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("The place in the line facing the warrior; the bots shift to fill the rest.");
    }
}
