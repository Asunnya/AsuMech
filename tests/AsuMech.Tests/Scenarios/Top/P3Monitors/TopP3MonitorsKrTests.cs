using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Top.P3Monitors;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P3Monitors;

public class TopP3MonitorsKrTests
{
    private const float InPlace = 18.5f;
    private static readonly int Kr = TopKrTests.StratOf<TopP3MonitorsScenario>();
    private static readonly PartyRole[] Monitors = [ShieldHealer, OffTank, MeleeDpsB];
    private static readonly PartyRole[] Others = [RegenHealer, MainTank, MeleeDpsA, PhysRangedDps, CasterDps];

    private static void Deal(TopP3MonitorsStateOverrides o, MonitorCleave side)
    {
        foreach (var role in Monitors) o.Monitor[role] = true;
        o.BossSide = side;
    }

    // Drawn for Omega cleaving east; the whole layout mirrors when it cleaves west.
    [Test]
    public void AllThreeMonitorsStandOnTheSideOmegaSpares([Values] MonitorCleave side, [Values(1, 2)] int seed)
    {
        var mirror = side == MonitorCleave.Left ? new Vector2(-1f, 1f) : Vector2.One;
        var spots = BotSpots.At<TopP3MonitorsScenario>(seed, [InPlace], Kr, o => Deal((TopP3MonitorsStateOverrides)o, side))[InPlace];
        Vector2[] monitorSpots = [new(-8.3f, -12.2f), new(-13f, -5.9f), new(-13f, 5.9f)];
        Vector2[] otherSpots = [new(-1f, -17.5f), new(4f, 0f), new(14.4f, 0f), new(-0.6f, 10.4f), new(-0.7f, 18.5f)];
        foreach (var (role, spot) in Monitors.Zip(monitorSpots).Concat(Others.Zip(otherSpots)))
            TopKrTests.ExpectAt(spots, role, spot * mirror);
    }

    [Test]
    public void AMonitorOnTheCleavedSideIsHitTwiceAndDies()
        => Negative<TopP3MonitorsScenario>(OffTank, Kr)
            .Seed(1)
            .Overrides<TopP3MonitorsStateOverrides>(o => Deal(o, MonitorCleave.Right))
            .TeleportAt(InPlace, to: new(4f, 1f))
            .ShouldKillSomeone(ActionId.OversampledWaveCannonAoe);
}
