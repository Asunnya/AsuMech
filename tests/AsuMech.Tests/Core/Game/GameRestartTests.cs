using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Scenarios.Dsr.P6DoubleDragons;

namespace AsuMech.Tests.Core.Game;

public class GameRestartTests
{
    [TestCase(30f, true)]
    [TestCase(5f, false)]
    public void StartingAgainFromInsideTheDeathWallPutsThePlayerBackInTheArena(float x, bool moved)
    {
        Vector3? after = null;
        var restarted = false;
        ScenarioRun.Execute(typeof(DsrP6DoubleDragonsScenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = 3f,
            Probe = p =>
            {
                if (restarted) after ??= p.World.Coordinates.ToLocal(Natives.BattleCharas.LocalPlayer.Position);
                if (restarted || !p.Crossed(2f)) return;
                restarted = true;
                Natives.BattleCharas.LocalPlayer.SetPos(p.World.Coordinates.ToGlobal(new Vector3(x, 0f, 0f)), 0f);
                p.Game.StartScenario(new RunScenarioParams(p.Game.ActiveScenario!, new LocalPartyProvider(), 0, 0, 1));
            },
        });
        Assert.That(after, Is.Not.Null);
        Assert.That(MathF.Abs(after!.Value.X - x) > 0.5f, Is.EqualTo(moved), $"at {after}");
    }
}
