using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Geometry;
using AsuMech.Core.Map;

namespace AsuMech.Scenarios.M12s;

// UNVERIFIED: the fight's music; it keeps the inn's for now.
public sealed class M12sZone : IZone
{
    public static readonly M12sZone Instance = new();
    public static readonly Phase P1 = new(Instance, "Phase 1", 108, 0);
    public static readonly Phase P2 = new(Instance, "Phase 2", 105, 0,
        arenaMapEffectOverrides: new Dictionary<byte, ushort> { [0x00] = 0x4000, [0x01] = 1, [0x1F] = 1, [0x20] = 1, [0x21] = 1 });

    public string Name => "AAC Heavyweight M4 (Savage)";

    public string ShortName => "M12S";

    public string? Tier => "Heavyweight";
    public string Category => "Savage";
    public string? Expansion => "Dawntrail";
    public uint TerritoryId => 1327;
    public Vector3 Origin => new(100f, 0f, 100f);
    // The default entrance sits 16y south, past this arena's 15y south wall.
    public DutyInitData DutyInitData => DutyInitData.Unknown(Origin) with
    {
        EntranceBarrier = new EntranceBarrier(0, 0, 0, Origin + new Vector3(0f, 0f, 13f), MathF.PI),
        PlayerSpawn = Origin + new Vector3(0f, 0f, 13f),
        HelperPool = new HelperPool(M12sConstants.BNpcBaseId.Helper, 43),
        // Every slot rests at 4 at zone-in and on each wipe: Act 3's broken floor comes back whole.
        MapEffectSnapshot = Enumerable.Repeat((ushort)4, 42).ToArray(),
    };
    public IArenaShape Arena => new RectArena(M12sConstants.Geometry.P1HalfWidth, M12sConstants.Geometry.P1HalfDepth);

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
    [
        new WaymarkLayout("Toxic Friends", M12sConstants.ToxicWaymarks),
        new WaymarkLayout("M12 P2", M12sConstants.DnP2Waymarks),
        new WaymarkLayout("Banana", M12sConstants.BananaWaymarks),
        new WaymarkLayout("KR", M12sConstants.KrP1Waymarks),
    ];
}
