using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M12s.IdyllicDream;
using static AsuMech.Scenarios.M12s.M12sConstants;
using Scenario = AsuMech.Scenarios.M12s.IdyllicDream.M12sIdyllicDreamScenario;

namespace AsuMech.Tests;

public class M12sIdyllicDreamMeteorTests
{
    // Each soaker leaves with the mark of the meteor that hung over them.
    [Test]
    public void EveryTowerHangsUnderAMeteorOfItsKindFromDownfallUntilItIsSoaked([Values(1, 2, 3, 4)] int seed)
    {
        List<(uint Kind, Vector3 At, uint Layout)> over = [];
        Dictionary<PartyRole, Vector3> soaking = [];
        Dictionary<PartyRole, uint> expected = [];
        var before = -1;
        var after = -1;
        var run = ScenarioRun.Execute(typeof(Scenario), 0, seed, new ScenarioRunOptions
        {
            Probe = p =>
            {
                List<SimEventObject> Meteors() => p.World.Children.OfType<SimEventObject>()
                    .Where(o => o.EObjRowId is >= EObjId.WindMeteor and <= EObjId.FireMeteor).ToList();
                if (p.Crossed(Scenario.DownfallCastAt - 1f)) before = Meteors().Count;
                if (p.Crossed(Scenario.TowersResolveAt - 0.1f))
                {
                    over = Meteors().Select(m => (m.EObjRowId, m.Position, m.SpawnConfig.LayoutId)).ToList();
                    soaking = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
                }
                if (p.Crossed(Scenario.TowerStatusesAt + 0.1f))
                    expected = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.HasStatus(StatusId.HotBlooded) ? EObjId.FireMeteor
                        : p.Member(r)!.HasStatus(StatusId.NearbyPortent) ? EObjId.DoomMeteor
                        : p.Member(r)!.HasStatus(StatusId.FarawayPortent) ? EObjId.WindMeteor : EObjId.EarthMeteor);
                if (p.Crossed(Scenario.MeteorsGoneAt + 1f)) after = Meteors().Count;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That((before, after), Is.EqualTo((0, 0)));
            Assert.That(over.Select(m => m.Layout).Distinct().Count(), Is.EqualTo(8));
            foreach (var role in PerRole.All)
                Assert.That(over.MinBy(m => Vector3.Distance(m.At, soaking[role])).Kind, Is.EqualTo(expected[role]), $"{role}");
        });
    }
}
