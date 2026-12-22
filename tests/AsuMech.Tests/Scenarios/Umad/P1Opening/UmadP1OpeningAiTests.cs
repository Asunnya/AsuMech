using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Umad.P1Opening;
using static AsuMech.Core.Game.Party.PartyRole;
using Scenario = AsuMech.Scenarios.Umad.P1Opening.UmadP1OpeningScenario;

namespace AsuMech.Tests;

public class UmadP1OpeningAiTests
{
    private const string MerryGoRound = "Merry-Go-Round";
    private const string Lpdu = "EU · LPDU";

    // Facing the boss from the north the left hand is east; from the south it is west.
    [TestCase(MerryGoRound, 0, MainTank, 1f)]
    [TestCase(MerryGoRound, 0, RegenHealer, 1f)]
    [TestCase(MerryGoRound, 0, ShieldHealer, -1f)]
    [TestCase(MerryGoRound, 1, MainTank, -1f)]
    [TestCase(MerryGoRound, 1, RegenHealer, -1f)]
    [TestCase(MerryGoRound, 1, ShieldHealer, 1f)]
    [TestCase(Lpdu, 0, MainTank, 1f)]
    [TestCase(Lpdu, 0, RegenHealer, 1f)]
    [TestCase(Lpdu, 0, ShieldHealer, -1f)]
    [TestCase(Lpdu, 1, MainTank, -1f)]
    [TestCase(Lpdu, 1, RegenHealer, -1f)]
    [TestCase(Lpdu, 1, ShieldHealer, 1f)]
    public void RocksGroupOneLeftFacingTheBoss(string strat, int round, PartyRole role, float side)
    {
        var at = Positions(strat, Scenario.VitrophyreAt[round] - 0.1f, o =>
        {
            o.FirstGravitasOnDps = true;
            o.SecondGravitasOnDps = true;
        });
        Assert.That(MathF.Sign(at[role].X), Is.EqualTo(side), $"{role} at {at[role]}");
    }

    [Test]
    public void LaserLineStandsOffTankThirdAndMainTankFourthFromTheWest()
    {
        var at = Positions(MerryGoRound, Scenario.LaserAt - 0.1f, _ => { });
        Assert.That(at.OrderBy(p => p.Value.X).Select(p => p.Key), Is.EqualTo(new[]
        {
            ShieldHealer, RegenHealer, OffTank, MainTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps,
        }));
    }

    [Test]
    public void FireSpreadPutsTheHealerOnTheWallAndTheOtherMidQuadrant()
    {
        var at = Positions(Lpdu, Scenario.FireAt - 0.05f, o => o.FireIsStack = false);
        Assert.That(MathF.Abs(at[ShieldHealer].X), Is.GreaterThan(15.5f), $"SH at {at[ShieldHealer]}");
        Assert.That(MathF.Abs(at[RegenHealer].X), Is.InRange(8.5f, 13.5f), $"RH at {at[RegenHealer]}");
        Assert.That(MathF.Abs(at[RegenHealer].Y), Is.GreaterThan(6f), $"RH at {at[RegenHealer]}");
    }

    [Test]
    public void EachConfettiSoaksThePuddleOnItsOwnSide()
    {
        var at = Positions(Lpdu, Scenario.UnpoppedPuddlesAt - 0.1f, o => o.SecondConfettiOn = RegenHealer);
        Assert.That(at[RegenHealer].Y, Is.LessThan(-6f), $"RH at {at[RegenHealer]}");
        foreach (var support in new[] { MainTank, OffTank, ShieldHealer })
            Assert.That(at[support].Y, Is.GreaterThan(6f), $"{support} at {at[support]}");
        var dps = PerRole.All.Where(r => r.IsDps()).ToList();
        Assert.That(dps.Count(r => at[r].Y < -6f), Is.EqualTo(3), string.Join(", ", dps.Select(r => $"{r} {at[r]}")));
        Assert.That(dps.Count(r => at[r].Y > 6f), Is.EqualTo(1), string.Join(", ", dps.Select(r => $"{r} {at[r]}")));
    }

    private static Dictionary<PartyRole, Vector2> Positions(string strat, float time, Action<UmadP1OpeningStateOverrides> pin)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var index = new Scenario().AiStrats.Select(a => a.Name).ToList().IndexOf(strat);
        var run = ScenarioRun.Execute(typeof(Scenario), index, seed: 1, new ScenarioRunOptions
        {
            Overrides = o => pin((UmadP1OpeningStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(time)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString());
        return at;
    }
}
