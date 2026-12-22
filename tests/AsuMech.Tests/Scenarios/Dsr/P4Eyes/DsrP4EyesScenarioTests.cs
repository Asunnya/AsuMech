using System.Linq;
using System.Numerics;
using AsuMech.Core.SimObjects;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Dsr.P4Eyes;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Dsr.DsrConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Times are the scenario's absolute timeline; the player follows the strat until taken over.
public class DsrP4EyesScenarioTests
{
    // Every role starts on the colour the strat wants: melee and tanks red, ranged and healers blue.
    private static void RightColours(DsrP4EyesStateOverrides o)
    {
        o.SoulMarked = MainTank;
        o.FirstRed = [MainTank, OffTank, MeleeDpsA, MeleeDpsB];
        o.DivePicks = [(0, 1), (0, 1), (0, 1), (0, 1)];
    }

    [Test]
    public void MissingAlphinaudsBuffsIsLethal()
        => Negative<DsrP4EyesScenario>(PhysRangedDps)
            .Overrides<DsrP4EyesStateOverrides>(RightColours)
            .TeleportAt(15f, to: new Vector2(0f, -12f))
            .ShouldKill(ActionId.SoulOfFriendship, PhysRangedDps);

    [Test]
    public void TouchingAnOrbWithoutTheRedTetherIsLethal()
        => Negative<DsrP4EyesScenario>(RegenHealer)
            .Overrides<DsrP4EyesStateOverrides>(RightColours)
            .TeleportAt(38f, to: new Vector2(10f, -5.6f))
            .ShouldKill(ActionId.FlareStar, RegenHealer);

    [Test]
    public void WrongColoursWaitBeforeTradingOnEstinien()
        => Negative<DsrP4EyesScenario>(RegenHealer)
            .Overrides<DsrP4EyesStateOverrides>(o => { RightColours(o); o.FirstRed = [MainTank, RegenHealer, MeleeDpsA, MeleeDpsB]; })
            .At(35.4f, p => Assert.That(Vector2.Distance(new Vector2(p.Member(OffTank)!.Position.X, p.Member(OffTank)!.Position.Z), new Vector2(6.5f, -1.7f)), Is.LessThan(0.5f)))
            .At(38.5f, p => Assert.That(p.Member(OffTank)!.HasStatus(StatusId.Clawbound), Is.True))
            .FreezeAt(41f)
            .ShouldKill(ActionId.FlareStarUnpopped, AllBut());

    [Test]
    public void LeavingABlueOrbToBurstWipes()
        => Negative<DsrP4EyesScenario>(RegenHealer)
            .Overrides<DsrP4EyesStateOverrides>(RightColours)
            .FreezeAt(41f)
            .ShouldKill(ActionId.FlareStarUnpopped, AllBut());

    [Test]
    public void PoppingAnOrbBeforeItHasGrownKillsThePopper()
        => Negative<DsrP4EyesScenario>(MeleeDpsA)
            .Overrides<DsrP4EyesStateOverrides>(RightColours)
            .TeleportAt(DsrP4EyesScenario.OrbSpawnTime + 3.5f, to: new Vector2(17f, 0f))
            .ShouldKill(ActionId.FlareNova, MeleeDpsA);

    [Test]
    public void OrbsGrowWithEachStep()
        => Negative<DsrP4EyesScenario>(MeleeDpsA)
            .Overrides<DsrP4EyesStateOverrides>(RightColours)
            .At(DsrP4EyesScenario.OrbSpawnTime + 5.0f, p =>
            {
                Assert.That(OrbScales(p, BNpcBaseId.GildedPrice), Is.All.EqualTo(1.5f));
                Assert.That(OrbScales(p, BNpcBaseId.AzurePrice), Is.All.EqualTo(0.5f));
            })
            .At(DsrP4EyesScenario.OrbSpawnTime + 12.5f, p => Assert.That(OrbScales(p, BNpcBaseId.AzurePrice), Is.All.EqualTo(1.525f)))
            .TeleportAt(DsrP4EyesScenario.OrbSpawnTime + 12.6f, to: new Vector2(10f, 7f))
            .ShouldKill(ActionId.FlareStar, MeleeDpsA);

    private static float[] OrbScales(ScenarioProbe p, uint baseId) =>
        p.World.Children.OfType<SimEnemy>().Where(e => e.IsActive && e.SpawnConfig.BNpcBaseId == baseId).Select(e => e.Proxy!.ModelScale).ToArray();

    // The healers are dived first; the off tank never comes to take the regen healer's red.
    [Test]
    public void KeepingRedAfterADiveIsLethalOnTheNextOne()
        => Negative<DsrP4EyesScenario>(OffTank)
            .Overrides<DsrP4EyesStateOverrides>(o =>
            {
                RightColours(o);
                o.DivePicks = [(0, 1), (1, 0), (0, 1), (0, 1)];
            })
            .FreezeAt(59f)
            .ShouldKill(ActionId.MirageDive, RegenHealer);

    // OCE: the off tank picks up the blue eye first, then joins the supports at the red eye for Hatebound.
    [Test]
    public void OceOffTankTouchesTheBlueEyeBeforeHatebound()
    {
        var checkedAt = 0;
        var run = ScenarioRun.Execute(typeof(DsrP4EyesScenario), 1, 3, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Probe = p =>
            {
                if (p.Crossed(23f)) { Assert.That(p.Member(OffTank)!.Position.X, Is.LessThan(-3f)); checkedAt++; }
                if (p.Crossed(30f)) { Assert.That(p.Member(OffTank)!.Position.X, Is.GreaterThan(3f)); checkedAt++; }
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(checkedAt, Is.EqualTo(2));
    }

    // First dives on H1 north-east and the caster south-west, or on both healers in the east: LPDU's
    // light party 1 replaces the north one, the snake starts west and then south.
    [TestCase(0, 0, 3, false)]
    [TestCase(2, 0, 3, true)]
    [TestCase(0, 0, 1, false)]
    [TestCase(2, 0, 1, true)]
    public void LpduMainTankReplacesTheNorthDive(int strat, int first, int second, bool mainTankNorth)
    {
        var seen = false;
        var run = ScenarioRun.Execute(typeof(DsrP4EyesScenario), strat, 2, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsB,
            Overrides = o =>
            {
                RightColours((DsrP4EyesStateOverrides)o);
                ((DsrP4EyesStateOverrides)o).DivePicks = [(first, second), (0, 1), (0, 1), (0, 1)];
            },
            Probe = p =>
            {
                if (!p.Crossed(DsrP4EyesScenario.DiveTimes[1] - 0.2f)) return;
                seen = true;
                Assert.That(p.Member(MainTank)!.Position.Z < p.Member(OffTank)!.Position.Z, Is.EqualTo(mainTankNorth));
                if (strat == 2)
                    foreach (var tank in new[] { MainTank, OffTank })
                        Assert.That(p.Member(tank)!.Position.X, Is.GreaterThan(-12f), "the LPDU corners hug the blue eye");
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(seen, Is.True);
    }
}
