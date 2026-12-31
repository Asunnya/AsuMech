using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Geometry;
using AsuMech.Core.Map;

namespace AsuMech.Scenarios.Dsr;

// The territory's BGM is a null track; P1 plays InstanceContent 30106's and the director switches it each phase.
public sealed class DsrZone : IZone
{
    private const ushort BgmId = 920;
    private const ushort ThordanBgm = 921;
    private const ushort NidhoggBgm = 922;
    private const ushort EyesBgm = 923;
    private const ushort RewindBgm = 924;
    private const ushort DarkThordanBgm = 925;
    private const ushort DoubleDragonsBgm = 926;
    private const ushort DragonKingBgm = 907;
    private const byte FairSkies = 2;
    public const byte Oppression = 45;
    private const byte DarkThordanWeather = 46;
    private const byte DragonKingWeather = 47;
    private const byte Clouds = 3;

    public static readonly DsrZone Instance = new();
    public static readonly Phase Knights = new(Instance, "P1", FairSkies, BgmId);
    public static readonly Phase Thordan = new(Instance, "P2", Oppression, ThordanBgm, envScene: 4);
    public static readonly Phase Nidhogg = new(Instance, "P3", Clouds, NidhoggBgm, envScene: 6);
    // UNVERIFIED: the eyes' weather; P3's is kept.
    public static readonly Phase Eyes = new(Instance, "P4", Clouds, EyesBgm);
    // UNVERIFIED: the weather; the prison's own scene, P1's, is kept.
    public static readonly Phase Rewind = new(Instance, "P4", FairSkies, RewindBgm);
    public static readonly Phase DarkThordan = new(Instance, "P5", DarkThordanWeather, DarkThordanBgm, envScene: 5);
    public static readonly Phase DoubleDragons = new(Instance, "P6", Clouds, DoubleDragonsBgm);
    public static readonly Phase DragonKing = new(Instance, "P7", DragonKingWeather, DragonKingBgm);

    public string Name => "Dragonsong's Reprise";

    public string ShortName => "DSR";

    public string? Expansion => "Endwalker";
    public uint TerritoryId => 968;
    public Vector3 Origin => new(100f, 0f, 100f);
    public DutyInitData DutyInitData => DutyInitData.Unknown(Origin);
    public IArenaShape Arena => new CircleArena(DsrConstants.Geometry.ThordanArenaRadius);

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
        [
            new WaymarkLayout("DSR Phase 1", DsrConstants.Phase1Waymarks), new WaymarkLayout("NAUR", DsrConstants.NaurWaymarks),
            new WaymarkLayout("OCE P1", DsrConstants.OceP1Waymarks), new WaymarkLayout("OCE", DsrConstants.OceWaymarks),
            new WaymarkLayout("LPDU", DsrConstants.LpduWaymarks),
            new WaymarkLayout("KR P1", DsrConstants.KrP1Waymarks), new WaymarkLayout("KR", DsrConstants.KrWaymarks),
        ];
}
