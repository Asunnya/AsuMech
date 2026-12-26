using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;

namespace AsuMech.Tests;

public class FruP4UsurperAndOracleStateTests
{
    private static readonly Dictionary<string, Action<FruP4UsurperAndOracleStateOverrides>> Pins = new()
    {
        ["UsurperNorth"] = o => o.UsurperNorth = true,
        ["LightPartyAkhMorn"] = o => o.LightPartyAkhMorn = true,
        ["EastWing"] = o => o.EastWing = true,
        ["Shape"] = o => o.Shape = 1,
        ["SpiritTakerTarget"] = o => o.SpiritTakerTarget = PartyRole.OffTank,
        ["SlowNorthwest"] = o => o.SlowNorthwest = true,
        ["Corner"] = o => o.Corner = CrystallizeCorner.SE,
        ["Quietus"] = o => o.Quietus = [PartyRole.MainTank, PartyRole.OffTank, PartyRole.CasterDps],
        ["CrystallizeSpiritTakerTarget"] = o => o.CrystallizeSpiritTakerTarget = PartyRole.OffTank,
    };

    private static IEnumerable<string> PinNames => Pins.Keys;

    [TestCaseSource(nameof(PinNames))]
    public void APinLeavesTheSeedsOtherRollsAlone(string pin)
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var (free, pinned) = (Rolls(seed, _ => { }), Rolls(seed, Pins[pin]));
            foreach (var (name, value) in free)
                if (name != pin) Assert.That(pinned[name], Is.EqualTo(value), $"{name}, seed {seed}");
        }
    }

    [Test]
    public void TheUsurperComesBackOnEitherSideInEveryPracticeThatShowsHer(
        [Values(FruP4Practice.WholePhase, FruP4Practice.Materialization, FruP4Practice.DarklitDragonsong)] FruP4Practice practice)
        => Assert.That(Enumerable.Range(0, 40).Select(seed => State(seed, o => o.Practice = practice).UsurperNorth).Distinct().Count(), Is.EqualTo(2));

    [Test]
    public void DarklitDragonsongPlaysFromTheSideSheCameBackOn()
        => Assert.That(Enumerable.Range(0, 40).Select(seed => State(seed, _ => { })), Has.All.Matches<FruP4UsurperAndOracleState>(s => s.DarklitDragonsong!.UsurperNorth == s.UsurperNorth));

    private static FruP4UsurperAndOracleState State(int seed, Action<FruP4UsurperAndOracleStateOverrides> set)
    {
        var overrides = new FruP4UsurperAndOracleStateOverrides();
        set(overrides);
        return new FruP4UsurperAndOracleState(new Rng(seed), PartyRole.MainTank, overrides);
    }

    private static Dictionary<string, string> Rolls(int seed, Action<FruP4UsurperAndOracleStateOverrides> set)
    {
        var state = State(seed, set);
        var (darklit, crystallize) = (state.DarklitDragonsong!, state.CrystallizeTime!);
        return new()
        {
            ["UsurperNorth"] = $"{state.UsurperNorth}",
            ["EastWing"] = $"{darklit.EastWing}",
            ["ChainedTankAndHealer"] = string.Join(" ", darklit.LineupOrder.Take(4).Where(r => !r.IsDps()).Order()),
            ["SpiritTakerTarget"] = $"{darklit.SpiritTakerTarget}",
            ["Debuffs"] = string.Join(" ", Enum.GetValues<PartyRole>().Select(crystallize.Debuff)),
            ["SlowNorthwest"] = $"{crystallize.SlowNorthwest}",
            ["Corner"] = $"{crystallize.Corner}",
            ["Quietus"] = string.Join(" ", crystallize.Quietus),
            ["CrystallizeSpiritTakerTarget"] = $"{crystallize.SpiritTakerTarget}",
        };
    }
}
