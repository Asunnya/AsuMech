using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.FruP2Tab;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

//   192.45 Swelling Frost pushes everyone 10y out of the centre and freezes them.
//   221.19 Sinbound Blizzard from each Crystal of Darkness at its nearest: the healers and ranged
//         3.3y behind them on the intercards.
//   222.08 Hiemal Storm from each Crystal of Light at its nearest: MT N, OT E, M2 S, M1 W at 17y,
//         4y aside, swapping sides each wave.
//   227.05 the lights tether those four; Hiemal Ray on them at 231.91, 233.84, 235.93, each leaving an
//         ice puddle 0.53s later; after the second the four walk in to 7y from the centre.
//   235.81-240.63 the lights fall; 251.86 Icecrusher; 255.16 the Ice Veil falls before Endless Ice Age.
public class FruP2IceVeilScenarioTests
{
    [Test]
    public void StandingInHiemalStormDies()
        => Negative<FruP2UsurperOfFrostScenario>(MainTank).Overrides<FruP2UsurperOfFrostStateOverrides>(o => TabIceVeil(o))
            .FreezeAt(IceVeilStarts + 44.9f)
            .ShouldKill(ActionId.HiemalStorm, MainTank);

    // The north light falls last, so its tank has dodged every storm before giving up on it. The caster
    // goes back behind its dark crystal, out of the tank's way in.
    [Test]
    public void AimingSinboundBlizzardAtACrystalOfLightWipes()
        => Negative<FruP2UsurperOfFrostScenario>(CasterDps).Overrides<FruP2UsurperOfFrostStateOverrides>(o => TabIceVeil(o))
            .Seed(Enumerable.Range(0, 1000).First(seed => new FruP2UsurperOfFrostState.IceVeilRolls(new Rng(seed)).LightFallsAt(0) == FruP2UsurperOfFrostState.IceVeilRolls.LastLightFallsAt))
            .TeleportAt(IceVeilStarts + 43.5f, to: new(3.85f, -8.65f))
            .TeleportAt(IceVeilStarts + 45f, to: new(7.99f, -7.99f))
            .ShouldKill(ActionId.EndlessIceAge, PerRole.All);

    // Every light still up leaves a puddle per ray: four, four, then three as the first light has fallen.
    [Test]
    public void EachHiemalRayLeavesAnIcePuddleUnderItsTarget([Values(1, 2, 3)] int seed)
    {
        int? puddles = null;
        var run = ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), 0, seed, new ScenarioRunOptions
        {
            Overrides = o => TabIceVeil(o),
            Probe = p =>
            {
                if (p.Crossed(IceVeilStarts + 59.5f))
                    puddles = p.World.Children.OfType<SimEventObject>().Count(e => e.IsActive && e.EObjRowId == EObjId.HiemalRayPuddle);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(puddles, Is.EqualTo(11));
    }

    [Test]
    public void SteppingBackIntoTheFirstRayPuddleBleedsOut()
        => Negative<FruP2UsurperOfFrostScenario>(MainTank).Overrides<FruP2UsurperOfFrostStateOverrides>(o => TabIceVeil(o))
            .TeleportAt(IceVeilStarts + 62f, to: new(-4f, -17f))
            .ShouldDieOfStatus(StatusId.Bleeding, MainTank);

    [TestCase(MainTank, 0f, -1f)]
    [TestCase(OffTank, 1f, 0f)]
    [TestCase(MeleeDpsB, 0f, 1f)]
    [TestCase(MeleeDpsA, -1f, 0f)]
    [TestCase(CasterDps, 1f, -1f)]
    [TestCase(ShieldHealer, 1f, 1f)]
    [TestCase(RegenHealer, -1f, 1f)]
    [TestCase(PhysRangedDps, -1f, -1f)]
    public void EachRoleTakesItsCrystal(PartyRole role, float east, float south)
    {
        System.Numerics.Vector3? at = null;
        var run = ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), 0, 1, new ScenarioRunOptions
        {
            Overrides = o => TabIceVeil(o),
            Probe = p =>
            {
                if (p.Crossed(IceVeilStarts + 40f)) at = p.Member(role)!.Position;
            },
        });
        Assert.That(run.Passed, run.ToString);
        var spot = System.Numerics.Vector2.Normalize(new(at!.Value.X, at.Value.Z));
        var want = System.Numerics.Vector2.Normalize(new(east, south));
        Assert.That(System.Numerics.Vector2.Dot(spot, want), Is.GreaterThan(0.95f), $"{role} at {at}");
    }
}
