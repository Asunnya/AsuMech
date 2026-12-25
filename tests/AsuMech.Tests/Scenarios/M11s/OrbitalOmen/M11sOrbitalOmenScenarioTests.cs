using System.Numerics;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M11s.OrbitalOmen;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.M11s.M11sConstants;
using static AsuMech.Tests.NegativeRun;
using Scenario = AsuMech.Scenarios.M11s.OrbitalOmen.M11sOrbitalOmenScenario;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
public class M11sOrbitalOmenScenarioTests
{
    private static readonly Vector2 InTheSecondLine = new(3.2f, -3.6f);

    [Test]
    public void EveryLineOrderRollsBothPortalsAsPermutations()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var state = new M11sOrbitalOmenState(new Rng(seed));
            Assert.That(state.NorthLines, Is.EquivalentTo(M11sOrbitalOmenState.Offsets));
            Assert.That(state.EastLines, Is.EquivalentTo(M11sOrbitalOmenState.Offsets));
        }
    }

    [Test]
    public void TheSecondPairAlwaysCrossesNextToTheBoss()
    {
        foreach (var pattern in M11sOrbitalOmenState.Patterns)
            Assert.That((Math.Abs(pattern[1].North), Math.Abs(pattern[1].East)), Is.EqualTo((5, 5)));
    }

    [TestCaseSource(nameof(PatternIndices))]
    public void EveryPatternIsClearedWithoutAHit(int pattern)
        => Negative<Scenario>(MeleeDpsA)
            .Overrides<M11sOrbitalOmenStateOverrides>(o => o.Pattern = pattern)
            .TeleportAt(Scenario.LineAt[1] - 0.5f, to: InTheSecondLine)
            .At(Scenario.PairCastAt[^1] + Scenario.PairResolves + 0.8f, p =>
            {
                foreach (var role in Enum.GetValues<AsuMech.Core.Game.Party.PartyRole>())
                    Assert.That(p.Member(role)!.HasStatus(StatusId.DamageDown), Is.False, $"{role} took a portal line or a cone");
            })
            .ShouldKill(ActionId.GreatWallOfFireLine, MeleeDpsA);

    private static IEnumerable<int> PatternIndices() => Enumerable.Range(0, M11sOrbitalOmenState.Patterns.Length);

    // The main tank stepping into the second line is the run's death; everyone else must come out
    // of Orbital Omen and Fire and Fury untouched.
    [TestCaseSource(nameof(Seeds))]
    public void TheStratDodgesEveryPortalLineAndCone(int seed)
        => Negative<Scenario>(MainTank)
            .Seed(seed)
            .TeleportAt(Scenario.LineAt[1] - 0.5f, to: InTheSecondLine)
            .At(Scenario.PairCastAt[^1] + Scenario.PairResolves + 0.8f, p =>
            {
                foreach (var role in Enum.GetValues<AsuMech.Core.Game.Party.PartyRole>().Where(r => r != MainTank))
                    Assert.That(p.Member(role)!.HasStatus(StatusId.DamageDown), Is.False, $"{role} took a portal line or a cone");
            })
            .ShouldKill(ActionId.GreatWallOfFireLine, MainTank);

    private static IEnumerable<int> Seeds() => Enumerable.Range(0, 40);

    private static readonly Vector2 OutOfBothLines = new(-6f, 6f);

    // The debuff goes to the front of each line alone, though both tanks share it.
    [Test]
    public void OnlyTheTankInFrontOfEachLineTakesTheDebuff()
    {
        var debuffed = new Dictionary<int, List<AsuMech.Core.Game.Party.PartyRole>>();
        var run = ScenarioRun.Execute(typeof(Scenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                for (var line = 0; line < Scenario.LineAt.Length; line++)
                    if (p.Crossed(Scenario.LineAt[line] + 1f))
                        debuffed[line] = new[] { MainTank, OffTank }.Where(r => p.Member(r)!.HasStatus(StatusId.FireResistanceDownII)).ToList();
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(debuffed[0], Is.EqualTo(new[] { MainTank }));
        Assert.That(debuffed[1], Is.EquivalentTo(new[] { MainTank, OffTank }));
    }

    [Test]
    public void ALineTakenAloneKillsTheTank()
        => Negative<Scenario>(OffTank)
            .TeleportAt(Scenario.LineAt[0] - 0.5f, to: OutOfBothLines)
            .ShouldKill(ActionId.GreatWallOfFireLine, MainTank);

    [Test]
    public void StayingInFrontForTheSecondLineKills()
        => Negative<Scenario>(MainTank)
            .TeleportAt(Scenario.LineAt[1] - 0.5f, to: new Vector2(2.5f, -2.5f))
            .ShouldKill(ActionId.GreatWallOfFireLine, MainTank);

    [Test]
    public void AnInvulnTakesALineAlone()
    {
        var alive = false;
        ScenarioRun.Execute(typeof(Scenario), 0, 1, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = OffTank,
            Takeovers = [new Takeover(Scenario.LineAt[0] - 0.5f, OutOfBothLines)],
            StopAt = Scenario.LineAt[0] + 2f,
            Probe = p =>
            {
                if (p.Crossed(Scenario.LineAt[0] - 1f)) p.Member(MainTank)!.AddStatus(Superbolide, 10f);
                if (p.Crossed(Scenario.LineAt[0] + 1.5f)) alive = p.Member(MainTank)!.IsAlive();
            },
        });
        Assert.That(alive, Is.True);
    }

    private const ushort Superbolide = 1836;

    [Test]
    public void APlayerInTheFirstLineDies()
        => Negative<Scenario>(RegenHealer)
            .TeleportAt(Scenario.LineAt[0] - 0.5f, to: new Vector2(0f, -3f))
            .ShouldKill(ActionId.GreatWallOfFireLine, RegenHealer);

    [Test]
    public void TheWallExplodesWhereTheFirstLineWent()
        => Negative<Scenario>(MeleeDpsA)
            .TeleportAt(Scenario.WallExplodesCastAt[0] + 1f, to: new Vector2(0f, -12f))
            .ShouldKill(ActionId.WallExplosion, MeleeDpsA);

    [Test]
    public void StayingOnTheFlankTakesALine()
        => Negative<Scenario>(MeleeDpsA)
            .FreezeAt(Scenario.FuryCastAt + Scenario.FuryResolves)
            .At(Scenario.PairCastAt[^1] + Scenario.PairResolves + 0.8f, p => Assert.That(p.Member(MeleeDpsA)!.HasStatus(StatusId.DamageDown), Is.True))
            .MoveBotAt(Scenario.LineAt[1] - 0.5f, MainTank, InTheSecondLine)
            .ShouldKill(ActionId.GreatWallOfFireLine, MainTank);
}

public class M11sOrbitalOmenFacingTests
{
    private static SimEnemy Tyrant(ScenarioProbe p)
        => p.World.Children.OfType<SimEnemy>().First(e => e.SpawnConfig.BNpcBaseId == BNpcBaseId.Tyrant);

    private static float RotationAtFury(int seed, ScenarioRunOptions options)
    {
        var rotation = float.NaN;
        var run = ScenarioRun.Execute(typeof(Scenario), 0, seed, options with
        {
            StopAt = Scenario.FuryCastAt + 0.5f,
            Probe = p =>
            {
                if (p.Crossed(Scenario.FuryCastAt + 0.05f)) rotation = Tyrant(p).Rotation;
            },
        });
        Assert.That(run.Failure, Is.Null);
        return rotation;
    }

    private static float Off(float rotation, float heading)
        => MathF.Abs(MathF.IEEERemainder(rotation - heading, 2f * MathF.PI));

    [TestCaseSource(nameof(Seeds))]
    public void TheMainTankHoldsTheBossNorthForFireAndFury(int seed)
        => Assert.That(Off(RotationAtFury(seed, new ScenarioRunOptions()), MathF.PI), Is.LessThan(0.1f));

    [Test]
    public void AMainTankLeftNorthwestTurnsFireAndFury()
    {
        var rotation = RotationAtFury(1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Takeovers = [new Takeover(Scenario.WallExplodesCastAt[0] + Scenario.WallExplosionResolves + 1f, new Vector2(-4.5f, -4.5f))],
        });
        Assert.That(Off(rotation, -3f * MathF.PI / 4f), Is.LessThan(0.1f));
    }

    private static IEnumerable<int> Seeds() => Enumerable.Range(0, 8);
}
