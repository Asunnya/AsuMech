using System;
using System.Linq;
using AsuMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace AsuMech.Scenarios.Ucob.P2Nael;

public sealed class UcobP2NaelSettingsWindow
{
    private static readonly PartyRole[] Everyone = Enum.GetValues<PartyRole>();
    private static readonly string[] BearingLabels = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
    private static readonly string[] BaitLabels = ["As the strat plays it", "Fixed on markers A, B, C", "Next to the dragons"];

    public UcobP2NaelStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Array.Clear(Overrides.Quotes);
            Array.Clear(Overrides.FirePicks);
            Array.Clear(Overrides.ThunderIncludes);
            Array.Clear(Overrides.DoomIncludes);
            Array.Clear(Overrides.DivebombPicks);
            Array.Clear(Overrides.DragonPicks);
            Overrides.DivebombBaits = DivebombBaits.StratsOwn;
            Overrides.DivebombQuote = null;
        }

        if (!SettingsGrid.Begin("##ucobp2")) return;
        for (var i = 0; i < Overrides.Quotes.Length; i++)
        {
            SettingsGrid.Row($"Quote {i + 1}:");
            var labels = new[] { "Random" }.Concat(UcobP2NaelState.QuoteChoices[i].Select(q => $"{q.First} > {q.Second}")).ToArray();
            var selected = Overrides.Quotes[i] is { } pick ? pick + 1 : 0;
            SettingsGrid.ItemWidth(220);
            ImGui.Combo($"##ucobp2quote{i}", ref selected, labels, labels.Length);
            Overrides.Quotes[i] = selected == 0 ? null : selected - 1;
        }
        for (var i = 0; i < Overrides.FirePicks.Length; i++)
        {
            SettingsGrid.Row($"Fire tether {i + 1} on:");
            Overrides.FirePicks[i] = RoleCombo($"##ucobp2fire{i}", Overrides.FirePicks[i]);
        }
        for (var i = 0; i < Overrides.ThunderIncludes.Length; i++)
        {
            SettingsGrid.Row($"Thunderstruck {i + 1} on:");
            Overrides.ThunderIncludes[i] = RoleCombo($"##ucobp2thunder{i}", Overrides.ThunderIncludes[i]);
        }
        for (var i = 0; i < Overrides.DoomIncludes.Length; i++)
        {
            SettingsGrid.Row($"Doom {i + 1} on:");
            Overrides.DoomIncludes[i] = RoleCombo($"##ucobp2doom{i}", Overrides.DoomIncludes[i]);
        }
        if (Overrides.Push != NaelPush.Push)
        {
            SettingsGrid.Row("Divebomb quote:");
            var labels = new[] { "Random" }.Concat(UcobP2NaelState.DivebombQuoteChoices.Select(q => $"{q.First} > {q.Second}")).ToArray();
            var selected = Overrides.DivebombQuote is { } pick ? pick + 1 : 0;
            SettingsGrid.ItemWidth(220);
            ImGui.Combo("##ucobp2divequote", ref selected, labels, labels.Length);
            Overrides.DivebombQuote = selected == 0 ? null : selected - 1;
            for (var i = 0; i < Overrides.DivebombPicks.Length; i++)
            {
                SettingsGrid.Row($"Divebomb {i + 1} on:");
                Overrides.DivebombPicks[i] = RoleCombo($"##ucobp2dive{i}", Overrides.DivebombPicks[i]);
            }
            SettingsGrid.Row("Divebomb baits:");
            var baits = (int)Overrides.DivebombBaits;
            SettingsGrid.ItemWidth(220);
            ImGui.Combo("##ucobp2baits", ref baits, BaitLabels, BaitLabels.Length);
            Overrides.DivebombBaits = (DivebombBaits)baits;
            SettingsGrid.Row("Dragons at:");
            DrawDragonPicks();
        }
        SettingsGrid.End();
    }

    // Past five ticks the rest are locked: there are only five dragons.
    private void DrawDragonPicks()
    {
        var picks = Overrides.DragonPicks;
        var full = picks.Count(p => p) >= UcobP2NaelState.DragonCount;
        for (var i = 0; i < picks.Length; i++)
        {
            if (i % (picks.Length / 2) != 0) ImGui.SameLine();
            var picked = picks[i];
            using (ImRaii.Disabled(full && !picked))
                ImGui.Checkbox($"{BearingLabels[i]}##ucobp2dragon{i}", ref picked);
            picks[i] = picked;
        }
    }

    private static PartyRole? RoleCombo(string id, PartyRole? current, PartyRole[]? choices = null)
    {
        choices ??= Everyone;
        var labels = new[] { "Random" }.Concat(choices.Select(SettingsGrid.RoleLabel)).ToArray();
        var selected = current is { } role ? Array.IndexOf(choices, role) + 1 : 0;
        SettingsGrid.ItemWidth(140);
        ImGui.Combo(id, ref selected, labels, labels.Length);
        return selected == 0 ? null : choices[selected - 1];
    }
}
