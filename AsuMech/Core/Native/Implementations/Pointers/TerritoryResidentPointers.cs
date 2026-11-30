using System;
using Dalamud.Utility.Signatures;

namespace AsuMech.Core.Native.Implementations.Pointers;

// The client's per-zone preloader. RequestTerritory looks up TerritoryType.Resident and loads that
// Resident-sheet row (the zone's boss timelines, VFX, omens, ...), unloading the previous zone's.
// Nullable, and the static address read with a Try: a post-patch miss skips the preload instead of
// failing the plugin load.
internal unsafe class TerritoryResidentPointers
{
    [Signature("40 57 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 48 8B F9 44 8B C2 BA 5E 00 00 00", UseFlags = SignatureUseFlags.Pointer, ScanType = ScanType.Text)]
    public static RequestTerritoryDelegate? RequestTerritory { get; private set; }

    public delegate void RequestTerritoryDelegate(nint preloader, uint territoryTypeId);

    // StartTerritoryTransition's call site, the only one.
    private const string PreloaderSignature = "48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 40 0F B6 D5";

    public static nint Preloader { get; private set; }

    public static void Initialize()
    {
        try
        {
            Plugin.GameInterop.InitializeFromAttributes(new TerritoryResidentPointers());
            Preloader = Plugin.SigScanner.TryGetStaticAddressFromSig(PreloaderSignature, out var preloader) ? preloader : 0;
        }
        catch (Exception e)
        {
            DiagnosticLog.Warn($"[TerritoryResidentPointers] scan failed -- zones load without their Resident preload: {e.Message}");
            RequestTerritory = null;
            Preloader = 0;
        }
        if (RequestTerritory == null || Preloader == 0)
            DiagnosticLog.Warn($"[TerritoryResidentPointers] signature not found (RequestTerritory={(RequestTerritory != null ? "ok" : "missing")}, preloader={(Preloader != 0 ? "ok" : "missing")}) -- zones load without their Resident preload.");
    }

    // False when the scan missed; nothing is preloaded then.
    public static bool TryRequest(uint territoryTypeId)
    {
        if (RequestTerritory is not { } request || Preloader == 0) return false;
        request(Preloader, territoryTypeId);
        return true;
    }
}
