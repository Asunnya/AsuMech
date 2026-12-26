using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using static AsuMech.Tests.FruP4Tab;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class FruP4DarklitDragonsongLayoutTests
{
    private const float Seated = DarklitDragonsongStarts + 27.5f;
    private const float Flexed = DarklitDragonsongStarts + 32.1f;

    // The rolled lineup: H1 chained with MT across from it and the two ranged tethered to it.
    private static readonly PartyRole[] Rolled =
        [RegenHealer, MainTank, CasterDps, PhysRangedDps, ShieldHealer, OffTank, MeleeDpsB, MeleeDpsA];

    [Test]
    public void NaSeatsTheRolledLineupAsIs()
        => Assert.That(FruP4UsurperAndOracleAi.DarklitDragonsong.Layout.Na.Seats(Rolled), Is.EqualTo(Rolled));

    [Test]
    public void LpduSeatsTheHealersPartnersSouthAndFreeSupportsWestDpsEast()
        => Assert.That(FruP4UsurperAndOracleAi.DarklitDragonsong.Layout.Lpdu.Seats(Rolled), Is.EqualTo(new[]
        {
            RegenHealer, MainTank, CasterDps, PhysRangedDps,
            ShieldHealer, MeleeDpsB, MeleeDpsA, OffTank,
        }));

    [Test]
    public void LpduSpreadsFreeSupportsWestAndFreeDpsEastForSpiritTaker()
    {
        var layout = FruP4UsurperAndOracleAi.DarklitDragonsong.Layout.Lpdu;
        var seats = layout.Seats(Rolled);
        Assert.Multiple(() =>
        {
            Assert.That(layout.FreeSpiritTakerEast(ShieldHealer, seats), Is.EqualTo(-38));
            Assert.That(layout.FreeSpiritTakerEast(OffTank, seats), Is.EqualTo(-19));
            Assert.That(layout.FreeSpiritTakerEast(MeleeDpsA, seats), Is.EqualTo(0));
            Assert.That(layout.FreeSpiritTakerEast(MeleeDpsB, seats), Is.EqualTo(19));
        });
    }

    [Test]
    public void LpduLinesUpHealersNorthTanksWestDpsSouthEast()
    {
        var lineup = FruP4UsurperAndOracleAi.DarklitDragonsong.Layout.Lpdu.Lineup;
        Assert.Multiple(() =>
        {
            foreach (var healer in new[] { RegenHealer, ShieldHealer })
                Assert.That(lineup(healer).Z, Is.LessThan(0), $"{healer}");
            foreach (var tank in new[] { MainTank, OffTank })
                Assert.That(lineup(tank).X, Is.LessThan(-8), $"{tank}");
            foreach (var dps in new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps })
                Assert.That(lineup(dps).Z, Is.GreaterThan(0), $"{dps}");
            Assert.That(lineup(CasterDps).X, Is.GreaterThan(lineup(MeleeDpsA).X));
        });
    }

    [Test]
    public void EveryRegionKeepsItsMenuNames()
        => Assert.That(new FruP4UsurperAndOracleScenario().AiStrats.Select(ai => (ai.Name, ai.Group)), Is.EqualTo(new[]
        {
            ("NA", "NA"),
            ("NA · you take Somber Dance", "NA"),
            ("JP · Mana", "JP"),
            ("EU · LPDU", "EU"),
            ("EU · LPDU · you take Somber Dance", "EU"),
        }));

    // Both Dark Waters north: on the chained healer at the north-west tower and on the free healer.
    [Test]
    public void LpduFreeWaterSwapsWithItsSidePartnerToSitOppositeTheTowerWater()
    {
        var lpdu = new FruP4UsurperAndOracleScenario().AiStrats.Select((ai, index) => (ai, index)).Single(s => s.ai.Name == "EU · LPDU").index;
        var seated = new Dictionary<PartyRole, Vector3>();
        var flexed = new Dictionary<PartyRole, Vector3>();
        var run = ScenarioRun.Execute(typeof(FruP4UsurperAndOracleScenario), lpdu, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            Overrides = o =>
            {
                var overrides = TabDarklitDragonsong(o);
                overrides.ChainedTank = MainTank;
                overrides.ChainedHealer = RegenHealer;
                overrides.TetherWaterIndex = 0;
                overrides.FreeWaterIndex = 0;
            },
            Probe = p =>
            {
                if (p.Crossed(Seated)) Capture(p, seated);
                if (p.Crossed(Flexed)) Capture(p, flexed);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);

        Assert.Multiple(() =>
        {
            ExpectWestHalf(seated, ShieldHealer, north: true);
            ExpectWestHalf(seated, OffTank, north: false);
            ExpectWestHalf(flexed, ShieldHealer, north: false);
            ExpectWestHalf(flexed, OffTank, north: true);
        });
    }

    private static void Capture(ScenarioProbe probe, Dictionary<PartyRole, Vector3> into)
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (probe.Member(role) is { } member)
                into[role] = member.Position;
    }

    private static void ExpectWestHalf(Dictionary<PartyRole, Vector3> positions, PartyRole role, bool north)
    {
        var p = positions[role];
        Assert.That(p.X, Is.LessThan(0), $"{role} at ({p.X:F1}, {p.Z:F1}) should be west");
        Assert.That(p.Z < 0, Is.EqualTo(north), $"{role} at ({p.X:F1}, {p.Z:F1}) should be {(north ? "north" : "south")}");
    }

    // LPDU stacks south-east or north-west of the centre and JP south-west or north-east, on the
    // Usurper's side; NA stays in the middle.
    [TestCase(Na, true, 0f, 0f)]
    [TestCase(Na, false, 0f, 0f)]
    [TestCase(JpMana, true, 6.9f, -6.9f)]
    [TestCase(JpMana, false, -6.9f, 6.9f)]
    [TestCase(EuLpdu, true, -6.9f, -6.9f)]
    [TestCase(EuLpdu, false, 6.9f, 6.9f)]
    public void AkhRhaiIsBaitedInOneStackOnTheUsurpersSide(int strat, bool usurperNorth, float x, float z)
    {
        foreach (var practice in new[] { FruP4Practice.DarklitDragonsong, FruP4Practice.WholePhase })
        {
            var spots = new Dictionary<PartyRole, Vector3>();
            var run = ScenarioRun.Execute(typeof(FruP4UsurperAndOracleScenario), strat, seed: 1, new ScenarioRunOptions
            {
                PlayerRole = MainTank,
                StopAt = DarklitDragonsongStarts + 16f,
                Overrides = o =>
                {
                    var overrides = (FruP4UsurperAndOracleStateOverrides)o;
                    overrides.Practice = practice;
                    overrides.UsurperNorth = usurperNorth;
                },
                Probe = p =>
                {
                    if (p.Crossed(DarklitDragonsongStarts + 6.55f)) Capture(p, spots);
                },
            });
            Assert.Multiple(() =>
            {
                Assert.That(run.Passed, Is.True, run.ToString);
                Assert.That(spots, Has.Count.EqualTo(8));
                foreach (var (role, spot) in spots)
                    Assert.That(Vector3.Distance(spot, new Vector3(x, 0, z)), Is.LessThan(1.2f), $"{practice} {role}");
            });
        }
    }
}
