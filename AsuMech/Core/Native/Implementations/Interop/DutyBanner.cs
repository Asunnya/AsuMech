using System;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace AsuMech.Core.Native.Implementations.Interop;

// Runs a director update with the big text it puts on the screen see-through. The update itself still
// has to reach the client: the duty timer starts on it. The addon must play out and close by itself:
// hidden from outside, it never opens again, not even in a real duty.
internal static unsafe class DutyBanner
{
    private const string Addon = "_Image";
    private const int TicksToOpen = 5;
    private const int LongestTicks = 1200;

    public static void Without(Action update)
    {
        var another = Shown() != null;
        update();
        if (!another) SeeThrough(0, opened: false);
    }

    private static void SeeThrough(int tick, bool opened)
    {
        var banner = Shown();
        if (banner != null && tick < LongestTicks) banner->SetAlpha(0);
        else if (opened || tick >= TicksToOpen)
        {
            if (Find() is var closed && closed != null) closed->SetAlpha(byte.MaxValue);
            return;
        }
        Plugin.Framework.RunOnTick(() => SeeThrough(tick + 1, opened || banner != null), delayTicks: 1);
    }

    private static AtkUnitBase* Shown() => Find() is var addon && addon != null && addon->IsVisible ? addon : null;

    private static AtkUnitBase* Find()
    {
        var manager = RaptureAtkUnitManager.Instance();
        return manager == null ? null : manager->GetAddonByName(Addon);
    }
}
