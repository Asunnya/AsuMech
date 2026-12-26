using System;
using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Fru.P3OracleOfDarkness;

public sealed class FruP3OracleOfDarknessSettingsWindow
{
    private static readonly string[] Spokes = ["N/S", "NE/SW", "E/W", "SE/NW"];

    public FruP3OracleOfDarknessStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private bool Plays(FruP3Practice mechanic) => Overrides.Practice == FruP3Practice.WholePhase || Overrides.Practice == mechanic;

    // Only the mechanics the picked practice plays. Solo, the player's own picks sit in this panel;
    // a host assigns seats from the Multiplayer window.
    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (Plays(FruP3Practice.UltimateRelativity)) DrawUltimateRelativity();
        if (Plays(FruP3Practice.Apocalypse)) DrawApocalypse();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) ClearSeats();
        if (SettingsGrid.Begin("##frup3players"))
        {
            editingSeat = SettingsGrid.SeatRow("##p3seat", editingSeat);
            if (Plays(FruP3Practice.UltimateRelativity))
            {
                DrawFire();
                SettingsGrid.ForcedRecapRow("Fire set:", Overrides.Fire);
            }
            if (Plays(FruP3Practice.Apocalypse))
            {
                DrawWater();
                SettingsGrid.ForcedRecapRow("Dark Water set:", Overrides.DarkWater);
            }
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ClearSeats()
    {
        if (Plays(FruP3Practice.UltimateRelativity)) Overrides.Fire.Clear();
        if (Plays(FruP3Practice.Apocalypse)) Overrides.DarkWater.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetAll()
    {
        if (Plays(FruP3Practice.UltimateRelativity))
        {
            Overrides.DpsIce = null;
            Overrides.Fire.Mine = null;
        }
        if (Plays(FruP3Practice.Apocalypse))
        {
            Overrides.Rotation = null;
            Overrides.Clockwise = null;
            Overrides.SpiritTakerTarget = null;
            Overrides.DarkWater.Mine = null;
        }
    }

    private void DrawUltimateRelativity()
    {
        ImGui.TextDisabled("Ultimate Relativity");
        if (SettingsGrid.Begin("##frup3relativity"))
        {
            if (!PerRole.SeatsActive) DrawFire();
            var v = Overrides.DpsIce;
            SettingsGrid.Row("Dark Blizzard:");
            if (ImGui.RadioButton("Auto##urice", v == null)) Overrides.DpsIce = null;
            ImGui.SameLine();
            if (ImGui.RadioButton("Long DPS##urice", v == true)) Overrides.DpsIce = true;
            ImGui.SameLine();
            if (ImGui.RadioButton("Short support##urice", v == false)) Overrides.DpsIce = false;
            SettingsGrid.End();
        }
    }

    private void DrawApocalypse()
    {
        ImGui.TextDisabled("Apocalypse");
        if (SettingsGrid.Begin("##frup3apocalypse"))
        {
            if (!PerRole.SeatsActive) DrawWater();
            DrawStart();
            DrawRotation();
            DrawSpiritTaker();
            SettingsGrid.End();
        }
    }

    private void DrawFire()
    {
        var v = Overrides.Fire.Effective(editingSeat);
        SettingsGrid.PlayerRow("fire:");
        if (ImGui.RadioButton("Auto##urfire", v == null)) Overrides.Fire.Set(editingSeat, null);
        foreach (var fire in Enum.GetValues<RelativityFire>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{fire}##urfire", v == fire)) Overrides.Fire.Set(editingSeat, fire);
        }
    }

    private void DrawWater()
    {
        var v = Overrides.DarkWater.Effective(editingSeat);
        SettingsGrid.PlayerRow("Dark Water:");
        if (ImGui.RadioButton("Auto##apocwater", v == null)) Overrides.DarkWater.Set(editingSeat, null);
        foreach (var water in Enum.GetValues<ApocalypseWater>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{water}##apocwater", v == water)) Overrides.DarkWater.Set(editingSeat, water);
        }
    }

    private void DrawStart()
    {
        SettingsGrid.Row("First lights:");
        if (ImGui.RadioButton("Auto##apocstart", Overrides.Rotation == null)) Overrides.Rotation = null;
        for (var i = 0; i < Spokes.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Spokes[i]}##apocstart", Overrides.Rotation == i)) Overrides.Rotation = i;
        }
    }

    private void DrawRotation()
    {
        var v = Overrides.Clockwise;
        SettingsGrid.Row("Rotation:");
        if (ImGui.RadioButton("Auto##apocrot", v == null)) Overrides.Clockwise = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("CW##apocrot", v == true)) Overrides.Clockwise = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("CCW##apocrot", v == false)) Overrides.Clockwise = false;
    }

    private void DrawSpiritTaker()
    {
        SettingsGrid.Row("Spirit Taker:");
        if (ImGui.RadioButton("Auto##apocspirit", Overrides.SpiritTakerTarget == null)) Overrides.SpiritTakerTarget = null;
        foreach (var role in PerRole.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{SettingsGrid.RoleLabel(role)}##apocspirit", Overrides.SpiritTakerTarget == role))
                Overrides.SpiritTakerTarget = role;
        }
    }
}
