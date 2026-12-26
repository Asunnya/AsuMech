using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using static AsuMech.Tests.FruP4Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class FruP4MaterializationScenarioTests
{
    [TestCase(false, 10f)]
    [TestCase(true, -10f)]
    public void TheUsurperComesBackOnHerSideAndTheFragmentAppearsNorthAfterMaterialization(bool north, float z)
        => Negative<FruP4UsurperAndOracleScenario>(MainTank)
            .Overrides<FruP4UsurperAndOracleStateOverrides>(o => TabMaterialization(o).UsurperNorth = north)
            .At(1f, p =>
            {
                var usurper = Enemy(p, BNpcBaseId.UsurperP4)!;
                Assert.That(Vector3.Distance(usurper.Position, new Vector3(0, 0, z)), Is.LessThan(0.01f));
                Assert.That(usurper.Targetable, Is.False);
                Assert.That(Enemy(p, BNpcBaseId.FragmentOfFate), Is.Null);
            })
            .At(5f, p =>
            {
                Assert.That(Enemy(p, BNpcBaseId.UsurperP4)!.Targetable);
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (role != MainTank)
                        Assert.That(Vector3.Distance(p.Member(role)!.Position, new Vector3(0, 0, z)), Is.LessThan(9f), $"{role} is around her");
            })
            .At(16.5f, p => Assert.That(Vector3.Distance(Enemy(p, BNpcBaseId.FragmentOfFate)!.Position, new Vector3(0, 0, -16)), Is.LessThan(0.01f)))
            .ShouldKillNoOneElse();

    private static SimEnemy? Enemy(ScenarioProbe p, uint bnpcBaseId)
        => p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == bnpcBaseId);
}
