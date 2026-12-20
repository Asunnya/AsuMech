using Dalamud.Bindings.ImGui;

namespace AsuMech.Scenarios.Ucob.P3SeventhUmbralEra;

public sealed class UcobP3SeventhUmbralEraSettingsWindow
{
    public UcobP3SeventhUmbralEraStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) Overrides.ContinueIntoQuickmarch = false;
        if (!SettingsGrid.Begin("##ucobp3seventhumbralera")) return;
        SettingsGrid.Row("After Flatten:");
        var carryOn = Overrides.ContinueIntoQuickmarch;
        if (ImGui.Checkbox("Continue into Quickmarch Trio##ucobp3sue", ref carryOn)) Overrides.ContinueIntoQuickmarch = carryOn;
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("This part ends at Flatten, before the dragons arrive. Ticked, finishing it goes straight on into Quickmarch Trio, where the dragons dive. Off in a multiplayer session.");
        SettingsGrid.End();
    }
}
