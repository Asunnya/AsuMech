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
}
