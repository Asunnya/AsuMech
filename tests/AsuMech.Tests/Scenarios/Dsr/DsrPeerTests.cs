using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr.P1Knights;
using AsuMech.Scenarios.Dsr.P2Thordan;
using AsuMech.Scenarios.Dsr.P4Rewind;
using AsuMech.Scenarios.Dsr.P6DoubleDragons;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;

namespace AsuMech.Tests;

// What DSR adds to the suites every multiplayer scenario gets: the settings that change a bot
// peer's run, and a player's own interrupt.
public class DsrPeerTests
{
    private static readonly PlayerSeat Host = new(MeleeDpsA);

    private static readonly Action<DsrP2ThordanStateOverrides>[] ThordanSettings =
        [o => o.Practice = DsrP2Practice.Meteors, o => o.MainTankKnight = KnightSide.Left, o => o.MainTankKnight = KnightSide.Right];

    [Test]
    public void BotPeersPlayTheMeteorsDrillAndEitherKnight([Range(0, 2)] int setting, [Range(0, 3)] int strat)
    {
        var peers = Enum.GetValues<PartyRole>().Where(r => r != Host.Role).Select(r => new PlayerSeat(r)).ToList();
        var run = MultiplayerRun.Play(typeof(DsrP2ThordanScenario), strat, 1, Host, peers,
            configure: client => { if (client.Name == "Host") client.Do(() => ThordanSettings[setting](Thordan(client).SettingsOverrides as DsrP2ThordanStateOverrides ?? throw new InvalidOperationException())); });
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(run.HostOutcome, Is.EqualTo(AsuMech.Core.Game.SessionStatus.Succeeded));
    }

    // The peers never touch the settings; the host's choice reaches them with the rolls.
    [Test]
    public void BotPeersFollowTheHostsAkhMornRouteAndSecondWyrmsbreath([Values(1, 2, 3)] int seed)
    {
        var peers = Enum.GetValues<PartyRole>().Where(r => r != Host.Role).Select(r => new PlayerSeat(r)).ToList();
        Play<DsrP6DoubleDragonsScenario>(o => o.AkhMornRoute = KrAkhMornRoute.Cross);
        Play<DsrP6CauterizeScenario>(o => o.SecondWyrmsbreathSpots = KrSecondWyrmsbreath.SouthThreeAndThree);

        void Play<TScenario>(Action<DsrP6DoubleDragonsStateOverrides> choose) where TScenario : IScenario, new()
        {
            var run = MultiplayerRun.Play(typeof(TScenario), DsrKr.Index<TScenario>(), seed, Host, peers, configure: client =>
            {
                if (client.Name == "Host")
                    client.Do(() => choose((DsrP6DoubleDragonsStateOverrides)client.Game.Catalog.Scenarios.Single(s => s is TScenario).SettingsOverrides!));
            });
            Assert.That(run.Failure, Is.Null, typeof(TScenario).Name);
            Assert.That(run.Deaths, Is.Empty, typeof(TScenario).Name);
            Assert.That(run.HostOutcome, Is.EqualTo(AsuMech.Core.Game.SessionStatus.Succeeded), typeof(TScenario).Name);
        }
    }

    private static IEnumerable<TestCaseData> DsrScenarios()
        => from scenario in ScenarioCatalog.Create().Scenarios
           where scenario.GetType().Namespace!.StartsWith("AsuMech.Scenarios.Dsr.", StringComparison.Ordinal)
           select new TestCaseData(scenario.GetType()).SetArgDisplayNames(scenario.GetType().Name);

    // Without its template a knight stands T-posed on that client.
    [TestCaseSource(nameof(DsrScenarios))]
    public void APeerBuildsEveryKnightFromTheSameTemplateAsTheHost(Type scenarioType)
    {
        var run = MultiplayerRun.Play(scenarioType, 0, 1, Host, [new PlayerSeat(CasterDps)], immortal: true);
        Assert.That(run.Failure, Is.Null);
        var host = Templates(run.Host);
        Assert.That(host.Count(t => t.EndsWith(':')), Is.LessThan(host.Count), "some of them need one");
        Assert.That(Templates(run.Peers[0]), Is.EqualTo(host));
    }

    private static List<string> Templates(TestClient client)
        => client.Fake.BattleCharas.SpawnTemplates.Select(s => $"{s.BNpcBaseId}:{(s.Template is { } bytes ? Convert.ToHexString(bytes) : "")}").Order(StringComparer.Ordinal).ToList();

    private static IScenario Thordan(TestClient client) => client.Game.Catalog.Scenarios.Single(s => s is DsrP2ThordanScenario);

    // The second Holiest Hallowing is the physical ranged's, the third the main tank's again.
    [TestCase(true)]
    [TestCase(false)]
    public void APlayersInterruptStopsHoliestHallowing(bool presses)
    {
        const double SecondCast = 86.22;
        var stopped = false;
        var run = MultiplayerRun.Play(typeof(DsrP1KnightsScenario), 0, 1, Host, [new PlayerSeat(PhysRangedDps, BotControlled: false)], immortal: true,
            inputs: presses
                ? [(SecondCast + 1.5, 1, Press), (SecondCast + 3.0, 0, client => stopped = !Adelphel(client).IsCasting)]
                : [(SecondCast + 3.0, 0, client => stopped = !Adelphel(client).IsCasting)]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.InputsLeft, Is.Zero);
        Assert.That(stopped, Is.EqualTo(presses));
    }

    // The peer's limit break saves Haurchefant on the host's copy; without it he is lost.
    [TestCase(MainTank, true)]
    [TestCase(OffTank, true)]
    [TestCase(MainTank, false)]
    public void APeerTanksLimitBreakSavesHaurchefant(PartyRole tank, bool presses)
        => Assert.That(HaurchefantLives(tank, presses ? [(11.6, 1, PressLimitBreak)] : []), Is.EqualTo(presses));

    // A peer healer's own heals reach him on the host's copy.
    [TestCase(true)]
    [TestCase(false)]
    public void APeerHealersHealsKeepHaurchefantUp(bool heals)
    {
        double[] at = heals ? [23.4, 29.0, 35.2, 40.6] : [];
        Assert.That(HaurchefantLives(RegenHealer, at.Select(t => (t, 1, (Action<TestClient>)HealHaurchefant))), Is.EqualTo(heals));
    }

    private static bool HaurchefantLives(PartyRole peer, IEnumerable<(double At, int Client, Action<TestClient> Input)> inputs)
    {
        var lives = false;
        var run = MultiplayerRun.Play(typeof(DsrP4RewindScenario), 0, 1, Host, [new PlayerSeat(peer, BotControlled: false)], immortal: true,
            inputs: inputs.Append((DsrP4RewindScenario.SpearBreaks + 0.5, 0, host => lives = Haurchefant(host) is { HpFraction: > 0f })));
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.InputsLeft, lives ? Is.Zero : Is.LessThanOrEqualTo(1));
        return lives;
    }

    private static SimEnemy? Haurchefant(TestClient client)
        => client.Game.World.Children.OfType<SimEnemy>().SingleOrDefault(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.Haurchefant);

    private static void PressLimitBreak(TestClient client)
    {
        var tank = client.Game.World.Party.Player!;
        var limitBreak = LimitBreakHandler.ActionId(tank.ClassJob, 3);
        client.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, limitBreak, tank.GameObjectId));
        JobActions.ApplyEffects(tank, limitBreak, (ulong)tank.GameObjectId, Random.Shared);
        LimitBreakHandler.Resolve(client.Game.World.Party, tank, limitBreak);
    }

    private static void HealHaurchefant(TestClient client)
        => client.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, 135,
            Haurchefant(client)!.GameObjectId));

    private static SimEnemy Adelphel(TestClient client) => client.Game.World.Children.OfType<SimEnemy>().Single(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.Adelphel);

    private static void Press(TestClient client)
        => client.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, ActionId.HeadGraze, Adelphel(client).GameObjectId));
}
