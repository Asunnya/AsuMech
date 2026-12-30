using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using static AsuMech.Tests.FruP4Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class FruP4KrAiTests
{
    [TestCase(true, -7.07f, -7.07f)]
    [TestCase(false, 7.07f, 7.07f)]
    public void TheMainTankWaitsForTheUsurperAloneOnMarkOneOrThree(bool usurperNorth, float x, float z)
    {
        var at = Capture(5f, o => TabMaterialization(o).UsurperNorth = usurperNorth);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
                Assert.That(Vector3.Distance(at[role], role == MainTank ? new(x, 0, z) : new(-x, 0, z)), Is.LessThan(1f), $"{role} at {at[role]}");
        });
    }

    // H1 T1 D1 D2 are chained in a box, so the free H2 and T2 stand west and the free D4 and D3 east.
    [Test]
    public void DarklitFreePlayersKeepTheirLineUpSide()
    {
        var seated = Capture(DarklitDragonsongStarts + 27.5f, o =>
        {
            TabDarklitDragonsong(o);
            o.ChainedTank = MainTank;
            o.ChainedHealer = RegenHealer;
            o.DpsOrder = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
            o.Shape = 1;
            o.TetherWaterIndex = 0;
            o.FreeWaterIndex = 0;
        });
        Assert.Multiple(() =>
        {
            Expect(seated, ShieldHealer, west: true, north: true);
            Expect(seated, OffTank, west: true, north: false);
            Expect(seated, CasterDps, west: false, north: true);
            Expect(seated, PhysRangedDps, west: false, north: false);
            Expect(seated, RegenHealer, west: true, north: true);
        });
    }

    [Test]
    public void TheOffTankBaitsSomberDance()
    {
        PartyRole? tank = null;
        Run(0, o => TabDarklitDragonsong(o), p =>
        {
            if (p.Crossed(DarklitDragonsongStarts + 46f))
                tank = PerRole.All.MaxBy(r => p.Member(r)!.Position.Length());
        });
        Assert.That(tank, Is.EqualTo(OffTank));
    }

    [TestCase(CrystallizeCorner.NE)]
    [TestCase(CrystallizeCorner.NW)]
    [TestCase(CrystallizeCorner.SE)]
    [TestCase(CrystallizeCorner.SW)]
    public void TheSameTankLeadsBothWingsAndEveryoneResistsTheFirst(CrystallizeCorner corner)
    {
        var first = new Dictionary<PartyRole, Vector3>();
        var landed = new Dictionary<PartyRole, Vector3>();
        var second = new Dictionary<PartyRole, Vector3>();
        Run(1, o => TabCrystallizeTime(o).Corner = corner, p =>
        {
            if (p.Crossed(CrystallizeTimeStarts + 53.8f)) Save(p, first);
            if (p.Crossed(CrystallizeTimeStarts + 57f)) Save(p, landed);
            if (p.Crossed(CrystallizeTimeStarts + 58.4f)) Save(p, second);
        });
        var east = corner is CrystallizeCorner.NE or CrystallizeCorner.SE ? 1 : -1;
        var south = corner is CrystallizeCorner.SE or CrystallizeCorner.SW ? 1 : -1;
        var firstOnTheFirst = PerRole.All.MaxBy(r => first[r].X * east);
        var frontOfTheFirst = PerRole.All.OrderByDescending(r => first[r].X * east).Take(4).ToArray();
        var frontOfTheSecond = PerRole.All.OrderByDescending(r => second[r].Z * south).Take(4).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(firstOnTheFirst, Is.EqualTo(frontOfTheSecond[0]).And.AnyOf(MainTank, OffTank));
            Assert.That(frontOfTheFirst.Intersect(frontOfTheSecond), Is.EqualTo(new[] { firstOnTheFirst }), "only that tank is hit twice");
            foreach (var role in PerRole.All)
                Assert.That(Vector3.Distance(first[role], landed[role]), Is.LessThan(0.5f), $"{role} held their ground");
        });
    }

    [Test]
    public void SkippingKnockbackImmunityOnTheFirstWingThrowsYouIntoTheWall()
        => Negative<FruP4UsurperAndOracleScenario>(MeleeDpsA, Kr)
            .Overrides<FruP4UsurperAndOracleStateOverrides>(o => TabCrystallizeTime(o).Corner = CrystallizeCorner.NE)
            .At(CrystallizeTimeStarts + 53.6f, p =>
            {
                p.Member(MeleeDpsA)!.RemoveStatus(KnockbackImmunity.ArmsLength);
                p.Member(MeleeDpsA)!.RemoveStatus(KnockbackImmunity.Surecast);
            })
            .TeleportAt(CrystallizeTimeStarts + 53.7f, to: new(-5f, -8f))
            .ShouldKill(TheEnvironment, MeleeDpsA);

    [Test]
    public void BluesMarkOneToFourAndTakeThePuddlesClockwiseFromTheEast([Range(1, 4)] int seed)
    {
        var ids = new Dictionary<uint, PartyRole>();
        var marks = new Dictionary<Sign, PartyRole>();
        var taken = new Dictionary<PartyRole, Vector3>();
        var holding = new HashSet<PartyRole>();
        Run(seed, o => TabCrystallizeTime(o), p =>
        {
            foreach (var role in PerRole.All) ids[p.Member(role)!.GameObjectId.ObjectId] = role;
            foreach (var role in PerRole.All)
            {
                if (p.Member(role)!.HasStatus(StatusId.Wyrmfang)) holding.Add(role);
                else if (holding.Remove(role)) taken[role] = p.Member(role)!.Position;
            }
        }, fake =>
        {
            foreach (var row in fake.Timeline.Rows.Where(r => r["kind"] == "ac_target" && r["id"] == "0x1F6" && r["target"] != ""))
                if (ids.TryGetValue(uint.Parse(row["target"], System.Globalization.NumberStyles.HexNumber), out var role))
                    marks[(Sign)Convert.ToUInt32(row["p"].Split(',')[0], 16)] = role;
        });
        Assert.That(marks.Keys, Is.EquivalentTo(new[] { Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4 }));
        var spots = new[] { Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4 }.Select(sign => taken[marks[sign]]).ToArray();
        Assert.That(spots.Select(at => at.X > 0), Is.EqualTo(new[] { true, true, false, false }), string.Join(" ", spots));
        Assert.That(spots[0].Z, Is.LessThan(spots[1].Z), string.Join(" ", spots));
        Assert.That(spots[3].Z, Is.LessThan(spots[2].Z), string.Join(" ", spots));
    }

    [Test]
    public void TheMainTankTakesBothAkhMornsAloneInTheSouth()
    {
        foreach (var at in new[] { DarklitDragonsongStarts + 57.6f, CrystallizeTimeStarts + 68.8f })
        {
            var spots = Capture(at, o => o.Practice = FruP4Practice.WholePhase);
            Assert.That(spots[MainTank].Z, Is.EqualTo(6.5f).Within(0.5f));
            Assert.That(PerRole.All.Where(r => r != MainTank).Max(r => spots[r].Length()), Is.LessThan(1f));
        }
    }

    private static void Expect(Dictionary<PartyRole, Vector3> at, PartyRole role, bool west, bool north)
        => Assert.That((at[role].X < 0, at[role].Z < 0), Is.EqualTo((west, north)), $"{role} at {at[role]}");

    private static void Save(ScenarioProbe p, Dictionary<PartyRole, Vector3> into)
    {
        foreach (var role in PerRole.All) into[role] = p.Member(role)!.Position;
    }

    private static Dictionary<PartyRole, Vector3> Capture(float at, Action<FruP4UsurperAndOracleStateOverrides> set)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        Run(1, set, p => { if (p.Crossed(at)) Save(p, positions); });
        return positions;
    }

    private static void Run(int seed, Action<FruP4UsurperAndOracleStateOverrides> set, Action<ScenarioProbe> probe, Action<FakeGame>? finished = null)
    {
        var run = ScenarioRun.Execute(typeof(FruP4UsurperAndOracleScenario), Kr, seed, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => set((FruP4UsurperAndOracleStateOverrides)o),
            Probe = probe,
            Finished = finished,
        });
        Assert.That(run.Passed, Is.True, run.ToString);
    }
}
