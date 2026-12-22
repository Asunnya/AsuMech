using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorSettingsWindow
{
    public TopP1PantokratorStateOverrides Overrides { get; } = new();

    private PartyRole editingSeat = PartyRole.MainTank;

    private static readonly string[] NumberLabels = ["Random", "1", "2", "3", "4"];
    private static readonly string[] WaveCannonLabels = ["Random", "First", "Second"];
    private static readonly string[] FirstFlameThrowerLabels = ["Random", "N-S", "NNE-SSW", "ENE-WSW", "E-W", "ESE-WNW", "SSE-NNW"];

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.Spin = null;
            Overrides.FirstFlameThrower = null;
            if (!PerRole.SeatsActive) Overrides.Number.Mine = Overrides.WaveCannon.Mine = null;
        }
        if (SettingsGrid.Begin("##p1pantokrator"))
        {
            DrawSpin();
            DrawFirstFlameThrower();
            if (!PerRole.SeatsActive) DrawPlayerRows();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.Number.Clear();
            Overrides.WaveCannon.Clear();
        }
        if (SettingsGrid.Begin("##p1pantokratorplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##ptseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("In Line set:", Overrides.Number);
            SettingsGrid.ForcedRecapRow("Wave Cannon set:", Overrides.WaveCannon);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawSpin()
    {
        SettingsGrid.Row("Flame Thrower spin:");
        var spin = Overrides.Spin;
        if (ImGui.RadioButton("Random##ptspin", spin == null)) Overrides.Spin = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("CW##ptspin", spin == PantokratorSpin.Clockwise)) Overrides.Spin = PantokratorSpin.Clockwise;
        ImGui.SameLine();
        if (ImGui.RadioButton("CCW##ptspin", spin == PantokratorSpin.CounterClockwise)) Overrides.Spin = PantokratorSpin.CounterClockwise;
    }

    private void DrawFirstFlameThrower()
    {
        SettingsGrid.Row("First Flame Thrower:");
        var index = Overrides.FirstFlameThrower is { } bearing ? (int)(bearing / TopP1PantokratorState.FlameThrowerStep) + 1 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##ptfirst", ref index, FirstFlameThrowerLabels, FirstFlameThrowerLabels.Length))
            Overrides.FirstFlameThrower = index == 0 ? null : (index - 1) * TopP1PantokratorState.FlameThrowerStep;
    }

    private void DrawPlayerRows()
    {
        var whose = PerRole.SeatsActive ? "" : "Your ";
        SettingsGrid.Row($"{whose}In Line:");
        var number = Overrides.Number.Effective(editingSeat) ?? 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##ptnumber", ref number, NumberLabels, NumberLabels.Length))
            Overrides.Number.Set(editingSeat, number == 0 ? null : number);

        SettingsGrid.Row($"{whose}Wave Cannon Kyrios (non-tanks):");
        var wave = Overrides.WaveCannon.Effective(editingSeat) ?? 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##ptwave", ref wave, WaveCannonLabels, WaveCannonLabels.Length))
            Overrides.WaveCannon.Set(editingSeat, wave == 0 ? null : wave);
    }
}
