using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Dsr;
using AsuMech.Scenarios.Dsr.P1Knights;
using AsuMech.Scenarios.Dsr.P5Death;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;
using Scenario = AsuMech.Scenarios.Dsr.P5Death.DsrP5DeathScenario;

namespace AsuMech.Tests;

public class DsrP5KrAiTests
{
    private const float D = Scenario.Death;

    private static void Pinned(DsrP5DeathStateOverrides o)
    {
        o.WarriorBearing = 0f;
        o.Dooms = [MainTank, ShieldHealer, MeleeDpsB, CasterDps];
        o.ThordanBearing = 90f;
        o.EyeBearing = 225f;
    }

    [Test]
    public void TheLineRunsInRoleOrderAndTheDoomsStepSouth()
    {
        var at = DsrKr.At<Scenario>(1, [D + 11.5f, D + 13.3f], o => Pinned((DsrP5DeathStateOverrides)o));
        Assert.Multiple(() =>
        {
            Assert.That(PerRole.All.OrderBy(r => at[D + 11.5f][r].X), Is.EqualTo(Enum.GetValues<PartyRole>()));
            PartyRole[] dooms = [MainTank, ShieldHealer, MeleeDpsB, CasterDps];
            Assert.That(dooms.Min(r => at[D + 13.3f][r].Y), Is.GreaterThan(PerRole.All.Except(dooms).Max(r => at[D + 13.3f][r].Y)));
        });
    }

    // With the warrior north: triangle north-west, square north-east, the circles west and east in line order.
    [Test]
    public void DoomsStandByTheirSymbol([Values(1, 2, 3)] int seed, [Values] bool firstDoomSquare)
    {
        void Pin(DsrP5DeathStateOverrides o)
        {
            Pinned(o);
            o.FirstDoomSquare = firstDoomSquare;
        }

        var at = DsrKr.At<Scenario>(seed, [Scenario.SymbolsMarked, Scenario.Knockback - 0.2f], o => Pin((DsrP5DeathStateOverrides)o));
        var overrides = new DsrP5DeathStateOverrides();
        Pin(overrides);
        var state = new DsrP5DeathState(new Rng(seed), overrides);
        state.HandOutSymbols(at[Scenario.SymbolsMarked].ToDictionary(kv => kv.Key, kv => kv.Value.Length()));
        var expected = new Dictionary<PartyRole, float>();
        foreach (var doom in state.Dooms.Order())
            expected[doom] = state.Symbols[doom] switch
            {
                ChainSymbol.Triangle => 315f,
                ChainSymbol.Square => 45f,
                _ => expected.ContainsValue(270f) ? 90f : 270f,
            };
        Assert.Multiple(() =>
        {
            Assert.That(expected.Values, Is.EquivalentTo(new[] { 315f, 45f, 270f, 90f }));
            foreach (var (doom, bearing) in expected)
                Assert.That(DsrKr.Between(DsrKr.Bearing(at[Scenario.Knockback - 0.2f][doom]), bearing), Is.LessThan(12f), $"{doom}, {state.Symbols[doom]}");
        });
    }

    // Faces away from Thordan and the eye, so the gazes leave the death to the flames.
    [Test]
    public void ADoomStayingInTheMiddleOverlapsTheOthersHeavensflame()
        => Negative<Scenario>(MeleeDpsB, DsrKr.Index<Scenario>())
            .Overrides<DsrP5DeathStateOverrides>(Pinned)
            .TeleportAt(D + 33f, to: new Vector2(0f, 3f), facing: MathF.Atan2(-0.4f, -0.9f))
            .ShouldKillSomeone(ActionId.HeavensflameHit);
}
