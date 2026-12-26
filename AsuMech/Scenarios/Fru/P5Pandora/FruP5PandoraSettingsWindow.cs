using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Fru.P5Pandora;

public sealed class FruP5PandoraSettingsWindow
{
    private static readonly string[] Pockets = ["S", "N", "E", "W"];

    public FruP5PandoraStateOverrides Overrides { get; } = new();

    private bool Plays(params FruP5Practice[] mechanics)
        => Overrides.Practice == FruP5Practice.WholePhase || System.Array.IndexOf(mechanics, Overrides.Practice) >= 0;

    private bool PlaysFulgentBlade => Plays(FruP5Practice.FulgentBlade, FruP5Practice.FulgentBlade2, FruP5Practice.FulgentBlade3);
    private bool PlaysParadiseRegained => Plays(FruP5Practice.ParadiseRegained, FruP5Practice.ParadiseRegained2);

    // Only the mechanics the picked practice plays.
    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (PlaysFulgentBlade) DrawFulgentBlade();
        if (PlaysParadiseRegained) DrawParadiseRegained();
        if (Plays(FruP5Practice.PandorasBox)) DrawPandorasBox();
        if (Plays(FruP5Practice.ParadiseLost)) DrawParadiseLost();
    }

    private void ResetAll()
    {
        if (PlaysFulgentBlade)
        {
            Overrides.PositionIndex = null;
            Overrides.RotationIndex = null;
            Overrides.Mirrored = null;
        }
        if (PlaysParadiseRegained)
        {
            Overrides.Rotation = null;
            Overrides.EastSecond = null;
            Overrides.DarkFirst = null;
        }
        if (Plays(FruP5Practice.PandorasBox)) Overrides.LimitBreakTank = null;
        if (Plays(FruP5Practice.ParadiseLost)) Overrides.PlayOutEnrage = false;
    }

    private void DrawFulgentBlade()
    {
        ImGui.TextDisabled("Fulgent Blade");
        if (!SettingsGrid.Begin("##frup5fulgentblade")) return;
        SettingsGrid.FightOnlyNote();
        SettingsGrid.Row("Starting pocket:");
        if (ImGui.RadioButton("Auto##fbpocket", Overrides.PositionIndex == null)) Overrides.PositionIndex = null;
        for (var i = 0; i < Pockets.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Pockets[i]}##fbpocket", Overrides.PositionIndex == i)) Overrides.PositionIndex = i;
        }
        var mirrored = Overrides.Mirrored;
        SettingsGrid.Row("Mirrored:");
        if (ImGui.RadioButton("Auto##fbmirror", mirrored == null)) Overrides.Mirrored = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("No##fbmirror", mirrored == false)) Overrides.Mirrored = false;
        ImGui.SameLine();
        if (ImGui.RadioButton("Yes##fbmirror", mirrored == true)) Overrides.Mirrored = true;
        SettingsGrid.End();
    }

    private void DrawParadiseRegained()
    {
        ImGui.TextDisabled("Paradise Regained");
        if (!SettingsGrid.Begin("##frup5paradise")) return;
        SettingsGrid.FightOnlyNote();
        var wing = Overrides.DarkFirst;
        SettingsGrid.Row("First wing:");
        if (ImGui.RadioButton("Auto##prwing", wing == null)) Overrides.DarkFirst = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Dark##prwing", wing == true)) Overrides.DarkFirst = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Light##prwing", wing == false)) Overrides.DarkFirst = false;
        var tower = Overrides.EastSecond;
        SettingsGrid.Row("Second tower:");
        if (ImGui.RadioButton("Auto##prtower", tower == null)) Overrides.EastSecond = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("East##prtower", tower == true)) Overrides.EastSecond = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("West##prtower", tower == false)) Overrides.EastSecond = false;
        SettingsGrid.End();
    }

    private void DrawPandorasBox()
    {
        ImGui.TextDisabled("Pandora's Box");
        if (!SettingsGrid.Begin("##frup5pandorasbox")) return;
        SettingsGrid.FightOnlyNote();
        var tank = Overrides.LimitBreakTank;
        SettingsGrid.Row("Tank LB3:");
        if (ImGui.RadioButton("Auto##pblb", tank == null)) Overrides.LimitBreakTank = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("MT##pblb", tank == PartyRole.MainTank)) Overrides.LimitBreakTank = PartyRole.MainTank;
        ImGui.SameLine();
        if (ImGui.RadioButton("OT##pblb", tank == PartyRole.OffTank)) Overrides.LimitBreakTank = PartyRole.OffTank;
        SettingsGrid.End();
    }

    private void DrawParadiseLost()
    {
        ImGui.TextDisabled("Paradise Lost");
        if (!SettingsGrid.Begin("##frup5paradiselost")) return;
        SettingsGrid.FightOnlyNote();
        SettingsGrid.Row("Enrage:");
        var enrage = Overrides.PlayOutEnrage;
        if (ImGui.Checkbox("Play out the enrage##pllost", ref enrage)) Overrides.PlayOutEnrage = enrage;
        SettingsGrid.End();
    }
}
