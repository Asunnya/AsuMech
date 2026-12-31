using System;
using System.Linq;
using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Umad.P5Forsaken;

public sealed class UmadP5ForsakenSettingsWindow
{
    public UmadP5ForsakenStateOverrides Overrides { get; } = new();

    private static readonly string[] SideLabels = ["Random", "On it or behind", "Ahead (clockwise)"];
    private static readonly string[] TargetLabels = ["Random each time", .. PerRole.All.Select(SettingsGrid.RoleLabel)];

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.FirstCornerAhead = null;
            Overrides.FirstCardinalAhead = null;
            Overrides.StackTarget = null;
        }

        if (!SettingsGrid.Begin("##p5forsaken")) return;
        SettingsGrid.FightOnlyNote();
        DrawSide("First corner pool:", "##forsakencorner", Overrides.FirstCornerAhead, v => Overrides.FirstCornerAhead = v);
        DrawSide("First cardinal pool:", "##forsakencardinal", Overrides.FirstCardinalAhead, v => Overrides.FirstCardinalAhead = v);

        SettingsGrid.Row("Stack marker:");
        var target = Overrides.StackTarget is { } role ? (int)role + 1 : 0;
        SettingsGrid.ItemWidth(160);
        if (ImGui.Combo("##forsakenstack", ref target, TargetLabels, TargetLabels.Length))
            Overrides.StackTarget = target == 0 ? null : (PartyRole)(target - 1);
        SettingsGrid.End();
    }

    private static void DrawSide(string label, string id, bool? current, Action<bool?> set)
    {
        SettingsGrid.Row(label);
        var index = current switch { null => 0, false => 1, true => 2 };
        SettingsGrid.ItemWidth(160);
        if (ImGui.Combo(id, ref index, SideLabels, SideLabels.Length))
            set(index switch { 1 => false, 2 => true, _ => null });
    }
}
