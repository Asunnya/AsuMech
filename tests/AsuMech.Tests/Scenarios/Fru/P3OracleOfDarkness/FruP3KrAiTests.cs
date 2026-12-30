using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using static AsuMech.Tests.FruP3Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Water durations are indexed by role: 0 none, 1 short, 2 medium, 3 long.
public class FruP3KrAiTests
{
    private const float BoxOctant = 0.5f;

    private static readonly int[] NoDuplicates = [0, 1, 2, 3, 0, 1, 2, 3];

    [Test]
    public void SupportsBoxUpNorthNortheastAndDpsAcross()
    {
        var box = Boxes(NoDuplicates, afterSwaps: false);
        Assert.Multiple(() =>
        {
            Expect(box, supportsBox: [MainTank, OffTank, RegenHealer, ShieldHealer], front: [MainTank, OffTank, MeleeDpsA, MeleeDpsB]);
        });
    }

    [TestCase(new[] { 1, 1, 2, 3, 0, 0, 2, 3 }, new[] { OffTank, RegenHealer, ShieldHealer, MeleeDpsA }, TestName = "One duplicate each: T1 and D1")]
    [TestCase(new[] { 0, 0, 3, 3, 1, 1, 2, 2 }, new[] { OffTank, ShieldHealer, MeleeDpsA, PhysRangedDps }, TestName = "Two duplicates each: T1 and H1 with D1 and D3")]
    [TestCase(new[] { 1, 1, 2, 3, 2, 3, 0, 0 }, new[] { OffTank, RegenHealer, ShieldHealer, PhysRangedDps }, TestName = "T1 with D3")]
    [TestCase(new[] { 0, 1, 3, 3, 2, 2, 0, 1 }, new[] { MainTank, OffTank, ShieldHealer, MeleeDpsA }, TestName = "H1 with D1")]
    public void DuplicatesTradePlacesInPriorityOrder(int[] water, PartyRole[] supportsBox)
        => Assert.That(InTheSupportsBox(Boxes(water)), Is.EquivalentTo(supportsBox));

    [Test]
    public void AMeleeSentToTheBackTakesTheTanksPlaceInFront()
    {
        var box = Boxes([0, 1, 3, 3, 2, 2, 0, 1]);
        Assert.Multiple(() =>
        {
            Assert.That(InFront(box, MeleeDpsA), "D1 in front");
            Assert.That(InFront(box, MainTank), Is.False, "T1 behind");
            Assert.That(InFront(box, OffTank), "T2 in front");
        });
    }

    [Test]
    public void NotSwappingADuplicateWaterKills()
        => Negative<FruP3OracleOfDarknessScenario>(MainTank, Kr)
            .Overrides<FruP3OracleOfDarknessStateOverrides>(o => Apocalypse(o, [1, 1, 2, 3, 2, 3, 0, 0]))
            .TeleportAt(ApocalypseClock + 20f, to: new(2.5f, -6f))
            .ShouldKillSomeone(ActionId.DarkWater);

    [Test]
    public void TheSafeSpokeIsTheLastToExplodeOnTheGroupsHalf([Range(0, 3)] int rotation, [Values] bool clockwise)
    {
        var rolls = new FruP3OracleOfDarknessState(new Rng(1), MainTank,
            Apocalypse(new FruP3OracleOfDarknessStateOverrides(), NoDuplicates, rotation, clockwise)).Apocalypse!;
        var layout = FruP3OracleOfDarknessAi.ApocalypseBoxes.Layout.MeleeAlwaysInFront;
        Assert.Multiple(() =>
        {
            Assert.That(layout.SafeSpoke(rolls, true), Is.AnyOf(7, 0, 1, 2));
            Assert.That(layout.SafeSpoke(rolls, false), Is.EqualTo((layout.SafeSpoke(rolls, true) + 4) % 8));
            Assert.That(rolls.Spoke(3) % 4, Is.EqualTo(layout.SafeSpoke(rolls, true) % 4));
        });
    }

    // Unturned layout, the single yellow tether at layout clock 4 is north, so clocks read half a circle on.
    [Test]
    public void RelativityPairsSplitByPriorityAndTheMediumDpsGoesEast()
    {
        var debuffs = new Dictionary<PartyRole, RelativityDebuff>
        {
            [MeleeDpsA] = RelativityDebuff.ShortDps, [MeleeDpsB] = RelativityDebuff.ShortDps,
            [PhysRangedDps] = RelativityDebuff.MediumDps, [CasterDps] = RelativityDebuff.LongDps,
            [MainTank] = RelativityDebuff.LongSupport, [OffTank] = RelativityDebuff.LongSupport,
            [RegenHealer] = RelativityDebuff.MediumSupport, [ShieldHealer] = RelativityDebuff.ShortSupport,
        };
        Dictionary<PartyRole, Vector3> Fire(int wave) => Capture(FruP3OracleOfDarknessState.UltimateRelativityRolls.FireAt(wave) - 0.05f, o =>
        {
            TabUltimateRelativity(o);
            o.Debuffs = debuffs;
            o.DpsIce = true;
            o.North = 0;
        });
        var (first, second, third) = (Fire(0), Fire(1), Fire(2));
        Assert.Multiple(() =>
        {
            Assert.That((Clock(first[MeleeDpsA]), Clock(first[MeleeDpsB])), Is.EqualTo((3, 5)), "D1 north-west, D2 north-east");
            Assert.That((Clock(second[PhysRangedDps]), Clock(second[RegenHealer])), Is.EqualTo((6, 2)), "medium DPS east, support west");
            Assert.That((Clock(third[MainTank]), Clock(third[OffTank])), Is.EqualTo((1, 7)), "T1 south-west, T2 south-east");
        });
    }

    private static int Clock(Vector3 p) => ((int)MathF.Round(MathF.Atan2(p.X, -p.Z) / (MathF.PI / 4)) % 8 + 8) % 8;

    private static Vector3 Outward => new(MathF.Sin(BoxOctant * MathF.PI / 4), 0, -MathF.Cos(BoxOctant * MathF.PI / 4));

    private static PartyRole[] InTheSupportsBox(Dictionary<PartyRole, Vector3> box) => PerRole.All.Where(r => Vector3.Dot(box[r], Outward) > 0).ToArray();

    private static bool InFront(Dictionary<PartyRole, Vector3> box, PartyRole role) => MathF.Abs(Vector3.Dot(box[role], Outward)) < 9f;

    private static void Expect(Dictionary<PartyRole, Vector3> box, PartyRole[] supportsBox, PartyRole[] front)
    {
        Assert.That(InTheSupportsBox(box), Is.EquivalentTo(supportsBox));
        Assert.That(PerRole.All.Where(r => InFront(box, r)), Is.EquivalentTo(front));
    }

    private static FruP3OracleOfDarknessStateOverrides Apocalypse(FruP3OracleOfDarknessStateOverrides o, int[] water, int rotation = 0, bool clockwise = false)
    {
        TabApocalypse(o);
        o.Rotation = rotation;
        o.Clockwise = clockwise;
        o.WaterDurations = water;
        o.SpiritTakerTarget = OffTank;
        return o;
    }

    private static Dictionary<PartyRole, Vector3> Boxes(int[] water, bool afterSwaps = true)
        => Capture(ApocalypseClock + (afterSwaps ? 20.1f : 16.8f), o => Apocalypse(o, water));

    private static Dictionary<PartyRole, Vector3> Capture(float at, Action<FruP3OracleOfDarknessStateOverrides> set)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        var run = ScenarioRun.Execute(typeof(FruP3OracleOfDarknessScenario), Kr, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = ShieldHealer,
            Overrides = o => set((FruP3OracleOfDarknessStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                foreach (var role in PerRole.All) positions[role] = p.Member(role)!.Position;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return positions;
    }
}
