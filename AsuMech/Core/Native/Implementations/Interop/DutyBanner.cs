using System;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace AsuMech.Core.Native.Implementations.Interop;

// Runs a director update without the big text it puts on the screen. The update itself still has to
// reach the client: the duty timer starts on it.
internal static unsafe class DutyBanner
{
    public static void Without(Action update)
    {
        Hook<UIModule.Delegates.ShowImage>? hook = null;
        try
        {
            hook = Plugin.GameInterop.HookFromAddress<UIModule.Delegates.ShowImage>(
                (nint)UIModule.StaticVirtualTablePointer->ShowImage,
                (_, imageId, _, _, _) => DiagnosticLog.Info($"[DutyBanner] image {imageId} not shown."));
            hook.Enable();
        }
        catch (Exception e)
        {
            Plugin.Log.Warning($"[DutyBanner] can't hold the banner back: {e.Message}");
        }
        try { update(); }
        finally { hook?.Dispose(); }
    }
}
