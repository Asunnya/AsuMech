using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Map;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Scenarios.Fru;

public sealed class FruZone : IZone
{
    public static readonly FruZone Instance = new();
    // UNVERIFIED: no replay sends Fatebreaker's track. This is the one unused track among the fight's own.
    public static readonly Phase P1 = new(Instance, "P1", WeatherId.Fatebreaker, BgmId.Fatebreaker, envScene: 1);
    public static readonly Phase P2 = new(Instance, "P2", WeatherId.Usurper, BgmId.Usurper,
        arenaMapEffectOverrides: new Dictionary<byte, ushort> { [MapEffect.P2Platform] = 0x1 });
    public static readonly Phase P3 = new(Instance, "P3", WeatherId.Oracle, BgmId.Oracle,
        arenaMapEffectOverrides: new Dictionary<byte, ushort>
        {
            [MapEffect.OracleStage] = 0x1,
            [MapEffect.OracleFloor] = 0x1,
        });
    // P3 from the Ice Veil's fall: the Usurper's platform and sky, with the Oracle's music already on.
    public static readonly Phase P3Opening = new(Instance, "P3", WeatherId.Usurper, BgmId.Oracle,
        arenaMapEffectOverrides: new Dictionary<byte, ushort> { [MapEffect.P2Platform] = 0x1 });
    public static readonly Phase P4 = new(Instance, "P4", WeatherId.Oracle, BgmId.OracleAndUsurper,
        arenaMapEffectOverrides: new Dictionary<byte, ushort>
        {
            [MapEffect.OracleStage] = 0x1,
            [MapEffect.OracleFloor] = 0x1,
            [MapEffect.FragmentOfFate] = 0x1,
        });
    public static readonly Phase P5 = new(Instance, "P5", WeatherId.Pandora, BgmId.Pandora,
        arenaMapEffectOverrides: new Dictionary<byte, ushort> { [MapEffect.PandoraArena] = 0x1 });

    public string Name => "Futures Rewritten";

    public string ShortName => "FRU";

    public string? Expansion => "Dawntrail";
    public uint TerritoryId => 1238;
    public Vector3 Origin => new(100f, 0f, 100f);

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
        [new WaymarkLayout("Inner Circle", InnerCircleWaymarks), FruJpWaymarks.Layout];

    public DutyInitData DutyInitData => FruReplayData.DutyInitData;

    public StatusLanding? TankLimitBreakLanding => new StatusLanding(1.4f, 0.124f);

    public void Run(SimWorld world) => world.EnforceArenaBoundary(Geometry.ArenaRadius);
}
