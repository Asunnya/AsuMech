using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr;
using AsuMech.Scenarios.Dsr.P1Knights;
using AsuMech.Scenarios.Dsr.P2Thordan;
using AsuMech.Scenarios.Dsr.P3Nidhogg;
using AsuMech.Scenarios.Dsr.P5Death;
using AsuMech.Scenarios.Dsr.P5Wrath;
using AsuMech.Scenarios.Dsr.P6DoubleDragons;
using AsuMech.Scenarios.Dsr.P7DragonKing;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// What a bot peer builds of the host's rolls: anything the host can deal, nothing it can't.
public class DsrReplayStateTests
{
    private static readonly PartyRole[] AllRoles = Enum.GetValues<PartyRole>();

    [Test]
    public void EveryKnightsRollIsRebuilt([Range(0, 40)] int seed)
    {
        var s = new DsrP1KnightsState(new Rng(seed));
        var copy = DsrP1KnightsState.FromNetworkReplay(s.FirstSlashTargets.ToArray(), s.SecondSlashTargets.ToArray(), s.AdelphelLandingBearing,
            s.AdelphelFirstDashBearing, AllRoles.Select(r => s.Symbols[r]).ToArray(), s.SecondDimension)!;
        foreach (var strat in Enum.GetValues<DsrStrat>())
        {
            var ai = new DsrP1KnightsAi(strat);
            Assert.That(AllRoles.Select(r => ai.ChainBearing(copy, r)), Is.EqualTo(AllRoles.Select(r => ai.ChainBearing(s, r))));
        }
        Assert.That(copy.SafeQuadrantBearing(), Is.EqualTo(s.SafeQuadrantBearing()));
    }

    [Test]
    public void EveryThordanRollIsRebuilt([Range(0, 40)] int seed)
    {
        var s = new DsrP2ThordanState(new Rng(seed), new DsrP2ThordanStateOverrides { MainTankKnight = KnightSide.Left });
        var copy = Thordan(s, s.MeteorTargets.ToArray(), s.FirstTowers.Select(t => t.Bearing).ToArray())!;
        Assert.That(copy.ChosenMainTankKnight, Is.EqualTo(KnightSide.Left));
        Assert.That(copy.Stackers, Is.EqualTo(s.Stackers));
        Assert.That(copy.AwayGroup, Is.EqualTo(s.AwayGroup));
        Assert.That(copy.FirstTowerSoaks(), Is.EquivalentTo(s.FirstTowerSoaks()));
        Assert.That(AllRoles.Select(copy.SecondTowerBearing), Is.EqualTo(AllRoles.Select(s.SecondTowerBearing)));
    }

    private static DsrP2ThordanState? Thordan(DsrP2ThordanState s, PartyRole[]? meteors, float[]? towers)
        => DsrP2ThordanState.FromNetworkReplay(s.ThordanBearing, s.SafeLineBearing, s.GuerriqueBearing, s.Defamations.ToArray(),
            s.ShieldBashTethers.ToArray(), s.ChosenMainTankKnight, s.SanctityClockwise, s.DarkKnightBearing, s.SanctityThordanBearing, s.EyeBearing,
            s.FirstPlungeTarget, s.SecondPlungeTarget, meteors, towers, s.FirstTowers.Select(t => t.Radius).ToArray(), s.BroadSwingRightFirst.ToArray());

    [Test]
    public void EveryNidhoggRollIsRebuilt([Range(0, 40)] int seed)
    {
        var s = new DsrP3NidhoggState(new Rng(seed));
        var copy = DsrP3NidhoggState.FromNetworkReplay(AllRoles.Select(r => s.Lines[r]).ToArray(), AllRoles.Select(r => s.Arrows[r]).ToArray(),
            s.LashFirst.ToArray(), s.TowerSoakers.ToArray())!;
        Assert.That(copy.Lines, Is.EquivalentTo(s.Lines));
        Assert.That(copy.Arrows, Is.EquivalentTo(s.Arrows));
    }

    [Test]
    public void EveryDarkThordanRollIsRebuilt([Range(0, 40)] int seed)
    {
        var w = new DsrP5WrathState(new Rng(seed));
        Assert.That(DsrP5WrathState.FromNetworkReplay(w.DragonBearing, w.MageOnDragonSide, w.Tethered.ToArray(), w.Defamation, w.Divebomb,
            w.Lightning.ToArray(), w.LiquidHeaven, w.Eruptions)?.Plain, Is.EqualTo(w.Plain));
        var d = new DsrP5DeathState(new Rng(seed));
        Assert.That(DsrP5DeathState.FromNetworkReplay(d.WarriorBearing, d.Dooms.ToArray(), d.ThordanBearing, d.EyeBearing, NoSlots)?.Dooms, Is.EqualTo(d.Dooms));
    }

    [Test]
    public void EveryDoubleDragonsRollIsRebuilt([Range(0, 40)] int seed)
    {
        var s = new DsrP6DoubleDragonsState(new Rng(seed));
        Assert.That(DoubleDragons(s, s.VowTarget, s.Stacks.ToArray())?.SecondNidhoggTethers, Is.EqualTo(s.SecondNidhoggTethers));
    }

    [Test]
    public void TheKrChoicesTravelWithTheRollsAndUnknownOnesAreRefused()
    {
        var s = new DsrP6DoubleDragonsState(new Rng(1), new DsrP6DoubleDragonsStateOverrides
        {
            AkhMornRoute = KrAkhMornRoute.Cross,
            SecondWyrmsbreathSpots = KrSecondWyrmsbreath.SouthThreeAndThree,
        });
        var copy = DoubleDragons(s, s.VowTarget, s.Stacks.ToArray())!;
        Assert.That((copy.ChosenAkhMornRoute, copy.ChosenSecondWyrmsbreath), Is.EqualTo((KrAkhMornRoute.Cross, KrSecondWyrmsbreath.SouthThreeAndThree)));
        Assert.That(DoubleDragons(s, s.VowTarget, s.Stacks.ToArray(), route: (KrAkhMornRoute)7), Is.Null);
        Assert.That(DoubleDragons(s, s.VowTarget, s.Stacks.ToArray(), second: (KrSecondWyrmsbreath)7), Is.Null);
    }

    private static DsrP6DoubleDragonsState? DoubleDragons(DsrP6DoubleDragonsState s, PartyRole vow, PartyRole[]? stacks, KrAkhMornRoute? route = null, KrSecondWyrmsbreath? second = null)
        => DsrP6DoubleDragonsState.FromNetworkReplay(s.NidhoggTethers.ToArray(), s.Glow, vow, s.WingsNorth, s.PlumesNear, s.NidhoggDivesEast,
            s.Spreads.ToArray(), stacks, s.HraesvelgrLane, s.SecondSetCorner.X, s.SecondSetCorner.Z, s.HotWing, s.SecondNidhoggTethers.ToArray(),
            s.SecondGlow, s.SecondWingsNorth, s.SecondPlumesNear, s.SecondHotWing, s.NidhoggCauterizesWest,
            route ?? s.ChosenAkhMornRoute, second ?? s.ChosenSecondWyrmsbreath);

    private static readonly int[] NoSlots = Enumerable.Repeat(-1, 8).ToArray();

    [Test]
    public void ARollNoHostCouldHaveDealtIsRefused()
    {
        var knights = new DsrP1KnightsState(new Rng(1));
        var symbols = AllRoles.Select(r => knights.Symbols[r]).ToArray();
        var (first, second) = (knights.FirstSlashTargets.ToArray(), knights.SecondSlashTargets.ToArray());
        var thordan = new DsrP2ThordanState(new Rng(1));
        var bearings = thordan.FirstTowers.Select(t => t.Bearing).ToArray();
        int[] lines = [1, 1, 1, 2, 2, 3, 3, 3];
        var circles = new DiveArrow[8];
        var dragons = new DsrP6DoubleDragonsState(new Rng(1));
        Assert.Multiple(() =>
        {
            Assert.That(DsrP1KnightsState.FromNetworkReplay(null, second, 0f, 90f, symbols, Dimension.Empty), Is.Null, "no prey");
            Assert.That(DsrP1KnightsState.FromNetworkReplay(first, first, 0f, 90f, symbols, Dimension.Empty), Is.Null, "the same prey twice");
            Assert.That(DsrP1KnightsState.FromNetworkReplay(first, second, float.NaN, 90f, symbols, Dimension.Empty), Is.Null, "no bearing");
            Assert.That(DsrP1KnightsState.FromNetworkReplay(first, second, 0f, 90f, new ChainSymbol[8], Dimension.Empty), Is.Null, "eight circles");
            Assert.That(DsrP1KnightsState.FromNetworkReplay(first, second, 0f, 90f, symbols, (Dimension)7), Is.Null, "a third dimension");
            Assert.That(Thordan(thordan, [MainTank, MeleeDpsA], bearings), Is.Null, "meteors on a tank and a DPS");
            Assert.That(Thordan(thordan, null, bearings), Is.Null, "no meteors");
            Assert.That(Thordan(thordan, thordan.MeteorTargets.ToArray(), new float[8]), Is.Null, "every tower north");
            Assert.That(Thordan(thordan, thordan.MeteorTargets.ToArray(), [1f]), Is.Null, "one tower");
            Assert.That(DsrP3NidhoggState.FromNetworkReplay(lines, circles, [true, false], [2, 2, 2, 2]), Is.Not.Null);
            Assert.That(DsrP3NidhoggState.FromNetworkReplay([1, 1, 1, 1, 2, 3, 3, 3], circles, [true, false], [2, 2, 2, 2]), Is.Null, "four firsts");
            Assert.That(DsrP3NidhoggState.FromNetworkReplay(lines, [DiveArrow.Up, .. new DiveArrow[7]], [true, false], [2, 2, 2, 2]), Is.Null, "an up arrow without its down");
            Assert.That(DsrP3NidhoggState.FromNetworkReplay(lines, circles, [true], [2, 2, 2, 2]), Is.Null, "one wheel");
            Assert.That(DsrP3NidhoggState.FromNetworkReplay(lines, circles, [true, false], [0, 2, 2, 4]), Is.Null, "a tower for nobody");
            Assert.That(DsrP5WrathState.FromNetworkReplay(0f, true, [MainTank, OffTank], MainTank, CasterDps, [MainTank, OffTank], RegenHealer, OffTank), Is.Null, "a tethered defamation");
            Assert.That(DsrP5WrathState.FromNetworkReplay(0f, true, [MainTank, OffTank], RegenHealer, CasterDps, [MainTank, OffTank], RegenHealer, OffTank), Is.Null, "Liquid Heaven on the defamation");
            Assert.That(DsrP5DeathState.FromNetworkReplay(0f, [MainTank, OffTank, RegenHealer], 0f, 45f, NoSlots), Is.Null, "three dooms");
            Assert.That(DsrP5DeathState.FromNetworkReplay(0f, [MainTank, OffTank, RegenHealer, CasterDps], 0f, 45f, [3, 3, -1, -1, -1, -1, -1, -1]), Is.Null, "two at one conga spot");
            Assert.That(DsrP5DeathState.FromNetworkReplay(0f, [MainTank, OffTank, RegenHealer, CasterDps], 0f, 45f, [8, -1, -1, -1, -1, -1, -1, -1]), Is.Null, "a ninth conga spot");
            Assert.That(DoubleDragons(dragons, OffTank, dragons.Stacks.ToArray()), Is.Null, "the Vow on a tank");
            Assert.That(DoubleDragons(dragons, dragons.VowTarget, dragons.Spreads.Take(2).ToArray()), Is.Null, "a spread with a stack");
            Assert.That(DsrP7DragonKingState.FromNetworkReplay(new AscalonElement[8], [[0, 1, 2], [2, 0, 1]], OffTank), Is.Not.Null);
            Assert.That(DsrP7DragonKingState.FromNetworkReplay(new AscalonElement[8], [[0, 1, 2], [2, 0, 1]], RegenHealer), Is.Null, "a healer's invuln");
            Assert.That(DsrP7DragonKingState.FromNetworkReplay(new AscalonElement[8], [[0, 1, 2], [2, 0, 0]], OffTank), Is.Null, "two Gigaflares on one spot");
            Assert.That(DsrP7DragonKingState.FromNetworkReplay(new AscalonElement[8], [[0, 1, 2], null!], OffTank), Is.Null, "one Gigaflare order");
            Assert.That(DsrP7DragonKingState.FromNetworkReplay(new AscalonElement[7], [[0, 1, 2], [2, 0, 1]], OffTank), Is.Null, "a missing element");
        });
    }
}
