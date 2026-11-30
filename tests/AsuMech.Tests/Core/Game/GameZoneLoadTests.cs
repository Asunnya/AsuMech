using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Uwu.P1Garuda;

namespace AsuMech.Tests.Core.Game;

public class GameZoneLoadTests
{
    private const float FrameSeconds = 1f / 60f;

    [Test]
    public void AZoneInResolvesAndARunStartsOnlyOnceTheZoneHasLoaded()
    {
        using var setup = new Setup();
        var resolved = new List<string?>();
        setup.Fake.Zone.Loaded = false;
        setup.Game.ZoneIn(setup.Scenario.Phase.Zone, SessionMode.Local, resolved.Add);
        setup.Frames(60);
        Assert.That(resolved, Is.Empty, "still loading");

        string? startRefusal = "not resolved";
        setup.Game.StartScenario(setup.Start, r => startRefusal = r);
        setup.Frames(1);
        Assert.That(startRefusal, Does.Contain("still loading"));
        Assert.That(setup.Game.Status, Is.LessThan(SessionStatus.Running));

        setup.Fake.Zone.Loaded = true;
        setup.Frames(1);
        Assert.That(resolved, Is.EqualTo(new string?[] { null }));

        setup.Game.StartScenario(setup.Start, r => startRefusal = r);
        setup.Frames(1);
        Assert.That(startRefusal, Is.Null);
        Assert.That(setup.Game.Status, Is.GreaterThanOrEqualTo(SessionStatus.Running));
    }

    [Test]
    public void AZoneThatNeverLoadsIsLeftAndTheZoneInRefused()
    {
        using var setup = new Setup();
        var resolved = new List<string?>();
        setup.Fake.Zone.Loaded = false;
        setup.Game.ZoneIn(setup.Scenario.Phase.Zone, SessionMode.Local, resolved.Add);
        setup.Frames((int)(14f / FrameSeconds));
        Assert.That(resolved, Is.Empty);
        Assert.That(setup.Game.Zone, Is.Not.Null);

        setup.Frames((int)(2f / FrameSeconds));
        Assert.That(resolved, Has.Count.EqualTo(1));
        Assert.That(resolved[0], Is.Not.Null);
        Assert.That(setup.Game.Zone, Is.Null);
        Assert.That(setup.Fake.Zone.IsActive, Is.False);
    }

    private sealed class Setup : IDisposable
    {
        public FakeGame Fake { get; } = FakeGame.Install();
        public AsuMech.Core.Game.Game Game { get; }
        public UwuP1GarudaScenario Scenario { get; }
        public RunScenarioParams Start { get; }

        public Setup()
        {
            DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => 0f));
            DalamudServices.Install(nameof(Plugin.Config), new Configuration());
            Game = new AsuMech.Core.Game.Game();
            DalamudServices.Install(nameof(Plugin.Game), Game);
            Scenario = Game.Catalog.Scenarios.OfType<UwuP1GarudaScenario>().Single();
            Start = new RunScenarioParams(Scenario, new LocalPartyProvider(), null, 0, 1);
        }

        public void Frames(int count)
        {
            for (var i = 0; i < count; i++) Fake.Frame(FrameSeconds, Game.Tick);
        }

        public void Dispose() => Game.Dispose();
    }
}
