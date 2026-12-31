using System.Numerics;
using System.Reflection;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Motion;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

// Every forced move there is, on the kinds of character it can land on, has to move them: each
// motion picks its own delivery, and a kind one of them doesn't handle does nothing without a word.
public class ForcedMoveKindsTests
{
    private const PartyRole Player = PartyRole.MainTank;
    private const PartyRole Bot = PartyRole.OffTank;
    private const float At = 26.98f;
    private const float Settled = 29.98f;
    private const float Distance = 10f;
    private const float Tolerance = 1f;
    // Direction 6: the one kind of row the server sends as a push.
    private const uint ServerPushRow = 94;
    private const float MidMove = 0.4f;
    // The rest of a push or a carry; a move the client is left with goes on past it.
    private const float RunsOut = 2f;
    private const uint AnyHit = 32373;

    private sealed record Kind(Type Move, Action<SimCharacter, Vector3, SimCharacter> Order);

    private static readonly Kind[] Kinds =
    [
        new(typeof(ForcedMove.Knockback), (who, to, _) => who.Knockback(who.Position - Vector3.Normalize(to - who.Position), ServerPushRow)),
        new(typeof(ForcedMove.Push), (who, to, _) => who.Push(MathF.Atan2(to.X - who.Position.X, to.Z - who.Position.Z), Distance, 1f)),
        new(typeof(ForcedMove.PushAway), (who, to, _) => who.Push(who.Position - Vector3.Normalize(to - who.Position), Distance, 1f)),
        new(typeof(ForcedMove.Carry), (who, to, _) => who.CarryTo(to)),
        new(typeof(ForcedMove.IceSlide), (who, to, _) =>
        {
            who.AddStatusParam(StatusId.ThinIce, (int)(Distance * 10), 3f);
            who.IceSlideTo(to, 1.6f);
        }),
        new(typeof(ForcedMove.Teleport), (who, to, _) => who.TeleportTo(new Placement(to, 0f))),
        new(typeof(ForcedMove.March), (who, to, _) => who.MarchTo(to, 6f)),
        new(typeof(ForcedMove.Follow), (who, to, target) => who.ForceFollow(target)),
    ];

    [Test]
    public void EveryKindOfForcedMoveIsCovered()
    {
        var all = typeof(ForcedMove).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Where(t => t.IsSubclassOf(typeof(ForcedMove)));
        Assert.That(Kinds.Select(k => k.Move), Is.EquivalentTo(all));
    }

    private static IEnumerable<TestCaseData> Cases()
        => from kind in Kinds
           from seat in new[] { Player, Bot }
           select new TestCaseData(kind, seat).SetArgDisplayNames(kind.Move.Name, seat == Player ? "the debug-driven player" : "a bot");

    [TestCaseSource(nameof(Cases))]
    public void AForcedMoveReachesItsCharacter(object kind, PartyRole seat) => Reaches((Kind)kind, seat, following: false);

    private static readonly Type[] Holding = [typeof(ForcedMove.Push), typeof(ForcedMove.PushAway), typeof(ForcedMove.Carry), typeof(ForcedMove.IceSlide), typeof(ForcedMove.March)];

    // Confusion's chase is released a tick after an arrow takes its walker, which must not cut the ride.
    [TestCaseSource(nameof(HoldingCases))]
    public void AForcedMoveTakesOverFromAForcedFollow(object kind) => Reaches((Kind)kind, Player, following: true);

    private static IEnumerable<TestCaseData> HoldingCases()
        => Kinds.Where(k => Holding.Contains(k.Move)).Select(k => new TestCaseData(k).SetArgDisplayNames(k.Move.Name));

    private static void Reaches(Kind kind, PartyRole seat, bool following)
    {
        var order = kind.Order;
        Vector3 start = default, to = default, end = default;
        ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), 0, 1, new ScenarioRunOptions
        {
            Overrides = o => ((FruP2UsurperOfFrostStateOverrides)o).Practice = P2Practice.DiamondDust,
            PlayerRole = Player,
            StopAt = Settled + 0.5f,
            WriteArtifactsOnFailure = false,
            Probe = probe =>
            {
                var who = probe.Member(seat)!;
                if (following && probe.Crossed(At - 0.2f)) who.ForceFollow(probe.Member(Bot)!);
                if (following && probe.Crossed(At + 0.05f)) who.ForceFollow(null);
                if (probe.Crossed(At))
                {
                    start = who.Position;
                    to = start + Vector3.Normalize(new Vector3(-start.X, 0, -start.Z)) * Distance;
                    order(who, to, probe.Member(seat == Player ? Bot : Player)!);
                }
                if (probe.Crossed(Settled)) end = who.Position;
            },
        });
        Assert.That(Vector3.Distance(start, end), Is.GreaterThan(Tolerance), "it never moved");
        if (kind.Move != typeof(ForcedMove.Follow) && kind.Move != typeof(ForcedMove.Knockback))
            Assert.That(Vector3.Distance(end, to), Is.LessThan(Tolerance), $"from {start} to {end}, not {to}");
    }

    private static IEnumerable<TestCaseData> WaysOut()
        => from kind in Kinds
           from dead in new[] { false, true }
           select new TestCaseData(kind, dead).SetArgDisplayNames(kind.Move.Name, dead ? "dead" : "alive");

    // The real inn is on the other side, where the sim no longer has a hold on the player.
    [TestCaseSource(nameof(WaysOut))]
    public void AForcedMoveDoesNotFollowThePlayerToTheInn(object kind, bool dead)
    {
        var fake = FakeGame.Install();
        DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => 0f));
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        using var game = new Game();
        DalamudServices.Install(nameof(Plugin.Game), game);
        IScenario scenario = game.Catalog.Scenarios.OfType<FruP2UsurperOfFrostScenario>().Single();
        game.ZoneIn(scenario.Phase.Zone, SessionMode.Local);
        game.PrepareRun(new RunScenarioParams(scenario, new LocalPartyProvider { RoleOverride = Player }, 0, 0, 1));
        Frames(ScenarioRun.FrameSeconds);

        var who = game.World.Party.Get(Player)!;
        var start = who.Position;
        ((Kind)kind).Order(who, start + new Vector3(0f, 0f, -Distance), game.World.Party.Get(Bot)!);
        Frames(MidMove);
        if (dead)
        {
            who.Die(AnyHit);
            Frames(ScenarioRun.FrameSeconds);
        }

        game.Leave();
        Frames(RunsOut);
        var stood = fake.BattleCharas.Player.Position;
        Frames(1f);
        Assert.That(fake.Zone.IsActive, Is.False, "still in the sim's zone");
        Assert.That(fake.BattleCharas.Player.Position, Is.EqualTo(stood), "still moving in the inn");

        void Frames(float seconds)
        {
            for (var t = 0f; t < seconds; t += ScenarioRun.FrameSeconds) fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
        }
    }
}
