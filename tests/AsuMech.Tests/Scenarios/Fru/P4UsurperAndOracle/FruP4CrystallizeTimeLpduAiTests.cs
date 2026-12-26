using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using static AsuMech.Tests.FruP4Tab;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// LPDU splits the reds by role and priority, spreads for Spirit Taker from the rewind corner and
// takes Akh Morn 7-1 unless asked for 4-4.
public class FruP4CrystallizeTimeLpduAiTests
{
    private const float SettledInTheirSpots = CrystallizeTimeStarts + 22.6f;
    private const float SpreadHeld = CrystallizeTimeStarts + 48.4f;
    private const float AkhMornHeld = CrystallizeTimeStarts + 68.8f;

    private static readonly PartyRole[] GroupOne = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];

    private static readonly int Lpdu = new FruP4UsurperAndOracleScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai.Name == "EU · LPDU")
        .index;

    [TestCase(MeleeDpsA, PhysRangedDps)]
    [TestCase(ShieldHealer, OffTank)]
    [TestCase(CasterDps, MeleeDpsB)]
    public void OfTwoWithTheSameRedInOneRoleTheFirstInPriorityCrossesOver(PartyRole one, PartyRole other)
    {
        PartyRole[] adjusts = [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        var crosses = Array.IndexOf(adjusts, one) < Array.IndexOf(adjusts, other) ? one : other;
        var anchors = crosses == one ? other : one;
        var at = Run(CrystallizeCorner.SW, redIce: (one, other))[SettledInTheirSpots];
        var homeSide = one.IsDps() ? 1f : -1f;
        Assert.Multiple(() =>
        {
            Assert.That(at[anchors].X * homeSide, Is.GreaterThan(11f), $"{anchors} keeps the role's side");
            Assert.That(at[crosses].X * homeSide, Is.LessThan(-11f), $"{crosses} crosses over");
        });
    }

    [Test]
    public void TanksTakeTheWallAndDpsRunInwardForSpiritTaker([Values] CrystallizeCorner corner)
    {
        var spread = Run(corner)[SpreadHeld];
        Assert.Multiple(() =>
        {
            foreach (var tank in new[] { MainTank, OffTank }) Assert.That(spread[tank].Length(), Is.GreaterThan(16f), $"{tank}");
            foreach (var dps in PerRole.All.Where(r => r.IsDps())) Assert.That(spread[dps].Length(), Is.LessThan(9f), $"{dps}");
            foreach (var a in PerRole.All)
                foreach (var b in PerRole.All.Where(b => b > a))
                    Assert.That(Vector3.Distance(spread[a], spread[b]), Is.GreaterThan(5.5f), $"{a} and {b}");
        });
    }

    [Test]
    public void AkhMornLeavesTheMainTankAlone()
    {
        var akhMorn = Run(CrystallizeCorner.NE)[AkhMornHeld];
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
                Assert.That(akhMorn[role].X, Is.EqualTo(role == MainTank ? -9.3f : 0f).Within(0.5f), $"{role}");
        });
    }

    [Test]
    public void AskedForLightPartiesAkhMornIsSplitFourAndFour()
    {
        var akhMorn = Run(CrystallizeCorner.NE, lightPartyAkhMorn: true)[AkhMornHeld];
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
                Assert.That(akhMorn[role].X, Is.EqualTo(GroupOne.Contains(role) ? -5f : 5f).Within(0.5f), $"{role}");
        });
    }

    private static Dictionary<float, Dictionary<PartyRole, Vector3>> Run(CrystallizeCorner corner, (PartyRole, PartyRole)? redIce = null, bool lightPartyAkhMorn = false)
    {
        var at = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var (one, other) = redIce ?? (OffTank, MeleeDpsB);
        var rest = PerRole.All.Where(r => r != one && r != other)
            .Zip([CrystallizeDebuff.RedAero, CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueWater, CrystallizeDebuff.RedAero, CrystallizeDebuff.BlueEruption, CrystallizeDebuff.BlueDarkness]);
        var debuffs = rest.ToDictionary(p => p.First, p => p.Second);
        debuffs[one] = debuffs[other] = CrystallizeDebuff.RedIce;
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = TabCrystallizeTime(o);
                overrides.Corner = corner;
                overrides.Debuffs = debuffs;
                overrides.CrystallizeLightPartyAkhMorn = lightPartyAkhMorn;
            },
            Probe = p =>
            {
                foreach (var time in new[] { SettledInTheirSpots, SpreadHeld, AkhMornHeld })
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP4UsurperAndOracleScenario), Lpdu, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return at;
    }
}
