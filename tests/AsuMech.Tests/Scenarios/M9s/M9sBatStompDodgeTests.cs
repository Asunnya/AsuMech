using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M9s.VampStomp;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class M9sBatStompDodgeTests
{
    private const float BeforeTheMiddleBatsExplode = 37.8f;

    [Test]
    public void TanksAndMeleeRunToTheMiddleAfterTheRingAndTheRestStayOut([Range(1, 20)] int seed)
    {
        var spots = BotSpots.At<M9sVampStompScenario>(seed, [BeforeTheMiddleBatsExplode])[BeforeTheMiddleBatsExplode];
        foreach (var role in new[] { MainTank, OffTank, MeleeDpsA, MeleeDpsB })
            Assert.That(spots[role].Length(), Is.LessThan(5.5f), $"{role} at {spots[role]}");
        foreach (var role in new[] { RegenHealer, ShieldHealer, PhysRangedDps, CasterDps })
            Assert.That(spots[role].Length(), Is.GreaterThan(7f), $"{role} at {spots[role]}");
    }
}
