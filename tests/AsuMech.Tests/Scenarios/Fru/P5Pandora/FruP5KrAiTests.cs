using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P5Pandora;
using static AsuMech.Tests.FruP5Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// First tower south, the second north-east, the third north-west.
public class FruP5KrAiTests
{
    private static readonly ushort[] Invulns = [82, 409, 810, 1836];
    private static readonly ushort[] LongCooldowns = [3829, 3832, 3835, 3838];

    [Test]
    public void OddDpsTakeTheNorthwestTowerAndEvenTheNortheastWhicheverWingIsFirst([Values] bool darkFirst)
        => Regained(CasterDps, darkFirst)
            .At(FruP5PandoraState.ParadiseRegainedRolls.CastAtOf(0) + 17.8f, p =>
            {
                foreach (var (role, side) in new[] { (MeleeDpsA, -1), (PhysRangedDps, -1), (MeleeDpsB, 1), (CasterDps, 1) })
                    Assert.That(Vector3.Distance(p.Member(role)!.Position, new Vector3(side * 6.06f, 0, -3.5f)), Is.LessThan(3f), $"{role}");
            })
            .ShouldKillNoOneElse();

    [TestCase(false, false)]
    [TestCase(true, true)]
    public void BothTanksMitigateTheFirstPassAndInvulnTheSecond(bool secondPass, bool invulns)
    {
        var seen = 0;
        ScenarioRun.Execute(typeof(FruP5PandoraScenario), Kr, 1, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            Overrides = o => { if (secondPass) TabParadiseRegained2(o); else TabParadiseRegained(o); },
            Probe = p =>
            {
                if (!p.Crossed(FruP5PandoraState.ParadiseRegainedRolls.CastAtOf(secondPass ? 1 : 0) + 14.2f)) return;
                seen++;
                foreach (var tank in new[] { MainTank, OffTank })
                {
                    Assert.That(Invulns.Any(p.Member(tank)!.HasStatus), Is.EqualTo(invulns), $"{tank} invuln");
                    Assert.That(LongCooldowns.Any(p.Member(tank)!.HasStatus), Is.EqualTo(!invulns), $"{tank} cooldown");
                }
            },
        });
        Assert.That(seen, Is.EqualTo(1));
    }

    [Test]
    public void ADpsStayingAtTheFirstTowerLeavesTheSecondShort()
        => Regained(CasterDps, darkFirst: false)
            .TeleportAt(FruP5PandoraState.ParadiseRegainedRolls.CastAtOf(0) + 17.4f, to: new(5.2f, 5.2f))
            .ShouldKillSomeone(ActionId.WingsCleaveDark);

    private static NegativeRun<FruP5PandoraScenario> Regained(PartyRole player, bool darkFirst)
        => Negative<FruP5PandoraScenario>(player, Kr)
            .Overrides<FruP5PandoraStateOverrides>(o =>
            {
                TabParadiseRegained(o);
                o.Rotation = 0;
                o.EastSecond = true;
                o.DarkFirst = darkFirst;
            });
}
