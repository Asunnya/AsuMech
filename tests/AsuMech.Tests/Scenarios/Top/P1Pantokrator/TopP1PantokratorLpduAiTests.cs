using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top;
using AsuMech.Scenarios.Top.P1Pantokrator;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P1Pantokrator;

// Bearings are taken around Omega, 0 = north, clockwise.
public class TopP1PantokratorLpduAiTests
{
    private const float BeforeTheNumbers = 10f;
    private const float AfterTheFlex = 12.5f;
    private const float BeforeTheFirstFlameThrowerResolves = 16f;
    private const float FirstSet = 22.29f;
    private const float WaveCannonSpreads = 47f;

    private static readonly int Lpdu = new TopP1PantokratorScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai.Name == "LPDU")
        .index;

    private static readonly int Kr = TopKrTests.StratOf<TopP1PantokratorScenario>();

    private sealed record Snapshot(TopP1PantokratorState State, IReadOnlyDictionary<PartyRole, Vector2> At);

    private static Snapshot Take(float time, int seed, PartyRole player = MainTank, Action<TopP1PantokratorStateOverrides>? set = null, int? strat = null)
    {
        TopP1PantokratorState? state = null;
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(TopP1PantokratorScenario), strat ?? Lpdu, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = time + 0.1f,
            Overrides = o => set?.Invoke((TopP1PantokratorStateOverrides)o),
            Probe = p =>
            {
                state ??= (p.Game.ActiveScenario as TopP1PantokratorScenario)?.LastState;
                if (!p.Crossed(time)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member)
                        at[role] = new Vector2(member.Position.X, member.Position.Z) - Omega;
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(at, Has.Count.EqualTo(8), "every seat seen");
        return new Snapshot(state!, at);
    }

    private static readonly Vector2 Omega = new(TopP1PantokratorScenario.OmegaSpot.X, TopP1PantokratorScenario.OmegaSpot.Z);

    private static float BearingOf(Vector2 point) => (TopCompass.Bearing(point) + 360f) % 360f;

    private static void ExpectBearing(Vector2 point, float bearing, float within, string what)
        => Assert.That(MathF.Abs(TopCompass.Turn(bearing, BearingOf(point))), Is.LessThanOrEqualTo(within), $"{what} at {BearingOf(point):0}");

    [Test]
    public void LightPartiesWaitNorthAndSouth([Values(1, 2, 3)] int seed)
    {
        var shot = Take(BeforeTheNumbers, seed);
        foreach (var role in PerRole.All)
            ExpectBearing(shot.At[role], TopLightParties.IsLpduNorth(role) ? 0f : 180f, 20f, $"{role}");
    }

    [Test]
    public void AfterTheFlexEachGroupHoldsOneOfEveryNumber([Range(1, 8)] int seed)
    {
        var shot = Take(AfterTheFlex, seed);
        var north = PerRole.All.Where(role => shot.At[role].Y < 0f).ToList();
        Assert.That(north, Has.Count.EqualTo(4));
        Assert.That(north.Select(shot.State.NumberOf), Is.EquivalentTo(new[] { 1, 2, 3, 4 }));
        Assert.That(north, Is.EquivalentTo(PerRole.All.Where(TopLightParties.SplitByLpduInLine(shot.State.WithNumber).GetValueOrDefault)));
    }

    [Test]
    public void NorthGroupGoesEastWhenTheFirstFlameThrowerPointsNorth(
        [Values(PantokratorSpin.Clockwise, PantokratorSpin.CounterClockwise)] PantokratorSpin spin)
    {
        var shot = Take(BeforeTheFirstFlameThrowerResolves, 1, set: o =>
        {
            o.FirstFlameThrower = 0f;
            o.Spin = spin;
        });
        var north = TopLightParties.SplitByLpduInLine(shot.State.WithNumber);
        foreach (var role in PerRole.All)
            ExpectBearing(shot.At[role], north[role] ? 90f : 270f, 15f, $"{role}");
    }

    [TestCase(60f, 330f)]
    [TestCase(150f, 60f)]
    [TestCase(90f, 0f)]
    public void NorthGroupWaitsBesideTheFirstFlameThrowerOnTheNorthHalf(float firstFlameThrower, float northGroupBearing)
    {
        var shot = Take(BeforeTheFirstFlameThrowerResolves, 2, set: o =>
        {
            o.FirstFlameThrower = firstFlameThrower;
            o.Spin = PantokratorSpin.CounterClockwise;
        });
        var north = TopLightParties.SplitByLpduInLine(shot.State.WithNumber);
        foreach (var role in PerRole.All)
            ExpectBearing(shot.At[role], north[role] ? northGroupBearing : northGroupBearing + 180f, 15f, $"{role}");
    }

    [Test]
    public void FirstMissilesGoFarAheadOfTheirGroupsAtTheSet(
        [Values(PantokratorSpin.Clockwise, PantokratorSpin.CounterClockwise)] PantokratorSpin spin)
    {
        var shot = Take(FirstSet, 3, set: o =>
        {
            o.FirstFlameThrower = 30f;
            o.Spin = spin;
        });
        var north = TopLightParties.SplitByLpduInLine(shot.State.WithNumber);
        foreach (var holder in shot.State.WithNumber(1))
        {
            var mates = PerRole.All.Where(role => north[role] == north[holder] && role != holder).ToList();
            var group = BearingOf(mates.Aggregate(Vector2.Zero, (sum, role) => sum + shot.At[role]));
            var ahead = (int)spin * TopCompass.Turn(group, BearingOf(shot.At[holder]));
            Assert.That(ahead, Is.InRange(80f, 100f), $"{holder} ahead of its group");
            Assert.That(shot.At[holder].Length(), Is.InRange(10f, 14f), $"{holder} distance from Omega");
        }
    }

    [Test]
    public void WaveCannonsSpreadTanksNorthHealersWestAndEast()
    {
        var shot = Take(WaveCannonSpreads, 4);
        ExpectBearing(shot.At[MainTank], 0f, 10f, "MT");
        ExpectBearing(shot.At[OffTank], 0f, 10f, "OT");
        Assert.That(PerRole.All.Where(role => !role.IsTank()).Select(role => shot.At[role].Length()),
            Is.All.LessThan(shot.At[MainTank].Length() - 3f).And.All.LessThan(shot.At[OffTank].Length() - 3f));
        ExpectBearing(shot.At[RegenHealer], 270f, 10f, "H1");
        ExpectBearing(shot.At[MeleeDpsA], 230f, 10f, "M1");
        ExpectBearing(shot.At[PhysRangedDps], 197f, 10f, "R1");
        ExpectBearing(shot.At[CasterDps], 165f, 10f, "R2");
        ExpectBearing(shot.At[MeleeDpsB], 130f, 10f, "M2");
        ExpectBearing(shot.At[ShieldHealer], 90f, 10f, "H2");
    }

    private static void ConesNorthSouth(TopP1PantokratorStateOverrides o)
    {
        o.FirstFlameThrower = 0f;
        o.Spin = PantokratorSpin.Clockwise;
    }

    [Test]
    public void KrEarlierOfEachNumberStartsNorthAndGoesWestWhenTheConesPointNorth([Values(1, 2, 3)] int seed)
    {
        var early = Take(BeforeTheNumbers, seed, strat: Kr);
        foreach (var role in PerRole.All)
            ExpectBearing(early.At[role], TopKr.IsEarlyHalf(role) ? 0f : 180f, 20f, $"{role}");

        var shot = Take(BeforeTheFirstFlameThrowerResolves, seed, set: ConesNorthSouth, strat: Kr);
        var later = TopKr.SplitByInLine(shot.State.WithNumber);
        foreach (var role in PerRole.All.Where(role => shot.State.NumberOf(role) != 1))
            ExpectBearing(shot.At[role], later[role] ? 90f : 270f, 15f, $"{role}");
    }

    [Test]
    public void KrFirstMissilesWalkAheadOfTheirGroupInTheSpinDirection(
        [Values(PantokratorSpin.Clockwise, PantokratorSpin.CounterClockwise)] PantokratorSpin spin,
        [Values(15.9f, 19.8f)] float time)
    {
        var shot = Take(time, 3, set: o => { o.FirstFlameThrower = 30f; o.Spin = spin; }, strat: Kr);
        var lead = time < 16f ? 48f : 93f;
        var later = TopKr.SplitByInLine(shot.State.WithNumber);
        foreach (var holder in shot.State.WithNumber(1))
        {
            var mates = PerRole.All.Where(role => later[role] == later[holder] && role != holder).ToList();
            var group = BearingOf(mates.Aggregate(Vector2.Zero, (sum, role) => sum + shot.At[role]));
            Assert.That((int)spin * TopCompass.Turn(group, BearingOf(shot.At[holder])), Is.EqualTo(lead).Within(12f), $"{holder} ahead of its group");
        }
    }

    [Test]
    public void KrWaveCannonsSpreadRangedOutsideMeleeInTheMiddleHealersSouth()
    {
        var shot = Take(WaveCannonSpreads, 4, strat: Kr);
        ExpectBearing(shot.At[MainTank], 0f, 10f, "MT");
        ExpectBearing(shot.At[OffTank], 0f, 10f, "OT");
        ExpectBearing(shot.At[PhysRangedDps], 283f, 10f, "R1");
        ExpectBearing(shot.At[CasterDps], 77f, 10f, "R2");
        ExpectBearing(shot.At[MeleeDpsA], 241f, 10f, "M1");
        ExpectBearing(shot.At[MeleeDpsB], 113f, 10f, "M2");
        ExpectBearing(shot.At[RegenHealer], 204f, 10f, "H1");
        ExpectBearing(shot.At[ShieldHealer], 158f, 10f, "H2");
    }

    [Test]
    public void KrPlayerTakingTheOtherSideLeavesItsLineStackShort()
        => Negative<TopP1PantokratorScenario>(CasterDps, Kr)
            .Seed(1)
            .Overrides<TopP1PantokratorStateOverrides>(o =>
            {
                ConesNorthSouth(o);
                o.Number[CasterDps] = 2;
            })
            .At(22f, p => p.Member(CasterDps)!.SetPosition(TopP1PantokratorScenario.OmegaSpot * 2f - p.Member(CasterDps)!.Position))
            .TeleportAt(21.9f, to: Omega + TopCompass.Point(10f, 180f))
            .ShouldKillSomeone(ActionId.CondensedWaveCannonKyrios);
}
