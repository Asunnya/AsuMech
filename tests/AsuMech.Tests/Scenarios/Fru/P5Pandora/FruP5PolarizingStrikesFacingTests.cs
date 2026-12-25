using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Fru.P5Pandora;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.FruP5Tab;

namespace AsuMech.Tests;

// Pandora's facing decides which side each Cruel Path takes, so it is held from the Polarizing
// Strikes cast (29.03s after the first Paradise Regained cast, 23.69s after the second) until the
// last echo, 23.02s later. The tanks are north of her as it locks.
public class FruP5PolarizingStrikesFacingTests
{
    private const float North = MathF.PI;
    private const float LockLasts = 23.02f;

    private static float Turned(float from, float to) => MathF.Abs(MathF.Atan2(MathF.Sin(to - from), MathF.Cos(to - from)));

    private static (List<float> Facings, ScenarioRun Run) Watch(bool secondPass, int strat, PartyRole seat, int seed)
    {
        var castAt = secondPass ? 159.78f + 23.69f : 42.45f + 29.03f;
        var facings = new List<float>();
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), strat, seed, new ScenarioRunOptions
        {
            PlayerRole = seat,
            Overrides = o => { if (secondPass) TabParadiseRegained2(o); else TabParadiseRegained(o); },
            Probe = p =>
            {
                if (p.Time < castAt + 0.1f || p.Time > castAt + LockLasts) return;
                if (p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.Pandora) is { } pandora) facings.Add(pandora.Rotation);
            },
        });
        return (facings, run);
    }

    [TestCase(false, Na)]
    [TestCase(false, JpMana)]
    [TestCase(false, EuLpdu)]
    [TestCase(true, Na)]
    [TestCase(true, JpMana)]
    [TestCase(true, EuLpdu)]
    public void PandoraDoesNotTurnDuringPolarizingStrikes(bool secondPass, int strat)
    {
        var (facings, run) = Watch(secondPass, strat, PartyRole.MeleeDpsA, seed: 1);
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString());
            Assert.That(facings, Is.Not.Empty);
            if (facings.Count == 0) return;
            Assert.That(facings.Max(facing => Turned(facings[0], facing)), Is.LessThan(0.01f));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SheFacesNorthAsTheLinesAreAimed(bool secondPass)
    {
        var (facings, _) = Watch(secondPass, Na, PartyRole.MeleeDpsA, seed: 1);
        Assert.That(facings, Is.Not.Empty);
        Assert.That(Turned(North, facings[0]), Is.LessThan(0.35f));
    }

    [TestCase(false, PartyRole.MainTank, 1)]
    [TestCase(false, PartyRole.OffTank, 7)]
    [TestCase(true, PartyRole.MainTank, 7)]
    [TestCase(true, PartyRole.ShieldHealer, 3)]
    public void NobodyDiesToTheCruelPaths(bool secondPass, PartyRole seat, int seed)
    {
        var (_, run) = Watch(secondPass, Na, seat, seed);
        Assert.That(run.Passed, run.ToString());
    }
}
