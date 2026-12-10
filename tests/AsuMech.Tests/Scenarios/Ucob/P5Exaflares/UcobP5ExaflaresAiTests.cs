using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Ucob.P5Exaflares;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Ucob.UcobConstants;

namespace AsuMech.Tests;

// Before the first arrow the tanks stand on Bahamut's hitbox north, facing him, and the party south.
public class UcobP5ExaflaresAiTests
{
    private const float BeforeTheFirstArrow = UcobP5ExaflaresState.FirstTelegraphAt - 0.05f;

    [Test]
    public void TanksStartNorthAndThePartySouthOfBahamut()
    {
        Dictionary<PartyRole, Vector3>? spots = null;
        float? bossFacing = null;
        var run = ScenarioRun.Execute(typeof(UcobP5ExaflaresScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            StopAt = BeforeTheFirstArrow + 0.05f,
            Probe = p =>
            {
                if (!p.Crossed(BeforeTheFirstArrow)) return;
                spots = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
                bossFacing = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.BahamutPrime).Rotation;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(spots, Is.Not.Null);
        Assert.Multiple(() =>
        {
            foreach (var (role, at) in spots!)
            {
                var reach = MathF.Sqrt(at.X * at.X + at.Z * at.Z);
                Assert.That(reach, Is.InRange(3f, 6f), $"{role} at {at}");
                if (role is MainTank or OffTank) Assert.That(at.Z, Is.LessThan(-3f), $"{role} north");
                else Assert.That(at.Z, Is.GreaterThan(3f), $"{role} south");
            }
            Assert.That(MathF.Abs(MathF.Abs(bossFacing!.Value) - MathF.PI), Is.LessThan(0.2f), "Bahamut faces north");
        });
    }
}
