using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Fru.P5Pandora;
using static AsuMech.Tests.FruP5Tab;

namespace AsuMech.Tests;

// The tanks take turns on the wing cleaves' invuln: the main tank in the first Paradise Regained,
// the off tank in the second. Whoever invulns gives their short cooldown to the other tank. The
// first cleave lands 14.41s after the Paradise Regained cast.
public class FruP5ParadiseRegainedTankTests
{
    private static readonly ushort[] Invulns = [82, 409, 810, 1836];
    private static readonly ushort[] ShortCooldownsOnACoTank = [1174, 1858, 2682, 2683];

    private static (bool Invuln, bool Covered) At(ScenarioProbe p, PartyRole role)
        => p.Member(role) is { } tank
            ? (Invulns.Any(tank.HasStatus), ShortCooldownsOnACoTank.Any(tank.HasStatus))
            : (false, false);

    private static Dictionary<PartyRole, (bool Invuln, bool Covered)> AsTheFirstCleaveLands(bool secondPass, int strat)
    {
        var cleaveAt = (secondPass ? 159.78f : 42.45f) + 14.41f;
        var seen = new Dictionary<PartyRole, (bool, bool)>();
        ScenarioRun.Execute(typeof(FruP5PandoraScenario), strat, 1, new ScenarioRunOptions
        {
            PlayerRole = PartyRole.MeleeDpsA,
            WriteArtifactsOnFailure = false,
            Overrides = o => { if (secondPass) TabParadiseRegained2(o); else TabParadiseRegained(o); },
            StopAt = cleaveAt + 1f,
            Probe = p =>
            {
                if (!p.Crossed(cleaveAt - 0.2f)) return;
                seen[PartyRole.MainTank] = At(p, PartyRole.MainTank);
                seen[PartyRole.OffTank] = At(p, PartyRole.OffTank);
            },
        });
        return seen;
    }

    [TestCase(Na)]
    [TestCase(JpMana)]
    [TestCase(EuLpdu)]
    public void TheMainTankInvulnsTheFirstParadiseRegained(int strat)
    {
        var seen = AsTheFirstCleaveLands(secondPass: false, strat);
        Assert.Multiple(() =>
        {
            Assert.That(seen, Has.Count.EqualTo(2));
            Assert.That(seen[PartyRole.MainTank].Invuln, Is.True);
            Assert.That(seen[PartyRole.OffTank].Invuln, Is.False);
        });
    }

    [TestCase(Na)]
    [TestCase(JpMana)]
    [TestCase(EuLpdu)]
    public void TheOffTankInvulnsTheSecondParadiseRegained(int strat)
    {
        var seen = AsTheFirstCleaveLands(secondPass: true, strat);
        Assert.Multiple(() =>
        {
            Assert.That(seen, Has.Count.EqualTo(2));
            Assert.That(seen[PartyRole.OffTank].Invuln, Is.True);
            Assert.That(seen[PartyRole.MainTank].Invuln, Is.False);
        });
    }

    [TestCase(false, PartyRole.OffTank)]
    [TestCase(true, PartyRole.MainTank)]
    public void TheInvulningTankCoversTheOtherWithAShortCooldown(bool secondPass, PartyRole covered)
    {
        var seen = AsTheFirstCleaveLands(secondPass, Na);
        var invulning = covered == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
        Assert.Multiple(() =>
        {
            Assert.That(seen[covered].Covered, Is.True);
            Assert.That(seen[invulning].Covered, Is.False);
        });
    }

}
