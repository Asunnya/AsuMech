using System;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace AsuMech.Core.Native.Implementations.Interop;

// Runs a director update without the big text it puts on the screen. The update itself still has to
// reach the client: the duty timer starts on it.
internal static unsafe class DutyBanner
{
    private const string Addon = "_Image";

    // The addon opens within the update; its picture loads about half a second later.
    private const int TicksToOpen = 5;

    public static void Without(Action update)
    {
        var another = Shown() != null;
        update();
        if (!another) Hide(TicksToOpen);
    }

    private static void Hide(int ticksLeft)
    {
        if (Shown() is var banner && banner != null) banner->Hide(false, false, 0);
        else if (ticksLeft > 0) Plugin.Framework.RunOnTick(() => Hide(ticksLeft - 1), delayTicks: 1);
    }

    private static AtkUnitBase* Shown()
    {
        var manager = RaptureAtkUnitManager.Instance();
        if (manager == null) return null;
        var addon = manager->GetAddonByName(Addon);
        return addon != null && addon->IsVisible ? addon : null;
    }
}
