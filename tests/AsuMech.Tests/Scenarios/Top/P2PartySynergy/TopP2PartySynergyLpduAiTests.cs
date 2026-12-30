using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top;
using AsuMech.Scenarios.Top.P2PartySynergy;
using AsuMech.Tests.Scenarios.Top;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.P2PartySynergy.PlaystationSymbol;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Light parties MT RH M1 R (west) and OT SH M2 C (east), both new norths pinned to N so the AI's
// coordinates are its own, with the eye north. Every run deals the LPDU toolbox example: the west
// party holds both Circles, so R crosses east; the east party holds both Triangles, so M2 crosses
// west.
public class TopP2PartySynergyLpduAiTests
{
    private const float SpreadCheck = 22.5f;
    private const float StackCheck = 33.2f;
    private const float Tolerance = 1f;

    private static readonly int Lpdu = new TopP2PartySynergyScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai.Name == "LPDU")
        .index;

    private static readonly int Kr = TopKrTests.StratOf<TopP2PartySynergyScenario>();

    private static readonly Dictionary<PartyRole, PlaystationSymbol> ToolboxExample = new()
    {
        [MainTank] = Cross,
        [OffTank] = Square,
        [RegenHealer] = Circle,
        [ShieldHealer] = Triangle,
        [MeleeDpsA] = Square,
        [MeleeDpsB] = Triangle,
        [PhysRangedDps] = Circle,
        [CasterDps] = Cross,
    };

    private sealed record Positions(
        IReadOnlyDictionary<PartyRole, Vector2> Spread, IReadOnlyDictionary<PartyRole, Vector2> Stacks);

    [Test]
    public void MidGlitchSpreadsAsInTheToolbox()
    {
        var positions = Deal(GlitchType.Mid, stacks: [MainTank, ShieldHealer]);
        ExpectSpread(positions, GlitchType.Mid,
            westFromEye: [MainTank, MeleeDpsA, RegenHealer, MeleeDpsB],
            eastFromEye: [CasterDps, OffTank, PhysRangedDps, ShieldHealer]);
        ExpectStacks(positions, GlitchType.Mid,
            west: [MainTank, MeleeDpsA, RegenHealer, MeleeDpsB],
            other: [CasterDps, OffTank, PhysRangedDps, ShieldHealer]);
    }

    [Test]
    public void FarGlitchFullyCrossesTheEastParty()
    {
        var positions = Deal(GlitchType.Far, stacks: [MainTank, ShieldHealer]);
        ExpectSpread(positions, GlitchType.Far,
            westFromEye: [MainTank, MeleeDpsA, RegenHealer, MeleeDpsB],
            eastFromEye: [ShieldHealer, PhysRangedDps, OffTank, CasterDps]);
        ExpectStacks(positions, GlitchType.Far,
            west: [MainTank, MeleeDpsA, RegenHealer, MeleeDpsB],
            other: [ShieldHealer, PhysRangedDps, OffTank, CasterDps]);
    }

    // Both stacks west; M2 in the Triangle row is the south-most and swaps with SH, its partner.
    [Test]
    public void SameSideStacksOnMidGlitchSwapTheSouthmostWithItsPartner()
    {
        var positions = Deal(GlitchType.Mid, stacks: [MainTank, MeleeDpsB]);
        ExpectStacks(positions, GlitchType.Mid,
            west: [MainTank, MeleeDpsA, RegenHealer, ShieldHealer],
            other: [CasterDps, OffTank, PhysRangedDps, MeleeDpsB]);
    }

    // Both stacks west in the inner rows; RH (Circle) is the south-most and its partner R stands
    // in the east Square row after the full cross.
    [Test]
    public void SameSideStacksOnFarGlitchFindTheMirroredInnerRowPartner()
    {
        var positions = Deal(GlitchType.Far, stacks: [MeleeDpsA, RegenHealer]);
        ExpectStacks(positions, GlitchType.Far,
            west: [MainTank, MeleeDpsA, PhysRangedDps, MeleeDpsB],
            other: [ShieldHealer, RegenHealer, OffTank, CasterDps]);
    }

    // Both stacks east; OT (Square) stands in the Circle row after the full cross, south of SH in
    // the Cross row, and swaps with M1 in the west Square row.
    [Test]
    public void SameSideStacksOnFarGlitchReadTheSouthmostFromTheCrossedRows()
    {
        var positions = Deal(GlitchType.Far, stacks: [OffTank, ShieldHealer]);
        ExpectStacks(positions, GlitchType.Far,
            west: [MainTank, OffTank, RegenHealer, MeleeDpsB],
            other: [ShieldHealer, PhysRangedDps, MeleeDpsA, CasterDps]);
    }

    // KR rows from the eye are circle, triangle, square, cross; west goes to the earlier in the priority.
    [Test]
    public void KrRowsRunCircleTriangleSquareCrossFromTheEye()
    {
        var mid = Deal(GlitchType.Mid, stacks: [RegenHealer, ShieldHealer], Kr);
        ExpectSpread(mid, GlitchType.Mid,
            westFromEye: [RegenHealer, MeleeDpsB, OffTank, MainTank],
            eastFromEye: [PhysRangedDps, ShieldHealer, MeleeDpsA, CasterDps]);
        var far = Deal(GlitchType.Far, stacks: [RegenHealer, ShieldHealer], Kr);
        ExpectSpread(far, GlitchType.Far,
            westFromEye: [RegenHealer, MeleeDpsB, OffTank, MainTank],
            eastFromEye: [CasterDps, MeleeDpsA, ShieldHealer, PhysRangedDps]);
    }

    [Test]
    public void KrSameSideStacksSwapTheOneNearestTheEye()
    {
        var positions = Deal(GlitchType.Mid, stacks: [RegenHealer, MainTank], Kr);
        ExpectStacks(positions, GlitchType.Mid,
            west: [PhysRangedDps, MeleeDpsB, OffTank, MainTank],
            other: [RegenHealer, ShieldHealer, MeleeDpsA, CasterDps]);
    }

    [Test]
    public void KrStackNearestTheEyeStayingOnItsSideKills()
        => Negative<TopP2PartySynergyScenario>(RegenHealer, Kr)
            .Seed(1)
            .Overrides<TopP2PartySynergyStateOverrides>(o => Pin(o, GlitchType.Mid, [RegenHealer, MainTank]))
            .TeleportAt(33.1f, to: new(-15f, 0f))
            .ShouldKillSomeone(ActionId.Spotlight);

    private static void Pin(TopP2PartySynergyStateOverrides overrides, GlitchType glitch, PartyRole[] stacks)
    {
        overrides.NewNorthA = Direction.N;
        overrides.NewNorthB = Direction.N;
        overrides.Glitch = glitch;
        foreach (var (role, symbol) in ToolboxExample) overrides.Symbol[role] = symbol;
        foreach (var role in stacks) overrides.Stack[role] = true;
    }

    private static Positions Deal(GlitchType glitch, PartyRole[] stacks, int? strat = null)
    {
        var spread = new Dictionary<PartyRole, Vector2>();
        var stacked = new Dictionary<PartyRole, Vector2>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => Pin((TopP2PartySynergyStateOverrides)o, glitch, stacks),
            Probe = p =>
            {
                if (p.Crossed(SpreadCheck)) Capture(p, spread);
                if (p.Crossed(StackCheck)) Capture(p, stacked);
            },
        };
        var run = ScenarioRun.Execute(typeof(TopP2PartySynergyScenario), strat ?? Lpdu, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return new Positions(spread, stacked);
    }

    private static void Capture(ScenarioProbe probe, Dictionary<PartyRole, Vector2> into)
    {
        foreach (var role in PerRole.All)
            if (probe.Member(role) is { } member)
                into[role] = new Vector2(member.Position.X, member.Position.Z);
    }

    private static void ExpectSpread(Positions positions, GlitchType glitch, PartyRole[] westFromEye, PartyRole[] eastFromEye)
    {
        float[] rows = [-16, -5.5f, 5.5f, 16];
        for (var row = 0; row < rows.Length; row++)
        {
            var x = glitch == GlitchType.Far && row is 1 or 2 ? 18f : 11f;
            ExpectAt(positions.Spread, westFromEye[row], new(-x, rows[row]));
            ExpectAt(positions.Spread, eastFromEye[row], new(x, rows[row]));
        }
    }

    private static void ExpectStacks(Positions positions, GlitchType glitch, PartyRole[] west, PartyRole[] other)
    {
        var (westSpot, otherSpot) = glitch == GlitchType.Far
            ? (new Vector2(-19, 0), new Vector2(19, 0))
            : (new Vector2(-15, 0), new Vector2(0, 15));
        foreach (var role in west) ExpectAt(positions.Stacks, role, westSpot);
        foreach (var role in other) ExpectAt(positions.Stacks, role, otherSpot);
    }

    private static void ExpectAt(IReadOnlyDictionary<PartyRole, Vector2> positions, PartyRole role, Vector2 expected)
    {
        Assert.That(positions.ContainsKey(role), Is.True, $"{role} was not captured.");
        var actual = positions[role];
        Assert.That(Vector2.Distance(actual, expected), Is.LessThan(Tolerance),
            $"{role} stood at ({actual.X:F1},{actual.Y:F1}), expected ({expected.X:F1},{expected.Y:F1}).");
    }
}
