using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Uwu.PrimalRoulette;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Uwu.UwuConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Order indices follow PrimalRouletteState.Orders; the first primal starts at 51.37s.
public class PrimalRouletteScenarioTests
{
    private const int IfritTitanGaruda = 0;
    private const int TitanIfritGaruda = 1;
    private const int GarudaIfritTitan = 2;
    private const float FirstRoulette = 51.37f;

    [Test]
    public void StayingOnTwoDiesToIfritsDash()
        => Negative<PrimalRouletteScenario>(MeleeDpsA)
            .Overrides<PrimalRouletteStateOverrides>(o => o.Order = IfritTitanGaruda)
            .TeleportAt(FirstRoulette + 6.5f, to: PrimalRouletteAi.North)
            .ShouldKill(ActionId.CrimsonCyclone, MeleeDpsA);

    [Test]
    public void StayingInTheStackDiesToTheFirstWeights()
        => Negative<PrimalRouletteScenario>(RegenHealer)
            .Overrides<PrimalRouletteStateOverrides>(o => o.Order = TitanIfritGaruda)
            .TeleportAt(FirstRoulette + 4.2f, to: PrimalRouletteAi.North)
            .ShouldKill(ActionId.WeightOfTheLand, RegenHealer);

    [Test]
    public void StandingUnderGarudaDiesToWickedWheel()
        => Negative<PrimalRouletteScenario>(PhysRangedDps)
            .Overrides<PrimalRouletteStateOverrides>(o => o.Order = GarudaIfritTitan)
            .TeleportAt(FirstRoulette + 7f, to: new Vector2(0f, -3f))
            .ShouldKill(ActionId.WickedWheelAwaken, PhysRangedDps);

    [Test]
    public void StayingOnTheWheelEdgeDiesToWickedTornado()
        => Negative<PrimalRouletteScenario>(OffTank)
            .Overrides<PrimalRouletteStateOverrides>(o => o.Order = GarudaIfritTitan)
            .TeleportAt(FirstRoulette + 10.8f, to: new Vector2(0f, -10.5f))
            .ShouldKill(ActionId.WickedTornado, OffTank);

    [Test]
    public void NotLeavingAfterGarudaJumpsDiesToFeatherRain()
        => Negative<PrimalRouletteScenario>(CasterDps)
            .Overrides<PrimalRouletteStateOverrides>(o => o.Order = GarudaIfritTitan)
            .TeleportAt(FirstRoulette + 22.62f, to: new Vector2(0f, -3.5f))
            .ShouldKill(ActionId.FeatherRain, CasterDps);

    [Test]
    public void TheBotsBurstOneOrbOfEveryPairBeforeTheyFuse()
    {
        var orbsLeft = -1;
        var run = ScenarioRun.Execute(typeof(PrimalRouletteScenario), 0, 11, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = probe =>
            {
                if (probe.Crossed(36.6f))
                    orbsLeft = probe.World.Children.OfType<SimEnemy>().Count(e => e.IsActive && e.SpawnConfig.BNpcBaseId == BNpcBaseId.Ultimaplasm);
            },
        });
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(orbsLeft, Is.EqualTo(0));
    }

    // A player on the main tank presses their own.
    [TestCase(0, MeleeDpsA, 0, 0)]
    [TestCase(1, MeleeDpsA, 1, 0)]
    [TestCase(1, MainTank, 1, 1)]
    [TestCase(2, MeleeDpsA, 1, 0)]
    public void OnlyLpduAndKrHaveALimitBreakForTheOrbsAndTheMainTankBotSpendsIt(int strat, PartyRole player, int barsAtTheBoom, int barsAtTheOrbs)
    {
        var atTheBoom = -1;
        var atTheOrbs = -1;
        var run = ScenarioRun.Execute(typeof(PrimalRouletteScenario), strat, 11, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 31f,
            UserActionsEnabled = true,
            Probe = probe =>
            {
                if (probe.Crossed(28.07f)) atTheBoom = probe.World.Party.LimitBreak.FilledBars;
                if (probe.Crossed(30.06f)) atTheOrbs = probe.World.Party.LimitBreak.FilledBars;
            },
        });
        Assert.That(run.Deaths, Is.Empty);
        Assert.That((atTheBoom, atTheOrbs), Is.EqualTo((barsAtTheBoom, barsAtTheOrbs)));
    }

    private const int Kr = 2;

    [Test]
    public void KrBurstsTheOrbsFromFourCorners()
    {
        var corners = new Dictionary<PartyRole, (int X, int Z)>();
        var orbsLeft = -1;
        var run = ScenarioRun.Execute(typeof(PrimalRouletteScenario), Kr, 11, new ScenarioRunOptions
        {
            StopAt = 38f,
            Probe = probe =>
            {
                if (probe.Crossed(29.5f))
                    foreach (var role in PerRole.All)
                        corners[role] = (System.MathF.Sign(probe.Member(role)!.Position.X), System.MathF.Sign(probe.Member(role)!.Position.Z));
                if (probe.Crossed(36.6f))
                    orbsLeft = probe.World.Children.OfType<SimEnemy>().Count(e => e.IsActive && e.SpawnConfig.BNpcBaseId == BNpcBaseId.Ultimaplasm);
            },
        });
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(orbsLeft, Is.EqualTo(0));
        Assert.That(new[] { MainTank, OffTank }.Select(r => corners[r]), Is.EqualTo(new[] { (-1, -1), (1, -1) }));
        Assert.That(new[] { MeleeDpsA, MeleeDpsB, ShieldHealer }.Select(r => corners[r]), Is.All.EqualTo((-1, 1)));
        Assert.That(new[] { PhysRangedDps, CasterDps, RegenHealer }.Select(r => corners[r]), Is.All.EqualTo((1, 1)));
    }

    [Test]
    public void KrStayingOnThreeDiesToIfritsDash()
        => Negative<PrimalRouletteScenario>(MeleeDpsA, Kr)
            .Overrides<PrimalRouletteStateOverrides>(o => o.Order = IfritTitanGaruda)
            .TeleportAt(FirstRoulette + 6.5f, to: PrimalRouletteAi.JustInsideWaymarkThree)
            .ShouldKill(ActionId.CrimsonCyclone, MeleeDpsA);

    [Test]
    public void KrClearsEveryOrder([Range(0, 3)] int order)
    {
        var run = ScenarioRun.Execute(typeof(PrimalRouletteScenario), Kr, 5, new ScenarioRunOptions
        {
            Overrides = o => ((PrimalRouletteStateOverrides)o).Order = order,
        });
        Assert.That(run.Passed, run.ToString);
    }
}
