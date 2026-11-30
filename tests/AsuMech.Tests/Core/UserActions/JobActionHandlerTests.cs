using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// With the module off, the player's presses resolve only where they change how a mechanic plays.
public class JobActionHandlerTests
{
    private const uint Rampart = 7531;
    private const ushort RampartStatus = 1191;

    [Test]
    public void ProvokeArmsLengthAndSurecastResolveWithTheModuleOff()
    {
        bool? armsLength = null, surecast = null, rampart = null;
        var provokedBy = new List<SimCharacter>();
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            StopAt = 3f,
            Probe = p =>
            {
                if (!p.Crossed(1f)) return;
                var player = p.World.Party.Player!;
                var self = (ulong)player.GameObjectId;
                var boss = p.World.Children.OfType<SimEnemy>().First(e => e.IsActive);
                boss.Provoked += provokedBy.Add;
                var handler = new JobActionHandler();
                handler.OnAction(ActionType.Action, KnockbackImmunity.ArmsLengthActionId, self);
                handler.OnAction(ActionType.Action, KnockbackImmunity.SurecastActionId, self);
                handler.OnAction(ActionType.Action, Rampart, self);
                handler.OnAction(ActionType.Action, Enmity.ProvokeActionId, (ulong)boss.GameObjectId);
                armsLength = player.FindStatus(KnockbackImmunity.ArmsLength) is not null;
                surecast = player.FindStatus(KnockbackImmunity.Surecast) is not null;
                rampart = player.FindStatus(RampartStatus) is not null;
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(armsLength, Is.True);
            Assert.That(surecast, Is.True);
            Assert.That(provokedBy, Has.Count.EqualTo(1));
            Assert.That(rampart, Is.False, "a rotation's action resolves only with the module on");
        });
    }
}
