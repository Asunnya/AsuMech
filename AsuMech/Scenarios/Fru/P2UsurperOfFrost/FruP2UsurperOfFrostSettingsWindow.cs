using System;
using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Fru.P2UsurperOfFrost;

public sealed class FruP2UsurperOfFrostSettingsWindow
{
    public FruP2UsurperOfFrostStateOverrides Overrides { get; } = new();

    private static readonly string[] OctantLabels = ["Random", "N", "NE", "E", "SE", "S", "SW", "W", "NW"];
    private static readonly string[] IcicleLabels = ["Random", "N/S", "NE/SW", "E/W", "SE/NW"];
    private static readonly string[] RedLabels = ["Random", "N + E", "NE + SE", "E + S", "SE + SW", "S + W", "SW + NW", "W + N", "NW + NE"];
    private static readonly string[] RoleLabels = ["Random", "MT", "OT", "H1", "H2", "M1", "M2", "R1", "R2"];

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private bool Plays(P2Practice mechanic) => Overrides.Practice == P2Practice.WholePhase || Overrides.Practice == mechanic;

    // Only the mechanics the picked practice plays.
    public void Draw()
    {
        if (Overrides.Practice is P2Practice.QuadrupleSlap or P2Practice.IceVeil) return;
        if (ImGui.Button("Auto")) ResetAll();
        if (Plays(P2Practice.DiamondDust)) DrawDiamondDust();
        if (Plays(P2Practice.MirrorMirror)) DrawMirrorMirror();
        if (Plays(P2Practice.LightRampant)) DrawLightRampant();
    }

    private void ResetAll()
    {
        if (Plays(P2Practice.DiamondDust)) ResetDiamondDust();
        if (Plays(P2Practice.MirrorMirror)) ResetMirrorMirror();
        if (Plays(P2Practice.LightRampant)) ResetLightRampant();
    }

    private void DrawDiamondDust()
    {
        ImGui.TextDisabled("Diamond Dust");
        if (SettingsGrid.Begin("##frup2diamonddust"))
        {
            SettingsGrid.FightOnlyNote();
            DrawKick();
            DrawTwin();
            DrawMarked();
            ComboRow("First icicles:", "##ddicicle", IcicleLabels, Overrides.FirstIcicle, v => Overrides.FirstIcicle = v);
            ComboRow("Mirror:", "##ddmirror", OctantLabels, Overrides.MirrorOctant, v => Overrides.MirrorOctant = v);
            ComboRow("Gaze:", "##ddgaze", OctantLabels, Overrides.GazeOctant, v => Overrides.GazeOctant = v);
            SettingsGrid.End();
        }
    }

    private void DrawMirrorMirror()
    {
        ImGui.TextDisabled("Mirror, Mirror");
        if (SettingsGrid.Begin("##frup2mirrormirror"))
        {
            SettingsGrid.FightOnlyNote();
            ComboRow("Hallowed Ray on:", "##mmray", RoleLabels, Overrides.RayTarget is { } r ? (int)r : null,
                v => Overrides.RayTarget = v is { } i ? (PartyRole)i : null);
            ComboRow("Blue mirror:", "##mmblue", OctantLabels, Overrides.BlueOctant, v => Overrides.BlueOctant = v);
            ComboRow("Red mirrors:", "##mmred", RedLabels, Overrides.FirstRedOctant, v => Overrides.FirstRedOctant = v);
            DrawMirrorBanish();
            SettingsGrid.End();
        }
    }

    // Solo, the player's own pick sits in this panel; a host assigns seats from the Multiplayer
    // window.
    private void DrawLightRampant()
    {
        var solo = !PerRole.SeatsActive;
        ImGui.TextDisabled("Light Rampant");
        if (SettingsGrid.Begin("##frup2lightrampant"))
        {
            if (solo) DrawDuty();
            DrawBaiters();
            DrawOrbs();
            DrawBanish();
            DrawPreFormation();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) Overrides.Duty.Clear();
        if (SettingsGrid.Begin("##frup2lightrampantplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##lrseat", editingSeat);
            DrawDuty();
            SettingsGrid.ForcedRecapRow("Duties set:", Overrides.Duty);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private static void ComboRow(string label, string id, string[] labels, int? value, Action<int?> set)
    {
        SettingsGrid.Row(label);
        var selected = (value ?? -1) + 1;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo(id, ref selected, labels, labels.Length))
            set(selected == 0 ? null : selected - 1);
    }

    private void ResetDiamondDust()
    {
        Overrides.Axe = null;
        Overrides.Stillness = null;
        Overrides.FirstIcicle = null;
        Overrides.SupportsMarked = null;
        Overrides.MirrorOctant = null;
        Overrides.GazeOctant = null;
    }

    private void DrawMarked()
    {
        var v = Overrides.SupportsMarked;
        SettingsGrid.Row("Frigid Stone:");
        if (ImGui.RadioButton("Auto##ddmarked", v == null)) Overrides.SupportsMarked = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Supports##ddmarked", v == true)) Overrides.SupportsMarked = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("DPS##ddmarked", v == false)) Overrides.SupportsMarked = false;
    }

    private void DrawKick()
    {
        var v = Overrides.Axe;
        SettingsGrid.Row("Opening kick:");
        if (ImGui.RadioButton("Auto##ddkick", v == null)) Overrides.Axe = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Axe (out)##ddkick", v == true)) Overrides.Axe = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Scythe (in)##ddkick", v == false)) Overrides.Axe = false;
    }

    private void DrawTwin()
    {
        var v = Overrides.Stillness;
        SettingsGrid.Row("Twin:");
        if (ImGui.RadioButton("Auto##ddtwin", v == null)) Overrides.Stillness = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Stillness##ddtwin", v == true)) Overrides.Stillness = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Silence##ddtwin", v == false)) Overrides.Stillness = false;
    }

    private void ResetMirrorMirror()
    {
        Overrides.RayTarget = null;
        Overrides.BlueOctant = null;
        Overrides.FirstRedOctant = null;
        Overrides.MirrorBanishPairs = null;
        Overrides.MirrorBanishSupportPairs = null;
    }

    private void DrawMirrorBanish()
    {
        var v = Overrides.MirrorBanishPairs;
        SettingsGrid.Row("Banish III:");
        if (ImGui.RadioButton("Auto##mmbanish", v == null)) Overrides.MirrorBanishPairs = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Pairs##mmbanish", v == true)) Overrides.MirrorBanishPairs = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Spread##mmbanish", v == false)) Overrides.MirrorBanishPairs = false;
    }

    // Solo's own pick only: a host's seat assignments are kept apart.
    private void ResetLightRampant()
    {
        Overrides.NorthOrbsFirst = null;
        Overrides.Pairs = null;
        Overrides.Baiters = null;
        Overrides.Duty.Mine = null;
        Overrides.PreFormation = false;
    }

    private void DrawDuty()
    {
        var v = Overrides.Duty.Effective(editingSeat);
        SettingsGrid.PlayerRow("duty:");
        if (ImGui.RadioButton("Auto##lrduty", v == null)) Overrides.Duty.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Tether##lrduty", v == LightRampantDuty.Tether)) Overrides.Duty.Set(editingSeat, LightRampantDuty.Tether);
        ImGui.SameLine();
        if (ImGui.RadioButton("Bait##lrduty", v == LightRampantDuty.Bait)) Overrides.Duty.Set(editingSeat, LightRampantDuty.Bait);
    }

    private void DrawBaiters()
    {
        var v = Overrides.Baiters;
        SettingsGrid.Row("Hammer baiters:");
        if (ImGui.RadioButton("Auto##lrbaiters", v == null)) Overrides.Baiters = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("2 DPS##lrbaiters", v == HammerBaiters.TwoDps)) Overrides.Baiters = HammerBaiters.TwoDps;
        ImGui.SameLine();
        if (ImGui.RadioButton("2 supports##lrbaiters", v == HammerBaiters.TwoSupports)) Overrides.Baiters = HammerBaiters.TwoSupports;
        ImGui.SameLine();
        if (ImGui.RadioButton("1 of each##lrbaiters", v == HammerBaiters.OneOfEach)) Overrides.Baiters = HammerBaiters.OneOfEach;
    }

    private void DrawOrbs()
    {
        var v = Overrides.NorthOrbsFirst;
        SettingsGrid.Row("First orbs:");
        if (ImGui.RadioButton("Auto##lrorbs", v == null)) Overrides.NorthOrbsFirst = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("North##lrorbs", v == true)) Overrides.NorthOrbsFirst = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("South##lrorbs", v == false)) Overrides.NorthOrbsFirst = false;
    }

    private void DrawPreFormation()
    {
        SettingsGrid.Row("Bots form up:");
        if (ImGui.RadioButton("Just in time##lrform", !Overrides.PreFormation)) Overrides.PreFormation = false;
        ImGui.SameLine();
        if (ImGui.RadioButton("As the cast starts##lrform", Overrides.PreFormation)) Overrides.PreFormation = true;
    }

    private void DrawBanish()
    {
        var v = Overrides.Pairs;
        SettingsGrid.Row("Banish III:");
        if (ImGui.RadioButton("Auto##lrbanish", v == null)) Overrides.Pairs = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Pairs##lrbanish", v == true)) Overrides.Pairs = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Spread##lrbanish", v == false)) Overrides.Pairs = false;
    }
}
