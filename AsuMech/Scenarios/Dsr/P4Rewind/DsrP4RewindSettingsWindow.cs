using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Dsr.P4Rewind;

public sealed class DsrP4RewindSettingsWindow
{
    public DsrP4RewindStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##dsrp4rewind")) return;
        SettingsGrid.Row("Tank LB3:");
        var tank = Overrides.LimitBreakTank;
        if (ImGui.RadioButton("Random##dsrp4lb", tank == null)) Overrides.LimitBreakTank = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("A tank played by a person has it before a bot does.");
        ImGui.SameLine();
        if (ImGui.RadioButton("MT##dsrp4lb", tank == PartyRole.MainTank)) Overrides.LimitBreakTank = PartyRole.MainTank;
        ImGui.SameLine();
        if (ImGui.RadioButton("OT##dsrp4lb", tank == PartyRole.OffTank)) Overrides.LimitBreakTank = PartyRole.OffTank;
        SettingsGrid.End();
    }
}
