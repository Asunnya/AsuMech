using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.Top.P6AlphaOmega;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AsuMech.Scenarios.Top.TopConstants;

namespace AsuMech.Tests;

// A peer's caster LB3 comes down where that player put it: in Alpha Omega the host drops the
// comets within its reach, and only those.
public class PeerLimitBreakAimTests
{
    private const double PressedAt = 183;

    [TestCase(0f, 6)]
    [TestCase(-19f, 1)]
    public void APeersCasterLimitBreakLandsWhereItWasPlaced(float x, int fallen)
    {
        var comets = 0;
        var dead = 0;
        var run = MultiplayerRun.Play(typeof(TopP6AlphaOmegaScenario), 0, 1, new PlayerSeat(PartyRole.MeleeDpsA),
            [new PlayerSeat(PartyRole.CasterDps, BotControlled: false)], immortal: true,
            inputs:
            [
                (PressedAt, 1, client => Press(client, new Vector3(x, 0f, 0f))),
                (PressedAt + 8, 0, client =>
                {
                    var adds = client.Game.World.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId == BNpcBaseId.CosmoComet).ToList();
                    comets = adds.Count;
                    dead = adds.Count(a => a.Health == 0);
                }),
            ]);
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.InputsLeft, Is.Zero);
        Assert.That(comets, Is.EqualTo(6));
        Assert.That(dead, Is.EqualTo(fallen));
    }

    private static void Press(TestClient client, Vector3 at)
    {
        var world = client.Game.World;
        var caster = world.Party.Player!;
        var limitBreak = LimitBreakHandler.ActionId(caster.ClassJob, 3);
        client.Fake.PlayerInput.LastLimitBreakAim = (0xE0000000, world.Coordinates.ToGlobal(at));
        client.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, limitBreak, (ulong)caster.GameObjectId));
    }
}
