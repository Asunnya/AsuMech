using System;
using System.Linq;
using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Fru.P4UsurperAndOracle;

public sealed class FruP4UsurperAndOracleSettingsWindow
{
    private static readonly string[] Shapes = ["Bowtie", "Box", "Hourglass"];
    private static readonly string[] DebuffLabels =
        ["Random", .. Enum.GetValues<CrystallizeDebuffChoice>().Select(FruP4UsurperAndOracleStateOverrides.Label)];

    public FruP4UsurperAndOracleStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private bool Plays(FruP4Practice mechanic) => FruP4UsurperAndOraclePractice.Plays(Overrides.Practice, mechanic);

    // Only the mechanics the picked practice plays. Solo, the player's own picks sit in this panel;
    // a host assigns seats from the Multiplayer window.
    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (Plays(FruP4Practice.Materialization) || Plays(FruP4Practice.DarklitDragonsong)) DrawUsurperSide();
        if (Plays(FruP4Practice.DarklitDragonsong)) DrawDarklitDragonsong();
        if (Plays(FruP4Practice.CrystallizeTime)) DrawCrystallizeTime();
    }

    public void DrawPerPlayer()
    {
        if (Overrides.Practice == FruP4Practice.Materialization) return;
        if (ImGui.Button("Auto"))
        {
            Overrides.Chained.Clear();
            Overrides.DarkWater.Clear();
            Overrides.PlayerDebuffs.Clear();
        }
        if (SettingsGrid.Begin("##frup4players"))
        {
            editingSeat = SettingsGrid.SeatRow("##p4seat", editingSeat);
            if (Plays(FruP4Practice.DarklitDragonsong))
            {
                DrawChainAndWater();
                SettingsGrid.ForcedRecapRow("Chains set:", Overrides.Chained);
                SettingsGrid.ForcedRecapRow("Dark Water set:", Overrides.DarkWater);
            }
            if (Plays(FruP4Practice.CrystallizeTime))
            {
                DrawDebuffs();
                SettingsGrid.ForcedRecapRow("Debuffs set:", Overrides.PlayerDebuffs);
            }
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawUsurperSide()
    {
        if (!SettingsGrid.Begin("##frup4usurper")) return;
        var north = Overrides.UsurperNorth;
        SettingsGrid.Row("Usurper starts:");
        if (ImGui.RadioButton("Auto##p4usurper", north == null)) Overrides.UsurperNorth = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("North##p4usurper", north == true)) Overrides.UsurperNorth = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("South##p4usurper", north == false)) Overrides.UsurperNorth = false;
        SettingsGrid.End();
    }

    private void DrawDarklitDragonsong()
    {
        ImGui.TextDisabled("Darklit Dragonsong");
        if (!SettingsGrid.Begin("##frup4darklit")) return;
        if (!PerRole.SeatsActive) DrawChainAndWater();

        SettingsGrid.Row("Chains:");
        if (ImGui.RadioButton("Auto##dlchains", Overrides.Shape == null)) Overrides.Shape = null;
        for (var i = 0; i < Shapes.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Shapes[i]}##dlchains", Overrides.Shape == i)) Overrides.Shape = i;
        }

        var wing = Overrides.EastWing;
        SettingsGrid.Row("Hallowed Wings:");
        if (ImGui.RadioButton("Auto##dlwing", wing == null)) Overrides.EastWing = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("East##dlwing", wing == true)) Overrides.EastWing = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("West##dlwing", wing == false)) Overrides.EastWing = false;

        SettingsGrid.Row("Spirit Taker:");
        if (ImGui.RadioButton("Auto##dlspirit", Overrides.SpiritTakerTarget == null)) Overrides.SpiritTakerTarget = null;
        foreach (var role in PerRole.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{SettingsGrid.RoleLabel(role)}##dlspirit", Overrides.SpiritTakerTarget == role))
                Overrides.SpiritTakerTarget = role;
        }

        SettingsGrid.Row("Akh Morn:");
        if (ImGui.RadioButton("7-1, one tank alone##dlmorn", !Overrides.LightPartyAkhMorn)) Overrides.LightPartyAkhMorn = false;
        ImGui.SameLine();
        if (ImGui.RadioButton("4-4, light parties##dlmorn", Overrides.LightPartyAkhMorn)) Overrides.LightPartyAkhMorn = true;
        SettingsGrid.End();
    }

    private void DrawChainAndWater()
    {
        var chained = Overrides.Chained.Effective(editingSeat);
        SettingsGrid.PlayerRow("chain:");
        if (ImGui.RadioButton("Auto##dlchain", chained == null)) Overrides.Chained.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Chained##dlchain", chained == true)) Overrides.Chained.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton("Free##dlchain", chained == false)) Overrides.Chained.Set(editingSeat, false);

        var water = Overrides.DarkWater.Effective(editingSeat);
        SettingsGrid.PlayerRow("Dark Water:");
        if (ImGui.RadioButton("Auto##dlwater", water == null)) Overrides.DarkWater.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Yes##dlwater", water == true)) Overrides.DarkWater.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton("No##dlwater", water == false)) Overrides.DarkWater.Set(editingSeat, false);
    }

    private void DrawCrystallizeTime()
    {
        ImGui.TextDisabled("Crystallize Time");
        if (!SettingsGrid.Begin("##frup4crystallize")) return;
        if (!PerRole.SeatsActive) DrawDebuffs();

        var slow = Overrides.SlowNorthwest;
        SettingsGrid.Row("Slowed hourglasses:");
        if (ImGui.RadioButton("Auto##ctslow", slow == null)) Overrides.SlowNorthwest = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("NW + SE##ctslow", slow == true)) Overrides.SlowNorthwest = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("NE + SW##ctslow", slow == false)) Overrides.SlowNorthwest = false;

        var corner = Overrides.Corner;
        SettingsGrid.Row("Last safe corner:");
        if (ImGui.RadioButton("Auto##ctcorner", corner == null)) Overrides.Corner = null;
        foreach (var choice in Enum.GetValues<CrystallizeCorner>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{choice}##ctcorner", corner == choice)) Overrides.Corner = choice;
        }

        SettingsGrid.Row("Spirit Taker:");
        if (ImGui.RadioButton("Auto##ctspirit", Overrides.CrystallizeSpiritTakerTarget == null)) Overrides.CrystallizeSpiritTakerTarget = null;
        foreach (var role in PerRole.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{SettingsGrid.RoleLabel(role)}##ctspirit", Overrides.CrystallizeSpiritTakerTarget == role))
                Overrides.CrystallizeSpiritTakerTarget = role;
        }

        SettingsGrid.Row("Akh Morn:");
        if (ImGui.RadioButton("7-1, one tank alone##ctmorn", !Overrides.CrystallizeLightPartyAkhMorn)) Overrides.CrystallizeLightPartyAkhMorn = false;
        ImGui.SameLine();
        if (ImGui.RadioButton("4-4, light parties##ctmorn", Overrides.CrystallizeLightPartyAkhMorn)) Overrides.CrystallizeLightPartyAkhMorn = true;
        SettingsGrid.End();
    }

    private void DrawDebuffs()
    {
        SettingsGrid.Row($"{(PerRole.SeatsActive ? "" : "Your ")}debuffs:");
        var index = Overrides.PlayerDebuffs.Effective(editingSeat) is { } choice ? (int)choice + 1 : 0;
        SettingsGrid.ItemWidth(300);
        if (ImGui.Combo("##ctplayer", ref index, DebuffLabels, DebuffLabels.Length))
            Overrides.PlayerDebuffs.Set(editingSeat, index == 0 ? null : (CrystallizeDebuffChoice)(index - 1));
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetAll()
    {
        Overrides.UsurperNorth = null;
        Overrides.Shape = null;
        Overrides.EastWing = null;
        Overrides.SpiritTakerTarget = null;
        Overrides.LightPartyAkhMorn = false;
        Overrides.Chained.Mine = null;
        Overrides.DarkWater.Mine = null;
        Overrides.PlayerDebuffs.Mine = null;
        Overrides.SlowNorthwest = null;
        Overrides.Corner = null;
        Overrides.CrystallizeSpiritTakerTarget = null;
        Overrides.CrystallizeLightPartyAkhMorn = false;
    }
}
