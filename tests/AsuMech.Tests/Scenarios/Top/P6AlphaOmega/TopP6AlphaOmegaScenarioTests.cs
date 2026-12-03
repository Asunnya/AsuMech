using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Top.P6AlphaOmega;
using static AsuMech.Scenarios.Top.TopConstants;

namespace AsuMech.Tests;

public class TopP6AlphaOmegaScenarioTests
{
    // Alpha Omega turns targetable a frame or two after it spawns, before the engine has built it.
    [Test]
    public void AlphaOmegaIsTargetableOnceTheEngineHasBuiltIt()
    {
        byte? targetable = null;
        var run = ScenarioRun.Execute(typeof(TopP6AlphaOmegaScenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PacketSpawnFrames = (3, 5),
            StopAt = 2f,
            Probe = p =>
            {
                if (!p.Crossed(1f)) return;
                targetable = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.AlphaOmega).Proxy?.TargetableStatus;
            },
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(targetable, Is.Not.Null.And.Not.EqualTo((byte)0));
    }

    // Every Cosmo Arrow hit plays on a helper that has rested since its last cast or hit, as the
    // fight's own helpers do, so none is moved while its last effect may still be showing.
    [Test]
    public void CosmoArrowHitsPlayOnRestedHelpers()
    {
        var restless = new List<string>();
        var hits = 0;
        var run = ScenarioRun.Execute(typeof(TopP6AlphaOmegaScenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PacketSpawnFrames = (3, 5),
            Finished = fake =>
            {
                var free = new Dictionary<string, float>();
                foreach (var row in fake.Timeline.Rows.Where(r => r["kind"] is "cast" or "ability" && r["actor_name"] == "Alpha Omega"))
                {
                    var t = float.Parse(row["t"], System.Globalization.CultureInfo.InvariantCulture);
                    if (row["kind"] == "ability" && row["id"] == ActionId.CosmoArrowDamage.ToString()) hits++;
                    if (row["kind"] == "ability" && row["id"] == ActionId.CosmoArrowDamage.ToString()
                        && free.TryGetValue(row["actor"], out var since) && t - since < 4f)
                        restless.Add($"{row["actor"]} at {t:F2}, {t - since:F2} s after its last");
                    var castSeconds = row["kind"] == "cast" ? float.Parse(row["detail"].Split(' ')[0]["cast=".Length..^1], System.Globalization.CultureInfo.InvariantCulture) : 0f;
                    free[row["actor"]] = MathF.Max(free.GetValueOrDefault(row["actor"]), t + castSeconds);
                }
            },
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(hits, Is.EqualTo(72));
        Assert.That(restless, Is.Empty);
    }
}
