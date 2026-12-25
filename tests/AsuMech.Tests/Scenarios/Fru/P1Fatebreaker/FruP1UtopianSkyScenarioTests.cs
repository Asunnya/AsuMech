using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P1Fatebreaker;
using static AsuMech.Tests.FruP1Tab;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// Pinned: Cyclonic Break and Utopian Sky lightning, the N-S line safe, Sinbound Fire III on the tanks.
//
//   10.05 Cyclonic Break cones at each player on the clock: MT N 7y, R2 NE 16y, OT E 6y, M2 SE 6y,
//         SH S 17y, M1 SW 5y, RH W 16y, R NW 16y; the same cones 2s later, then turned 22.5° and 45°
//         clockwise. 12.19 Sinsmite on everyone, supports 22.5° counter-clockwise of their spoke, DPS
//         22.5° clockwise, so RH (-14.8,6.1) and M1 (-4.6,1.9) share a line.
//   36.1  Burn Mark on MT (0,-17) and the nearest, OT (9.9,-9.9).
//   44.9  Blasting Zone from the images on the NE-SW, E-W and NW-SE lines.
//   45.58 Sinbound Thunder III: MT's light party at the north end, OT's at the south.
public class FruP1UtopianSkyScenarioTests
{
    private static NegativeRun<FruP1FatebreakerScenario> UtopianSky(PartyRole player, Action<FruP1FatebreakerStateOverrides>? tweak = null)
        => Negative<FruP1FatebreakerScenario>(player)
            .Overrides<FruP1FatebreakerStateOverrides>(o =>
            {
                TabUtopianSky(o);
                o.CyclonicFire = false;
                o.UtopianFire = false;
                o.SafeAxis = 0;
                o.FireOnTanks = true;
                tweak?.Invoke(o);
            });

    [Test]
    public void StayingInTheBaitedConeDies()
        => UtopianSky(MainTank)
            .FreezeAt(10.2f)
            .ShouldKill(ActionId.CyclonicBreakRepeat, MainTank);

    [Test]
    public void TwoInOneBaitConeDie()
        => UtopianSky(MainTank)
            .TeleportAt(9.8f, to: new(7, 0))
            .ShouldKill(ActionId.CyclonicBreakBait, MainTank, OffTank);

    [Test]
    public void SinsmiteSpreadsOverlappingDie()
        => UtopianSky(MeleeDpsA)
            .TeleportAt(11.9f, to: new(-13.5f, 5.6f))
            .ShouldKill(ActionId.CyclonicSinsmite, MeleeDpsA, RegenHealer);

    [Test]
    public void SinsmokeWithoutAPartnerDies()
        => UtopianSky(PhysRangedDps, o => o.CyclonicFire = true)
            .TeleportAt(11.9f, to: new(-11.09f, -4.59f))
            .ShouldKill(ActionId.CyclonicSinsmoke, PhysRangedDps);

    [Test]
    public void StandingNearestThePowderMarkDies()
        => UtopianSky(ShieldHealer)
            .TeleportAt(34.5f, to: new(0, -13))
            .ShouldKill(ActionId.BurnMark, ShieldHealer);

    [Test]
    public void StandingOnAnImagesLineDies()
        => UtopianSky(MeleeDpsA)
            .TeleportAt(44.5f, to: new(-10, 0))
            .ShouldKill(ActionId.BlastingZone, MeleeDpsA);

    [Test]
    public void SinboundThunderOverlappingDies()
        => UtopianSky(PhysRangedDps)
            .TeleportAt(45.2f, to: new(-1.5f, -18.8f))
            .ShouldKill(ActionId.SinboundThunderIII, RegenHealer, PhysRangedDps);

    [Test]
    public void SinboundFireAloneDies()
        => UtopianSky(MainTank, o => o.UtopianFire = true)
            .TeleportAt(45.2f, to: new(0, 5))
            .ShouldKill(ActionId.SinboundFireIII, MainTank);
}

public class FruP1UtopianSkyAiTests
{
    private const float LineEndsLeft = 39.7f;

    // Checks: MT N, OT NE, RH W, SH S, M1 SW, M2 SE, PR NW, Caster E.
    private static readonly int[] CheckedAxis = [0, 1, 2, 0, 1, 3, 3, 2];

    [Test]
    public void OnlyTheSixOffTheSafeAxisStepIn([Values(0, 1, 2, 3)] int safeAxis)
    {
        var radius = new float[8];
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, 3, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => TabUtopianSky(o).SafeAxis = safeAxis,
            Probe = probe =>
            {
                if (!probe.Crossed(LineEndsLeft)) return;
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (probe.Member(role) is { } member) radius[(int)role] = new Vector2(member.Position.X, member.Position.Z).Length();
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty);
            foreach (var role in Enum.GetValues<PartyRole>())
                if (CheckedAxis[(int)role] == safeAxis)
                    Assert.That(radius[(int)role], Is.GreaterThan(15f), $"{role} on the safe axis");
                else
                    Assert.That(radius[(int)role], Is.LessThan(9f), $"{role} off the safe axis");
        });
    }
}

public class FruP1UtopianSkyStateTests
{
    [Test]
    public void ImagesCutEveryLineButTheSafeOne([Values(0, 1, 2, 3)] int safeAxis, [Range(0, 9)] int seed)
    {
        var state = new FruP1FatebreakerState.UtopianSkyRolls(new Rng(seed), new FruP1FatebreakerStateOverrides { SafeAxis = safeAxis });
        Assert.That(state.ActiveImages.Select(o => o % 4).Order(), Is.EqualTo(Enumerable.Range(0, 4).Where(a => a != safeAxis)));
    }

    [Test]
    public void SinboundFireTargetsOnePerLightParty([Values] bool onTanks)
    {
        var state = new FruP1FatebreakerState.UtopianSkyRolls(new Rng(1), new FruP1FatebreakerStateOverrides { FireOnTanks = onTanks });
        Assert.That(state.FireTargets.Select(r => (int)r % 2).Order(), Is.EqualTo(new[] { 0, 1 }));
    }
}
