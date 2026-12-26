using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios.Ucob;
using AsuMech.Scenarios.Ucob.P3Quickmarch;
using AsuMech.Scenarios.Ucob.P3Tenstrike;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Ucob.UcobConstants;

namespace AsuMech.Tests;

// The regen healer baits an Earth Shaker in both trios: always in Quickmarch, in the first set here.
public class UcobEarthShakerPuddlesTests
{
    private const float LongestWaitForATick = 3f;

    private static readonly TestCaseData[] Trios =
    [
        new(typeof(UcobP3QuickmarchScenario), UcobP3QuickmarchScenario.EarthShakers, 3),
        new(typeof(UcobP3TenstrikeScenario), UcobP3TenstrikeScenario.EarthShakers[0], 8),
    ];

    [TestCaseSource(nameof(Trios))]
    public void EveryBaiterLeavesAPuddle(Type trio, float cones, int puddles)
    {
        var run = ScenarioRun.Execute(trio, 0, 1, new ScenarioRunOptions());
        Assert.That(run.Passed, run.ToString);
        Assert.That(((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows.Count(r => r["kind"] == "eobj_spawn" && r["id"] == EObjId.EarthShakerPuddle.ToString()),
            Is.EqualTo(puddles));
    }

    [TestCaseSource(nameof(Trios))]
    public void SteppingOutBeforeItHurtsIsHarmless(Type trio, float cones, int puddles)
    {
        var hurts = Hurts(cones);
        for (var seed = 0; seed < 6; seed++)
        {
            var sludged = false;
            var run = Play(trio, seed, [new Takeover(cones - 0.1f, null), new Takeover(hurts - 0.1f, SafeSpot(trio))],
                p => sludged |= p.Member(RegenHealer)?.HasStatus(StatusId.Sludge) == true);
            Assert.That(run.Deaths.Where(d => d.Role == RegenHealer), Is.Empty, run.ToString());
            Assert.That(sludged, Is.False);
        }
    }

    [TestCaseSource(nameof(Trios))]
    public void StayingGetsSludgeAndHeavyAndTheNextTickKills(Type trio, float cones, int puddles)
    {
        var deaths = new List<float>();
        for (var seed = 0; seed < 8; seed++)
        {
            var statuses = false;
            var run = Play(trio, seed, [new Takeover(cones - 0.1f, null)],
                p => statuses |= p.Member(RegenHealer) is { } m && m.HasStatus(StatusId.Sludge) && m.HasStatus(StatusId.Heavy));
            var death = run.Deaths.First(d => d.Role == RegenHealer);
            Assert.That(death.ActionId, Is.EqualTo(ActionId.EarthShaker), run.ToString());
            Assert.That(death.Time, Is.InRange(Hurts(cones) - 0.02f, Hurts(cones) + LongestWaitForATick + 0.05f));
            if (death.Time > Hurts(cones) + 0.1f) Assert.That(statuses, Is.True);
            deaths.Add(death.Time);
        }
        Assert.That(deaths.Max() - deaths.Min(), Is.GreaterThan(0.5f), "the tick comes at its own time");
    }

    [TestCaseSource(nameof(Trios))]
    public void SteppingOutBeforeTheTickTakesBothStatusesAway(Type trio, float cones, int puddles)
    {
        var survived = 0;
        for (var seed = 0; seed < 8; seed++)
        {
            bool? before = null, after = null;
            var run = Play(trio, seed, [new Takeover(cones - 0.1f, null), new Takeover(Hurts(cones) + 0.3f, SafeSpot(trio))], p =>
            {
                var member = p.Member(RegenHealer);
                if (p.Crossed(Hurts(cones) + 0.2f)) before = member?.HasStatus(StatusId.Heavy);
                if (p.Crossed(Hurts(cones) + 0.5f)) after = member?.HasStatus(StatusId.Heavy) == true || member?.HasStatus(StatusId.Sludge) == true;
            });
            if (run.Deaths.Any(d => d.Role == RegenHealer)) continue;
            survived++;
            Assert.That((before, after), Is.EqualTo(((bool?)true, (bool?)false)));
        }
        Assert.That(survived, Is.GreaterThan(3));
    }

    private static float Hurts(float cones) => cones + UcobEarthShakerPuddles.Appears + UcobEarthShakerPuddles.HarmlessFor;

    // Quickmarch's dragons dive from the north here.
    private static Vector2 SafeSpot(Type trio) => trio == typeof(UcobP3QuickmarchScenario) ? new(-13f, -1f) : new(0f, -8f);

    private static ScenarioRun Play(Type trio, int seed, Takeover[] takeovers, Action<ScenarioProbe> probe)
        => ScenarioRun.Execute(trio, 0, seed, new ScenarioRunOptions
        {
            PlayerRole = RegenHealer,
            WriteArtifactsOnFailure = false,
            Takeovers = takeovers,
            Probe = probe,
            Overrides = o =>
            {
                if (o is UcobP3QuickmarchStateOverrides quickmarch) quickmarch.DiveFrom = AsuMech.Scenarios.Direction.N;
                if (o is UcobP3TenstrikeStateOverrides tenstrike) tenstrike.FirstEarthShakers = [MainTank, OffTank, RegenHealer, ShieldHealer];
            },
        });
}
