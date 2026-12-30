using System.Numerics;
using AsuMech.Scenarios.Fru.P5Pandora;

namespace AsuMech.Tests;

public class FruP5ParadiseRegainedLayoutTests
{
    [Test]
    public void LpduHealersStandDeepOnDarkFirstAndShallowOnLightFirst()
    {
        var lpdu = FruP5PandoraAi.ParadiseRegained.Layout.Lpdu;
        Assert.Multiple(() =>
        {
            Assert.That(lpdu.FirstTowerHealerDepth(darkFirst: true), Is.EqualTo(8.5f));
            Assert.That(lpdu.FirstTowerHealerDepth(darkFirst: false), Is.EqualTo(5.5f));
        });
    }

    [Test]
    public void NaHealersStandAtTheSameDepthEitherWay()
    {
        var na = FruP5PandoraAi.ParadiseRegained.Layout.Na;
        Assert.That(na.FirstTowerHealerDepth(darkFirst: true), Is.EqualTo(na.FirstTowerHealerDepth(darkFirst: false)).And.EqualTo(7f));
    }

    [Test]
    public void LpduDpsTakeTheSecondTowerNearerItsNorthEdge()
    {
        var (na, lpdu) = (FruP5PandoraAi.ParadiseRegained.Layout.Na, FruP5PandoraAi.ParadiseRegained.Layout.Lpdu);
        Assert.Multiple(() =>
        {
            Assert.That(lpdu.SecondTowerMelee, Is.EqualTo(new Vector3(5.16f, 0f, -5.5f)));
            Assert.That(lpdu.SecondTowerRanged, Is.EqualTo(new Vector3(5.66f, 0f, -5.8f)));
            Assert.That(lpdu.SecondTowerMelee.Z, Is.LessThan(na.SecondTowerMelee.Z));
            Assert.That(lpdu.SecondTowerRanged.Z, Is.LessThan(na.SecondTowerRanged.Z));
        });
    }

    [Test]
    public void EveryRegionKeepsItsMenuName()
    {
        var strats = new FruP5PandoraScenario().AiStrats;
        Assert.That(strats.Select(s => (s.Name, s.Group)), Is.EqualTo(new[]
            {
                ("NA", "NA"),
                ("JP · Mana", "JP"),
                ("EU · LPDU", "EU"),
                ("KR · 09STOP", "KR"),
            }));
    }
}
