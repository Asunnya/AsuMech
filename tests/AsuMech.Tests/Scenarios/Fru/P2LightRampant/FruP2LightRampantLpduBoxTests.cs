using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2LightRampant;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// The LPDU box: the chained supports in a row north of the boss, west to east H1 H2 MT OT, and the
// chained DPS in a row south, west to east R1 R2 M1 M2. With both hammers on DPS the OT fills the
// east end of the south row; with both on supports R1 fills the west end of the north row. From
// the box the north-west and north-east corners cross to each other's towers, north and south
// cross, and the two south corners go straight out.
public class FruP2LightRampantLpduBoxTests
{
    private const float BoxedAt = 11.1f;
    private const float InTowersAt = 15.6f;
    private const float BoxHalfSize = 4.4f;

    private static readonly int Lpdu = new FruP2LightRampantScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai.Name == FruP2LightRampantAi.Layout.Lpdu.Name)
        .index;

    private static readonly Vector2 NorthWestTower = new(-8 * MathF.Sqrt(3), -8);
    private static readonly Vector2 NorthTower = new(0, -16);
    private static readonly Vector2 NorthEastTower = new(8 * MathF.Sqrt(3), -8);
    private static readonly Vector2 SouthWestTower = new(-8 * MathF.Sqrt(3), 8);
    private static readonly Vector2 SouthTower = new(0, 16);
    private static readonly Vector2 SouthEastTower = new(8 * MathF.Sqrt(3), 8);

    private static IEnumerable<TestCaseData> EveryHammerPair()
        => PerRole.All.SelectMany(a => PerRole.All.Where(b => a < b).Select(b => (a, b)))
            .Select(pair => new TestCaseData(pair.a, pair.b).SetName($"LPDU box, {pair.a} and {pair.b} marked"));

    [TestCaseSource(nameof(EveryHammerPair))]
    public void TheChainedBoxUpInTheirRowsThenCrossToTheirTowers(PartyRole firstHammer, PartyRole secondHammer)
    {
        PartyRole[] hammers = [firstHammer, secondHammer];
        var (northRow, southRow) = RowsWestToEast(hammers);
        var (boxed, inTowers) = Capture(hammers);
        Assert.Multiple(() =>
        {
            for (var column = 0; column < 3; column++)
            {
                var x = (column - 1) * BoxHalfSize;
                Expect(boxed, northRow[column], new Vector2(x, -BoxHalfSize), 0.6f, "box");
                Expect(boxed, southRow[column], new Vector2(x, BoxHalfSize), 0.6f, "box");
            }
            ExpectInTower(inTowers, northRow[0], NorthEastTower);
            ExpectInTower(inTowers, northRow[1], SouthTower);
            ExpectInTower(inTowers, northRow[2], NorthWestTower);
            ExpectInTower(inTowers, southRow[0], SouthWestTower);
            ExpectInTower(inTowers, southRow[1], NorthTower);
            ExpectInTower(inTowers, southRow[2], SouthEastTower);
        });
    }

    private static (List<PartyRole> North, List<PartyRole> South) RowsWestToEast(PartyRole[] hammers)
    {
        var north = new[] { RegenHealer, ShieldHealer, MainTank, OffTank }.Except(hammers).ToList();
        var south = new[] { PhysRangedDps, CasterDps, MeleeDpsA, MeleeDpsB }.Except(hammers).ToList();
        if (north.Count == 4)
        {
            north.Remove(OffTank);
            south.Add(OffTank);
        }
        if (south.Count == 4)
        {
            south.Remove(PhysRangedDps);
            north.Insert(0, PhysRangedDps);
        }
        return (north, south);
    }

    private static void Expect(Dictionary<PartyRole, Vector3> positions, PartyRole role, Vector2 spot, float within, string what)
    {
        var p = new Vector2(positions[role].X, positions[role].Z);
        Assert.That(Vector2.Distance(p, spot), Is.LessThan(within), $"{role} {what} at ({p.X:F2}, {p.Y:F2}), expected ({spot.X:F2}, {spot.Y:F2})");
    }

    private static void ExpectInTower(Dictionary<PartyRole, Vector3> positions, PartyRole role, Vector2 tower)
        => Expect(positions, role, tower, FruP2LightRampantState.TowerRadius, "tower");

    private static (Dictionary<PartyRole, Vector3> Boxed, Dictionary<PartyRole, Vector3> InTowers) Capture(PartyRole[] hammers)
    {
        var boxed = new Dictionary<PartyRole, Vector3>();
        var inTowers = new Dictionary<PartyRole, Vector3>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = PerRole.All.Except(hammers).Last(),
            StopAt = InTowersAt + 0.05f,
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                foreach (var role in PerRole.All)
                    ((FruP2LightRampantStateOverrides)o).Duty[role] = hammers.Contains(role) ? LightRampantDuty.Bait : LightRampantDuty.Tether;
            },
            Probe = p =>
            {
                var into = p.Crossed(BoxedAt) ? boxed : p.Crossed(InTowersAt) ? inTowers : null;
                if (into is null) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member)
                        into[role] = member.Position;
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP2LightRampantScenario), Lpdu, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return (boxed, inTowers);
    }
}
