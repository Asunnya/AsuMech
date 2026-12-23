using AsuMech.Core.Game;
using AsuMech.Core.SimObjects;

namespace AsuMech.Tests;

public class SimPlayerTests
{
    // A run can end while a mechanic still caps the player's max HP, and the client never lifts it.
    [TestCase(false)]
    [TestCase(true)]
    public void ACapOnMaxHealthEndsWithTheRun(bool leaves)
    {
        FakeGame.Install();
        var world = new SimWorld(new EventScheduler());
        var player = new SimPlayer(world.Coordinates, world.Obstacles);
        var full = player.MaxHealth;
        player.SetMaxHealth(full / 100);
        player.SetMaxHealth(full / 200);
        if (leaves) player.Despawn();
        else player.ClearRunState();
        Assert.That((player.MaxHealth, player.Health), Is.EqualTo((full, full)));
    }
}
