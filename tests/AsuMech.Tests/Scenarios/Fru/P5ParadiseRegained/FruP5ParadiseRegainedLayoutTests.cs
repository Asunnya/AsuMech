using System.Numerics;
using AsuMech.Scenarios.Fru.P5ParadiseRegained;

namespace AsuMech.Tests;

public class FruP5ParadiseRegainedLayoutTests
{
    [Test]
    public void LpduHealersStandDeepOnDarkFirstAndShallowOnLightFirst()
    {
        var lpdu = FruP5ParadiseRegainedAi.Layout.Lpdu;
        Assert.Multiple(() =>
        {
            Assert.That(lpdu.FirstTowerHealerDepth(darkFirst: true), Is.EqualTo(8.5f));
            Assert.That(lpdu.FirstTowerHealerDepth(darkFirst: false), Is.EqualTo(5.5f));
        });
    }

    [Test]
    public void NaHealersStandAtTheSameDepthEitherWay()
    {
        var na = FruP5ParadiseRegainedAi.Layout.Na;
        Assert.That(na.FirstTowerHealerDepth(darkFirst: true), Is.EqualTo(na.FirstTowerHealerDepth(darkFirst: false)).And.EqualTo(7f));
    }

    [Test]
    public void LpduDpsTakeTheSecondTowerNearerItsNorthEdge()
    {
        var (na, lpdu) = (FruP5ParadiseRegainedAi.Layout.Na, FruP5ParadiseRegainedAi.Layout.Lpdu);
        Assert.Multiple(() =>
        {
            Assert.That(lpdu.SecondTowerMelee, Is.EqualTo(new Vector3(5.16f, 0f, -5.5f)));
            Assert.That(lpdu.SecondTowerRanged, Is.EqualTo(new Vector3(5.66f, 0f, -5.8f)));
            Assert.That(lpdu.SecondTowerMelee.Z, Is.LessThan(na.SecondTowerMelee.Z));
            Assert.That(lpdu.SecondTowerRanged.Z, Is.LessThan(na.SecondTowerRanged.Z));
        });
    }

    [TestCase(typeof(FruP5ParadiseRegainedScenario))]
    [TestCase(typeof(FruP5ParadiseRegained2Scenario))]
    public void LpduIsTheLastStratUnderItsMenuName(Type scenarioType)
    {
        var strats = ((FruP5ParadiseRegainedScenario)Activator.CreateInstance(scenarioType)!).AiStrats;
        Assert.Multiple(() =>
        {
            Assert.That(strats.Select(s => (s.Name, s.Group)), Is.EqualTo(new[]
            {
                ("H first / M1-R1 NW / M2-R2 NE; lines T-M-R-H", "NA"),
                ("JP · Mana", "JP"),
                ("EU · LPDU", "EU"),
            }));
            Assert.That(strats[^1], Is.InstanceOf<FruP5ParadiseRegainedAi>());
        });
    }
}
