using System;
using System.Linq;
using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Fru.P1Fatebreaker;

public sealed class FruP1FatebreakerSettingsWindow
{
    public FruP1FatebreakerStateOverrides Overrides { get; } = new();

    private static readonly string[] AxisLabels = ["Random", "N/S", "NE/SW", "E/W", "NW/SE"];
    private static readonly string[] PatternLabels =
        new[] { "Random" }.Concat(FruP1FatebreakerState.FallOfFaithRolls.TowerPatterns.Select(p => string.Join("/", p))).ToArray();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private bool Plays(P1Practice mechanic) => FruP1FatebreakerPractice.Plays(Overrides.Practice, mechanic);

    // Only the mechanics the picked practice plays.
    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (Plays(P1Practice.UtopianSky)) DrawUtopianSky();
        if (Plays(P1Practice.TurnOfTheHeavens)) DrawTurnOfTheHeavens();
        if (Plays(P1Practice.FallOfFaith)) DrawFallOfFaith();
    }

    private void ResetAll()
    {
        if (Plays(P1Practice.UtopianSky)) ResetUtopianSky();
        if (Plays(P1Practice.TurnOfTheHeavens)) ResetTurnOfTheHeavens();
        if (Plays(P1Practice.FallOfFaith)) ResetFallOfFaith();
    }

    private void DrawUtopianSky()
    {
        ImGui.TextDisabled("Utopian Sky");
        if (SettingsGrid.Begin("##frup1utopiansky"))
        {
            SettingsGrid.FightOnlyNote();
            ElementRow("Cyclonic Break:", "##uscyclonic", Overrides.CyclonicFire, v => Overrides.CyclonicFire = v);
            ElementRow("Utopian Sky:", "##usutopian", Overrides.UtopianFire, v => Overrides.UtopianFire = v);
            DrawSafeAxis();
            DrawFireTargets();
            SettingsGrid.End();
        }
    }

    // Solo, the player's own pick sits in these panels; a host assigns seats from the Multiplayer
    // window.
    private void DrawTurnOfTheHeavens()
    {
        var solo = !PerRole.SeatsActive;
        ImGui.TextDisabled("Turn of the Heavens");
        if (SettingsGrid.Begin("##frup1heavens"))
        {
            if (solo) DrawBoundOfFaithDuty();
            ElementRow("Cyclonic Break:", "##thcyclonic", Overrides.ImageCyclonicFire, v => Overrides.ImageCyclonicFire = v);
            ElementRow("Turn of the Heavens:", "##thheavens", Overrides.HeavensFire, v => Overrides.HeavensFire = v);
            DrawFlameSide();
            SettingsGrid.End();
        }
    }

    private void DrawFallOfFaith()
    {
        var solo = !PerRole.SeatsActive;
        ImGui.TextDisabled("Fall of Faith");
        if (SettingsGrid.Begin("##frup1faith"))
        {
            if (solo) DrawTether();
            for (var k = 0; k < 4; k++)
            {
                var faith = k;
                ElementRow($"Fall of Faith {faith + 1}:", $"##fof{faith}", Overrides.FaithFire[faith], v => Overrides.FaithFire[faith] = v);
            }
            ElementRow("Burnt Strike:", "##fofstrike", Overrides.TowersFire, v => Overrides.TowersFire = v);
            DrawTowerSide();
            DrawTowerPattern();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) ClearSeats();
        if (SettingsGrid.Begin("##frup1players"))
        {
            editingSeat = SettingsGrid.SeatRow("##p1seat", editingSeat);
            if (Plays(P1Practice.TurnOfTheHeavens))
            {
                DrawBoundOfFaithDuty();
                SettingsGrid.ForcedRecapRow("Bound of Faith set:", Overrides.BoundOfFaith);
            }
            if (Plays(P1Practice.FallOfFaith))
            {
                DrawTether();
                SettingsGrid.ForcedRecapRow("Fall of Faith set:", Overrides.Tether);
            }
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ClearSeats()
    {
        if (Plays(P1Practice.TurnOfTheHeavens)) Overrides.BoundOfFaith.Clear();
        if (Plays(P1Practice.FallOfFaith)) Overrides.Tether.Clear();
    }

    private static void ElementRow(string label, string id, bool? value, Action<bool?> set)
    {
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto{id}", value == null)) set(null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"Fire{id}", value == true)) set(true);
        ImGui.SameLine();
        if (ImGui.RadioButton($"Lightning{id}", value == false)) set(false);
    }

    private void ResetUtopianSky()
    {
        Overrides.CyclonicFire = null;
        Overrides.UtopianFire = null;
        Overrides.SafeAxis = null;
        Overrides.FireOnTanks = null;
    }

    private void DrawSafeAxis()
    {
        SettingsGrid.Row("Safe line:");
        var selected = (Overrides.SafeAxis ?? -1) + 1;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##ussafe", ref selected, AxisLabels, AxisLabels.Length))
            Overrides.SafeAxis = selected == 0 ? null : selected - 1;
    }

    private void DrawFireTargets()
    {
        var v = Overrides.FireOnTanks;
        SettingsGrid.Row("Sinbound Fire III on:");
        if (ImGui.RadioButton("Auto##usfire", v == null)) Overrides.FireOnTanks = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Tanks##usfire", v == true)) Overrides.FireOnTanks = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Healers##usfire", v == false)) Overrides.FireOnTanks = false;
    }

    // Solo's own pick only: a host's seat assignments are kept apart.
    private void ResetTurnOfTheHeavens()
    {
        Overrides.ImageCyclonicFire = null;
        Overrides.HeavensFire = null;
        Overrides.FlameWest = null;
        Overrides.BoundOfFaith.Mine = null;
    }

    private void DrawBoundOfFaithDuty()
    {
        var v = Overrides.BoundOfFaith.Effective(editingSeat);
        SettingsGrid.PlayerRow("Bound of Faith:");
        if (ImGui.RadioButton("Auto##thduty", v == null)) Overrides.BoundOfFaith.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Tethered##thduty", v == BoundOfFaithDuty.Tethered)) Overrides.BoundOfFaith.Set(editingSeat, BoundOfFaithDuty.Tethered);
        ImGui.SameLine();
        if (ImGui.RadioButton("Free##thduty", v == BoundOfFaithDuty.Untethered)) Overrides.BoundOfFaith.Set(editingSeat, BoundOfFaithDuty.Untethered);
    }

    private void DrawFlameSide()
    {
        var v = Overrides.FlameWest;
        SettingsGrid.Row("Halos of flame:");
        if (ImGui.RadioButton("Auto##thflame", v == null)) Overrides.FlameWest = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("West##thflame", v == true)) Overrides.FlameWest = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("East##thflame", v == false)) Overrides.FlameWest = false;
    }

    private void ResetFallOfFaith()
    {
        Array.Clear(Overrides.FaithFire);
        Overrides.TowersWest = null;
        Overrides.TowersFire = null;
        Overrides.TowerPattern = null;
        Overrides.Tether.Mine = null;
    }

    private void DrawTether()
    {
        var v = Overrides.Tether.Effective(editingSeat);
        SettingsGrid.PlayerRow("Fall of Faith:");
        if (ImGui.RadioButton("Auto##foftether", v == null)) Overrides.Tether.Set(editingSeat, null);
        foreach (var slot in Enum.GetValues<FallOfFaithTether>())
        {
            ImGui.SameLine();
            var label = slot == FallOfFaithTether.None ? "None" : ((int)slot).ToString();
            if (ImGui.RadioButton($"{label}##foftether", v == slot)) Overrides.Tether.Set(editingSeat, slot);
        }
    }

    private void DrawTowerSide()
    {
        var v = Overrides.TowersWest;
        SettingsGrid.Row("Towers:");
        if (ImGui.RadioButton("Auto##fofside", v == null)) Overrides.TowersWest = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("West##fofside", v == true)) Overrides.TowersWest = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("East##fofside", v == false)) Overrides.TowersWest = false;
    }

    private void DrawTowerPattern()
    {
        SettingsGrid.Row("Soakers N/mid/S:");
        var selected = (Overrides.TowerPattern ?? -1) + 1;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##fofpattern", ref selected, PatternLabels, PatternLabels.Length))
            Overrides.TowerPattern = selected == 0 ? null : selected - 1;
    }
}
