using AsuMech.Core.UserActions;
using NUnit.Framework;

namespace AsuMech.Tests;

public class EnemyHitHandlerTests
{
    // A Jagd Doll turns on whoever hits it, whether or not the player lets the sim run their job.
    [Test]
    public void APlayersHitCountsWithTheirOwnActionsUnresolved()
        => Assert.That(((IUserActionHandler)new EnemyHitHandler()).RunsWhenDisabled, Is.True);
}
