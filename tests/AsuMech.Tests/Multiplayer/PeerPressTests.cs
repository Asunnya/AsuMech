using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AsuMech.Tests;

// What a peer's press does that only the host's copy can resolve (a provoke, an enemy's first hit, a
// cleanse) reaches it from the press itself, a player's or its debug bot's.
public class PeerPressTests
{
    private static readonly PlayerSeat Host = new(PartyRole.MeleeDpsA);
    private const ushort Poison = 18;
    private const uint Stone = 119;

    [Test]
    public void APlayersPressResolvesOnTheHostByTheJobThatPressedIt()
    {
        var seen = new Seen();
        bool? cleansed = null, cleansedByATank = null;
        var run = MultiplayerRun.Play(typeof(TeaP3AlexanderPrimeScenario), 0, 1, Host,
            [new PlayerSeat(PartyRole.OffTank, BotControlled: false), new PlayerSeat(PartyRole.RegenHealer, BotControlled: false)],
            immortal: true,
            inputs:
            [
                (1.0, 0, seen.Watch),
                (5.0, 0, client => Poisoned(client).AddStatus(Poison, 60f)),
                (6.0, 1, client => Press(client, Enmity.ProvokeActionId, AnEnemy(client))),
                (7.0, 2, client => Press(client, Enmity.ProvokeActionId, AnEnemy(client))),
                (8.0, 2, client => Press(client, Stone, AnEnemy(client))),
                (9.0, 2, client => Press(client, Esuna.ActionId, Poisoned(client))),
                (12.0, 0, client => cleansed = Poisoned(client).FindStatus(Poison) is null),
                (13.0, 0, client => Poisoned(client).AddStatus(Poison, 60f)),
                (14.0, 1, client => Press(client, Esuna.ActionId, Poisoned(client))),
                (17.0, 0, client => cleansedByATank = Poisoned(client).FindStatus(Poison) is null),
            ]);
        Assert.That(run.Failure, Is.Null);
        Assert.Multiple(() =>
        {
            Assert.That(run.InputsLeft, Is.Zero);
            Assert.That(seen.Provokers, Does.Contain(PartyRole.OffTank));
            Assert.That(seen.Provokers, Does.Not.Contain(PartyRole.RegenHealer), "a healer has no Provoke");
            Assert.That(seen.Attackers, Does.Contain(PartyRole.RegenHealer));
            Assert.That(cleansed, Is.True);
            Assert.That(cleansedByATank, Is.False, "a tank has no cleanse");
        });
    }

    [Test]
    public void ADebugBotsPressResolvesOnTheHost()
    {
        var seen = new Seen();
        bool? cleansed = null;
        var run = MultiplayerRun.Play(typeof(TeaP3AlexanderPrimeScenario), 0, 1, Host,
            [new PlayerSeat(PartyRole.OffTank), new PlayerSeat(PartyRole.RegenHealer)],
            immortal: true,
            inputs:
            [
                (1.0, 0, seen.Watch),
                (5.0, 0, client => Poisoned(client).AddStatus(Poison, 60f)),
                (8.0, 2, client => BotPress(client, Stone, AnEnemy(client))),
                (9.0, 2, client => BotPress(client, Esuna.ActionId, Poisoned(client))),
                (12.0, 0, client => cleansed = Poisoned(client).FindStatus(Poison) is null),
            ]);
        Assert.That(run.Failure, Is.Null);
        Assert.Multiple(() =>
        {
            Assert.That(run.InputsLeft, Is.Zero);
            Assert.That(seen.Provokers, Does.Contain(PartyRole.OffTank), "the strat's opening provoke");
            Assert.That(seen.Attackers, Does.Contain(PartyRole.RegenHealer));
            Assert.That(cleansed, Is.True);
        });
    }

    // A re-press refreshes the status on the peer's client without a new gain, and the host's copy
    // still has to run to the refreshed end.
    [Test]
    public void ARefreshedStatusReachesTheHost()
    {
        bool? stillSprinting = null;
        var run = MultiplayerRun.Play(typeof(TeaP3AlexanderPrimeScenario), 0, 1, Host,
            [new PlayerSeat(PartyRole.OffTank, BotControlled: false)],
            immortal: true,
            inputs:
            [
                (5.0, 1, client => SprintHandler.Apply(client.Game.World.Party.Player!, 10f)),
                (10.0, 1, client => SprintHandler.Apply(client.Game.World.Party.Player!, 10f)),
                (17.0, 0, client => stillSprinting = client.Game.World.Party.Get(PartyRole.OffTank)!.FindStatus(SprintHandler.SprintStatusId) is not null),
            ]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(stillSprinting, Is.True);
    }

    private sealed class Seen
    {
        public List<PartyRole> Provokers { get; } = [];
        public List<PartyRole> Attackers { get; } = [];

        public void Watch(TestClient host)
        {
            foreach (var enemy in host.Game.World.Children.OfType<SimEnemy>())
            {
                enemy.Provoked += by => Provokers.Add(((ISimPartyMember)by).Role);
                enemy.Attacked += by => Attackers.Add(((ISimPartyMember)by).Role);
            }
        }
    }

    private static SimCharacter Poisoned(TestClient client) => client.Game.World.Party.Get(PartyRole.MainTank)!;

    private static SimEnemy AnEnemy(TestClient client) => client.Game.World.Children.OfType<SimEnemy>().First(e => e.IsActive);

    // What the player's client does for a press: tells the party, then runs the action's JobActions effects.
    private static void Press(TestClient client, uint actionId, SimCharacter target)
    {
        var player = client.Game.World.Party.Player!;
        var targetId = (ulong)target.GameObjectId;
        client.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, actionId, targetId));
        JobActions.ApplyEffects(player, actionId, targetId, Random.Shared);
    }

    private static void BotPress(TestClient client, uint actionId, SimCharacter target)
        => Assert.That(((ISimPartyMember)client.Game.World.Party.Player!).UseAction(actionId, target), Is.True);
}
