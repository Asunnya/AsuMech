using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2LightRampant;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Light Rampant links its six chained players from where they stand as the chains go on: from the
// one nearest a hammer target, each to the nearest one not yet linked, the last back to the first.
public class FruP2LightRampantChainTests
{
    private const float ChainsGoOnAt = 8.75f;
    private const float ReadChainsAt = ChainsGoOnAt + 0.15f;

    private static readonly int Conga = StratIndex(ai => ai.Name == FruP2LightRampantAi.Layout.Conga.Name);
    private static readonly int Jp = StratIndex(ai => ai is FruP2LightRampantJpAi);

    // A conga ring with MT and R marked, RH two yalms east of its spot and OT a little in. Beside MT
    // the loop starts at SH, runs to RH and then across to OT; beside R it starts at C and keeps to
    // the ring.
    private static readonly Dictionary<PartyRole, Vector2> CrossedConga = new()
    {
        [MainTank] = new(1.16f, -6.97f),
        [OffTank] = new(5.00f, -5.75f),
        [RegenHealer] = new(-4.65f, -4.68f),
        [ShieldHealer] = new(-1.93f, -6.97f),
        [PhysRangedDps] = new(-7.76f, 1.88f),
        [CasterDps] = new(-3.21f, 7.16f),
        [MeleeDpsA] = new(2.30f, 7.77f),
        [MeleeDpsB] = new(5.25f, 5.36f),
    };

    [TestCase(MainTank, new[] { ShieldHealer, RegenHealer, OffTank, MeleeDpsB, MeleeDpsA, CasterDps })]
    [TestCase(PhysRangedDps, new[] { CasterDps, MeleeDpsA, MeleeDpsB, OffTank, ShieldHealer, RegenHealer })]
    public void ChainsLinkEachToTheNearestNotYetLinked(PartyRole startsBeside, PartyRole[] loop)
    {
        var chains = Chains(Conga, [MainTank, PhysRangedDps], startsBeside, run => run with
        {
            Takeovers = CrossedConga.Select(spot => new Takeover(8.5f, spot.Value, Bot: spot.Key)).ToList(),
        });
        Assert.That(chains, Is.EquivalentTo(Loop(loop)));
    }

    [Test]
    public void ALoopCrossingTheCongaSnapsOnTheTowers()
    {
        var run = Negative<FruP2LightRampantScenario>(RegenHealer, Conga)
            .Overrides<FruP2LightRampantStateOverrides>(o => Mark(o, [MainTank, PhysRangedDps], MainTank));
        foreach (var (role, spot) in CrossedConga)
            run = run.MoveBotAt(8.5f, role, spot);
        run.ShouldKill(ActionId.RefulgentFate, PerRole.All);
    }

    private static readonly PartyRole[] CongaClockwise =
        [RegenHealer, ShieldHealer, MainTank, OffTank, MeleeDpsB, MeleeDpsA, CasterDps, PhysRangedDps];

    private static IEnumerable<TestCaseData> EveryHammerPairAndStart()
    {
        foreach (var (strat, name, ring) in new[] { (Conga, "NA", CongaClockwise), (Jp, "JP", new FruP2LightRampantJpAi().ClockwiseRing.ToArray()) })
        foreach (var (a, b) in PerRole.All.SelectMany(a => PerRole.All.Where(b => a < b).Select(b => (a, b))))
        foreach (var beside in new[] { a, b })
            yield return new TestCaseData(strat, new[] { a, b }, beside, ring.Except([a, b]).ToArray())
                .SetName($"{name}, {a} and {b} marked, from beside {beside}");
    }

    [TestCaseSource(nameof(EveryHammerPairAndStart))]
    public void BotsOnTheirSpotsChainTheStratsRing(int strat, PartyRole[] hammers, PartyRole startsBeside, PartyRole[] ring)
        => Assert.That(Chains(strat, hammers, startsBeside), Is.EquivalentTo(Loop(ring)));

    private static IEnumerable<TestCaseData> Swaps()
    {
        foreach (var (strat, name) in new[] { (Conga, "NA"), (Jp, "JP") })
        foreach (var hammers in new PartyRole[][] { [PhysRangedDps, RegenHealer], [MainTank, CasterDps], [OffTank, MeleeDpsA], [ShieldHealer, MeleeDpsB] })
        {
            var unmarked = PerRole.All.Except(hammers).ToArray();
            foreach (var (a, b) in new[] { (unmarked[0], unmarked[3]), (unmarked[1], unmarked[5]) })
                yield return new TestCaseData(strat, hammers, a, b).SetName($"{name}, {hammers[0]} and {hammers[1]} marked, {a} and {b} swap");
        }
    }

    [TestCaseSource(nameof(Swaps))]
    public void ChainsBelongToThePlacesNotTheRoles(int strat, PartyRole[] hammers, PartyRole a, PartyRole b)
    {
        var where = Chains(strat, hammers, hammers[0]);
        var swapped = Chains(strat, hammers, hammers[0], run => run with { Probe = Swap(a, b, at: 8.6f) });
        Assert.That(swapped, Is.EquivalentTo(Relabel(where, a, b)));
    }

    [Test]
    public void ChainsTakeThePlacesHeldAsTheyGoOn()
    {
        PartyRole[] hammers = [PhysRangedDps, RegenHealer];
        var onTheirSpots = Chains(Conga, hammers, RegenHealer);
        var swappedJustBefore = Chains(Conga, hammers, RegenHealer, run => run with { Probe = Swap(ShieldHealer, MeleeDpsA, at: 8.7f) });
        var swappedBackInTime = Chains(Conga, hammers, RegenHealer, run => run with
        {
            Probe = Swap(ShieldHealer, MeleeDpsA, at: 8.3f) + Swap(ShieldHealer, MeleeDpsA, at: 8.6f),
        });
        var swappedJustAfter = Chains(Conga, hammers, RegenHealer, run => run with { Probe = Swap(ShieldHealer, MeleeDpsA, at: 8.8f) });
        Assert.Multiple(() =>
        {
            Assert.That(swappedJustBefore, Is.EquivalentTo(Relabel(onTheirSpots, ShieldHealer, MeleeDpsA)), "swapped at 8.7");
            Assert.That(swappedBackInTime, Is.EquivalentTo(onTheirSpots), "swapped at 8.3, back at 8.6");
            Assert.That(swappedJustAfter, Is.EquivalentTo(onTheirSpots), "swapped at 8.8");
        });
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    public void WeightOfLightLandsOnTwoNeighboursOfTheLoopOnTheirSpots(int weightSlot)
    {
        var (chains, weights) = ChainsAndWeights(Conga, [PhysRangedDps, RegenHealer], RegenHealer, o => o.WeightSlot = weightSlot);
        Assert.That(weights, Has.Count.EqualTo(2));
        Assert.That(chains, Does.Contain(Link(weights[0], weights[1])));
    }

    [Test]
    public void WeightOfLightFollowsTheLoopWhenTheRingIsBroken()
    {
        var (chains, weights) = ChainsAndWeights(Conga, [PhysRangedDps, RegenHealer], RegenHealer, o => o.WeightSlot = 2,
            Swap(ShieldHealer, OffTank, at: 8.6f));
        Assert.That(weights, Has.Count.EqualTo(2));
        Assert.That(weights, Does.Contain(ShieldHealer));
        Assert.That(chains, Does.Not.Contain(Link(ShieldHealer, CasterDps)), "SH and C stood apart");
        Assert.That(chains, Does.Contain(Link(weights[0], weights[1])));
    }

    private static int StratIndex(Func<IScenarioAi, bool> strat) => new FruP2LightRampantScenario().AiStrats
        .Select((ai, index) => (ai, index)).Single(s => strat(s.ai)).index;

    private static void Mark(FruP2LightRampantStateOverrides o, PartyRole[] hammers, PartyRole startsBeside)
    {
        foreach (var role in PerRole.All)
            o.Duty[role] = hammers.Contains(role) ? LightRampantDuty.Bait : LightRampantDuty.Tether;
        o.ChainStartsBeside = startsBeside;
    }

    private static Action<ScenarioProbe> Swap(PartyRole a, PartyRole b, float at) => p =>
    {
        if (!p.Crossed(at) || p.Member(a) is not { } first || p.Member(b) is not { } second) return;
        var (spotA, spotB) = (first.Position, second.Position);
        first.StopMoving();
        second.StopMoving();
        first.SetPosition(spotB);
        second.SetPosition(spotA);
    };

    private static List<(PartyRole, PartyRole)> Chains(int strat, PartyRole[] hammers, PartyRole startsBeside,
        Func<ScenarioRunOptions, ScenarioRunOptions>? tweak = null)
    {
        List<(PartyRole, PartyRole)>? chains = null;
        var options = new ScenarioRunOptions
        {
            PlayerRole = PerRole.All.Except(hammers).Last(),
            StopAt = ReadChainsAt + 0.05f,
            WriteArtifactsOnFailure = false,
            Overrides = o => Mark((FruP2LightRampantStateOverrides)o, hammers, startsBeside),
        };
        options = tweak?.Invoke(options) ?? options;
        var probe = options.Probe;
        options = options with
        {
            Probe = p =>
            {
                probe?.Invoke(p);
                if (p.Crossed(ReadChainsAt)) chains = ChainsOnTheField(p);
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP2LightRampantScenario), strat, 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(chains, Is.Not.Null, "no chains read");
        return chains!;
    }

    private static (List<(PartyRole, PartyRole)> Chains, List<PartyRole> Weights) ChainsAndWeights(int strat, PartyRole[] hammers,
        PartyRole startsBeside, Action<FruP2LightRampantStateOverrides> tweak, Action<ScenarioProbe>? probe = null)
    {
        List<(PartyRole, PartyRole)>? chains = null;
        List<PartyRole>? weights = null;
        var run = ScenarioRun.Execute(typeof(FruP2LightRampantScenario), strat, 1, new ScenarioRunOptions
        {
            PlayerRole = PerRole.All.Except(hammers).Last(),
            StopAt = ReadChainsAt + 0.05f,
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                Mark((FruP2LightRampantStateOverrides)o, hammers, startsBeside);
                tweak((FruP2LightRampantStateOverrides)o);
            },
            Probe = p =>
            {
                probe?.Invoke(p);
                if (!p.Crossed(ReadChainsAt)) return;
                chains = ChainsOnTheField(p);
                weights = PerRole.All.Where(r => p.Member(r)?.FindStatus(StatusId.WeightOfLight) is not null).ToList();
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(chains, Is.Not.Null, "no chains read");
        return (chains!, weights!);
    }

    private static List<(PartyRole, PartyRole)> ChainsOnTheField(ScenarioProbe p)
        => p.World.Children.OfType<SimTether>()
            .Where(t => t.IsActive && t.TetherId == TetherId.ChainsOfEverlastingLight)
            .Select(t => Link(((ISimPartyMember)t.A!).Role, ((ISimPartyMember)t.B!).Role))
            .ToList();

    private static (PartyRole, PartyRole) Link(PartyRole a, PartyRole b) => a < b ? (a, b) : (b, a);

    private static List<(PartyRole, PartyRole)> Loop(PartyRole[] order)
        => order.Select((role, i) => Link(role, order[(i + 1) % order.Length])).ToList();

    private static List<(PartyRole, PartyRole)> Relabel(IEnumerable<(PartyRole, PartyRole)> links, PartyRole a, PartyRole b)
    {
        PartyRole Swapped(PartyRole r) => r == a ? b : r == b ? a : r;
        return links.Select(l => Link(Swapped(l.Item1), Swapped(l.Item2))).ToList();
    }
}
