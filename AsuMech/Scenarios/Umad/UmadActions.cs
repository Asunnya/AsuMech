using System;
using System.Collections.Generic;
using System.Linq;
using AsuMech.Core;
using AsuMech.Core.EnemyActions;
using AsuMech.Core.SimObjects;
using static AsuMech.Core.EnemyActions.Distribution;
using static AsuMech.Core.EnemyActions.EnemyActionEffects;
using static AsuMech.Core.EnemyActions.Severity;

namespace AsuMech.Scenarios.Umad;

public static class UmadActions
{
    internal static readonly VulnSpec MagicVulns = VulnerableTo(UmadConstants.StatusId.MagicVulnerabilityUp);

    private static readonly IEnemyActionEffect MagicVulnerabilityUp =
        ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 0.96f);

    internal static readonly IEnemyActionEffect LongMagicVulnerabilityUp =
        ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 1.96f);

    public static readonly EnemyAction AutoAttack = new(UmadConstants.ActionId.AutoAttack1)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.80f },
    };

    public static readonly EnemyAction ChaosAutoAttack = AutoAttack with { Timing = new() { DamageDelay = 0.54f } };

    // -- P1 Tele-trouncing --

    // The helpers casting these at a player stay as they stand, unturned.
    public static readonly EnemyAction TeleTrouncingArrowSpawn = new(UmadConstants.ActionId.TeleTrouncingArrowSpawn)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { DamageDelay = 0.63f },
    };

    public static readonly EnemyAction DoubleTroubleTrapStack = new(UmadConstants.ActionId.DoubleTroubleTrapStack)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        // Centred on its holder, who isn't hit.
        Area = new() { AdjustTargets = (ctx, hits) => hits.Where(h => h != ctx.Target).ToList() },
        Effects =
        [
            Damage(MagicVulns, split: Stack(3)),
            MagicVulnerabilityUp,
            Knockback(UmadConstants.KnockbackId.DoubleTroubleTrapStack, knockbackDelay: 0.70f),
        ],
        Timing = new() { DamageDelay = 0.64f },
    };

    public static readonly EnemyAction IndulgentWill = new(UmadConstants.ActionId.IndulgentWill)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        // Retail's gain entry for Confused carries param0 0xA4; what the client reads it as is UNVERIFIED.
        Effects = [Damage(MagicVulns), ApplyStatus(UmadConstants.StatusId.Confused, 6f, delayToEffectResult: true, entryParam: 0xA4)],
        Timing = new() { DamageDelay = 0.61f },
    };

    public static readonly EnemyAction IdyllicWill = new(UmadConstants.ActionId.IdyllicWill)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns), MagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.63f },
    };

    public static readonly EnemyAction ThrummingThunderReal1 = ThrummingThunder(UmadConstants.ActionId.ThrummingThunderIII_Real);
    public static readonly EnemyAction ThrummingThunderReal2 = ThrummingThunder(UmadConstants.ActionId.ThrummingThunderIII_FakeAnim);

    private static EnemyAction ThrummingThunder(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.92f },
    };

    public static readonly EnemyAction IndolentWill = StatueGaze(UmadConstants.ActionId.IndolentWill, lookAway: true);
    public static readonly EnemyAction AveMaria = StatueGaze(UmadConstants.ActionId.AveMaria, lookAway: false);

    private static EnemyAction StatueGaze(uint actionId, bool lookAway) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Gaze(lookAway)],
        Timing = new() { DamageDelay = 0.71f },
    };

    public static readonly EnemyAction FlagrantFireSpread = new(UmadConstants.ActionId.FlagrantFireSpread)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns), MagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.60f },
    };

    public static readonly EnemyAction FlagrantFireStack = new(UmadConstants.ActionId.FlagrantFireStack)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns, split: Stack(4)), MagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.62f },
    };

    // -- P2 Forsaken --

    public static readonly EnemyAction Forsaken = new(UmadConstants.ActionId.Forsaken)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 1.91f },
    };

    public static readonly EnemyAction LightOfJudgment = new(UmadConstants.ActionId.LightOfJudgment)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns.VulnerableTo(UmadConstants.StatusId.SpellsTrouble))],
        Timing = new() { DamageDelay = 1.1f },
    };

    public static readonly EnemyAction TheRiverOfLight = new(UmadConstants.ActionId.TheRiverOfLight)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.63f },
        DeathExplanation = "a tower not taken by exactly two",
    };

    public static readonly EnemyAction ThePathOfLight = new(UmadConstants.ActionId.ThePathOfLight)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Harmless)],
        Timing = new() { DamageDelay = 0.64f },
    };

    public static readonly EnemyAction Spelldriver = new(UmadConstants.ActionId.Spelldriver)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, split: Stack(3)), LongMagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.62f },
    };

    public static readonly EnemyAction Spellscatter = new(UmadConstants.ActionId.Spellscatter)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns), LongMagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.62f },
    };

    public static readonly EnemyAction Spellwave = new(UmadConstants.ActionId.Spellwave)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4, ExcludeCaster = true },
        Effects = [Damage(MagicVulns), LongMagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.62f },
    };

    // -- P3 Black Hole --

    public static readonly EnemyAction ExdeathAutoAttack = new(UmadConstants.ActionId.AutoAttack2)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.8f },
    };

    public static readonly EnemyAction SlapHappySlap = new(UmadConstants.ActionId.SlapHappy_Slap)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.18f },
    };

    public static readonly EnemyAction SlapHappyFinalSlap = new(UmadConstants.ActionId.SlapHappy_FinalSlap)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.48f },
    };

    // Half-angle estimated from the animation.
    private const float SlapConeHalfAngle = MathF.PI / 6;

    public static readonly EnemyAction ShockwaveCone = new(UmadConstants.ActionId.ShockwaveCone)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = SlapConeHalfAngle },
        Effects = [Damage(MagicVulns), LongMagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.65f },
    };

    public static readonly EnemyAction ShockingImpact = new(UmadConstants.ActionId.ShockingImpact)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = SlapConeHalfAngle },
        Effects = [Damage(MagicVulns, split: Stack(8)), LongMagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.62f },
    };

    public static readonly EnemyAction DamningEdict = new(UmadConstants.ActionId.DamningEdict)
    {
        Cast = new() { AnimationLock = 3.1f, OmenDelay = 4f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 1.19f },
    };

    public static readonly EnemyAction LookUponMeAndDespair = new(UmadConstants.ActionId.LookUponMeAndDespair_Omen)
    {
        Cast = new() { AnimationLock = 1.1f, OmenDelay = 4f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.48f },
    };

    public static readonly EnemyAction ThunderIII = new(UmadConstants.ActionId.ThunderIII_Resolve)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(MagicVulns.VulnerableTo(UmadConstants.StatusId.LightningResistanceDownII, 1f), TankBuster.MinMit(0.60f)),
            ApplyStatus(UmadConstants.StatusId.LightningResistanceDownII, 3.96f),
        ],
        Timing = new() { DamageDelay = 0.22f },
    };

    public static readonly EnemyAction ImplosionShockwave = new(UmadConstants.ActionId.Shockwave)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4 },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.49f },
    };

    public static readonly EnemyAction BlizzardIII = new(UmadConstants.ActionId.BlizzardIII)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.92f },
    };

    public static readonly EnemyAction KnockDown = new(UmadConstants.ActionId.KnockDown)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, split: Stack(4)), LongMagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.48f },
    };

    public static readonly EnemyAction UnmitigatedImpact = new(UmadConstants.ActionId.UnmitigatedImpact)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.67f },
        DeathExplanation = "a tower nobody took",
    };

    public static readonly EnemyAction StompAMole = new(UmadConstants.ActionId.StompAMole)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            Damage(MagicVulns, split: Stack(2)),
            ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 3f),
        ],
        Timing = new() { DamageDelay = 0.48f },
    };

    public static readonly EnemyAction EarthquakeCleanse = new(UmadConstants.ActionId.Earthquake_Cleanse)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            OnOthers(Damage(VulnerableTo(UmadConstants.StatusId.EarthResistanceDownII))),
            OnOthers(ApplyStatus(UmadConstants.StatusId.EarthResistanceDownII, 1.96f)),
        ],
        Timing = new() { DamageDelay = 0.64f },
    };

    public static readonly EnemyAction StrayEarth = new(UmadConstants.ActionId.StrayEarth)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.63f },
        DeathExplanation = "Primordial Crust ran out",
    };

    // Exdeath's slow enrage once Chaos is down: he has to fall before it lands.
    public static readonly EnemyAction MeteorEnrage = new(UmadConstants.ActionId.MeteorEnrage)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Lethal)],
        DeathExplanation = "Exdeath's Meteor (enrage: Exdeath wasn't killed in time)",
    };

    // Lands on everyone for 0, typeless, whatever the sheet's AttackType says.
    public static readonly EnemyAction WhiteHole = new(UmadConstants.ActionId.WhiteHole)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Harmless, kindOverride: DamageKind.Typeless)],
        Timing = new() { DamageDelay = 1.43f },
    };

    public static readonly EnemyAction Nothingness = new(UmadConstants.ActionId.Nothingness)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [new NothingnessEffect()],
        Timing = new() { DamageDelay = 0.5f },
    };

    // -- P3 Limit Cut --

    public static readonly EnemyAction UmbraSmash = new(UmadConstants.ActionId.UmbraSmash)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [Damage(split: Falloff(20f))],
        Timing = new() { DamageDelay = 2.00f },
    };

    public static readonly EnemyAction VacuumWave = new(UmadConstants.ActionId.VacuumWave)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects =
        [
            Push(VacuumWavePush, 40f, pushDelay: 1.06f),
            new ConsumeWindEffect(),
        ],
        Timing = new() { DamageDelay = 1.06f },
    };

    private enum WindFacing { NoWind, Correct, Opposite, Sideways }

    // UNVERIFIED: Sideways. Players left with their wind after Vacuum Wave fly ~20y, as if windless,
    // and die to Stray Gusts when it runs out; facing sideways is the inferred cause, never observed.
    private static WindFacing ClassifyWindFacing(EnemyActionContext ctx, SimCharacter target)
    {
        var headwind = target.HasStatus(UmadConstants.StatusId.Headwind);
        if (!headwind && !target.HasStatus(UmadConstants.StatusId.Tailwind)) return WindFacing.NoWind;
        var facing = target.Placement();
        var from = ctx.Caster.Position;
        var toward = facing.IsLookingAt(from);
        var away = facing.IsLookingAwayFrom(from);
        if (headwind ? away : toward) return WindFacing.Correct;
        if (headwind ? toward : away) return WindFacing.Opposite;
        return WindFacing.Sideways;
    }

    private static float? VacuumWavePush(EnemyActionContext ctx, SimCharacter target) => ClassifyWindFacing(ctx, target) switch
    {
        WindFacing.Correct => 10f,
        WindFacing.Opposite => 40f,
        _ => 20f,
    };

    public static readonly EnemyAction StrayGusts = new(UmadConstants.ActionId.StrayGusts)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.49f },
        DeathExplanation = "wind ran out uncleansed",
    };

    // Shorter than the clone's 1.8s materialise leaves it frozen white and translucent.
    public static readonly EnemyAction UltimaBlaster = new(UmadConstants.ActionId.UltimaBlaster)
    {
        Cast = new() { AnimationLock = 1.8f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 0.38f },
    };

    public static readonly EnemyAction UltimaBlasterCharge = new(UmadConstants.ActionId.UltimaBlasterCharge)
    {
        Cast = new() { AnimationLock = 1.8f },
        Effects = [Damage(MagicVulns, split: Falloff(35f)), ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 2.96f)],
        Timing = new() { DamageDelay = 0.36f },
    };

    public static readonly EnemyAction Cyclone = new(UmadConstants.ActionId.Cyclone)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(UmadConstants.StatusId.WindResistanceDownII, 0.80f), split: Stack(2, understacked: TankBuster.MinMit(0.80f))),
            ApplyStatus(UmadConstants.StatusId.WindResistanceDownII, 0.96f),
        ],
        Timing = new() { DamageDelay = 0.63f },
    };

    // -- P4 Kefka Says --

    public static readonly EnemyAction GrandCross = new(UmadConstants.ActionId.GrandCross)
    {
        Cast = new() { AnimationLock = 3.0f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 1.41f },
    };

    public static readonly EnemyAction InfernoRaidwide = new(UmadConstants.ActionId.Inferno_Visual)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 2.10f },
    };

    public static readonly EnemyAction TsunamiRaidwide = new(UmadConstants.ActionId.Tsunami_Visual)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 0.93f },
    };

    public static readonly EnemyAction UltimaUpsurge = new(UmadConstants.ActionId.UltimaUpsurge)
    {
        Cast = new() { AnimationLock = 2.7f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 1.11f },
    };

    public static readonly EnemyAction BlizzardIIIBlowout = MysteryBlizzard(UmadConstants.ActionId.BlizzardIIIBlowout_Real);
    public static readonly EnemyAction BlizzardIIIBlowoutLie = MysteryBlizzard(UmadConstants.ActionId.BlizzardIIIBlowout_FakeAnim);

    private static EnemyAction MysteryBlizzard(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4 },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.93f },
    };

    public static readonly EnemyAction ThrummingThunderIII = MysteryThunder(UmadConstants.ActionId.ThrummingThunderIII_Real);
    public static readonly EnemyAction ThrummingThunderIIILie = MysteryThunder(UmadConstants.ActionId.ThrummingThunderIII_FakeAnim);

    private static EnemyAction MysteryThunder(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.93f },
    };

    public static readonly EnemyAction EdgeOfDeath = new(UmadConstants.ActionId.EdgeOfDeath)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.48f },
    };

    public static readonly EnemyAction WhiteAntilight = Antilight(UmadConstants.ActionId.WhiteAntilight, debuffsTrue: true, UmadConstants.StatusId.WhiteWound);
    public static readonly EnemyAction WhiteAntilightLie = Antilight(UmadConstants.ActionId.WhiteAntilight, debuffsTrue: false, UmadConstants.StatusId.WhiteWound);
    public static readonly EnemyAction BlackAntilight = Antilight(UmadConstants.ActionId.BlackAntilight, debuffsTrue: true, UmadConstants.StatusId.BlackWound);
    public static readonly EnemyAction BlackAntilightLie = Antilight(UmadConstants.ActionId.BlackAntilight, debuffsTrue: false, UmadConstants.StatusId.BlackWound);

    private static EnemyAction Antilight(uint actionId, bool debuffsTrue, ushort wound)
    {
        var lethalWound = debuffsTrue ? wound : OtherWound(wound);
        var cleansedBy = debuffsTrue ? UmadConstants.StatusId.BeyondDeath : UmadConstants.StatusId.AllaganField;
        return new(actionId)
        {
            Cast = new() { AnimationLock = 2.1f },
            Effects =
            [
                Damage(VulnerableTo(lethalWound).ProtectedBy(cleansedBy), kindOverride: DamageKind.Typeless),
                OnHavingStatus(lethalWound, RemoveStatus(cleansedBy)),
                RemoveStatus(OtherWound(wound), atImpact: true),
                ApplyStatus(wound, 0f, delayToEffectResult: true),
            ],
            Timing = new() { DamageDelay = 0.48f },
        };
    }

    private static ushort OtherWound(ushort wound)
        => wound == UmadConstants.StatusId.WhiteWound ? UmadConstants.StatusId.BlackWound : UmadConstants.StatusId.WhiteWound;

    public static readonly EnemyAction DeathBoltStack = DeathElement(UmadConstants.ActionId.DeathBolt_Lie, stack: true);
    public static readonly EnemyAction DeathBoltSpread = DeathElement(UmadConstants.ActionId.DeathBolt, stack: false);
    public static readonly EnemyAction DeathWaveStack = DeathElement(UmadConstants.ActionId.DeathWave, stack: true);
    public static readonly EnemyAction DeathWaveSpread = DeathElement(UmadConstants.ActionId.DeathWave_Lie, stack: false);

    private static EnemyAction DeathElement(uint actionId, bool stack) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            stack ? Damage(MagicVulns, split: Stack(3)) : Damage(MagicVulns),
            ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 1.96f, delayToEffectResult: true),
        ],
        Timing = new() { DamageDelay = 0.63f },
    };

    public static readonly EnemyAction DeathShriekLookAway = DeathShriek(lookAway: true);
    public static readonly EnemyAction DeathShriekLookAt = DeathShriek(lookAway: false);

    private static EnemyAction DeathShriek(bool lookAway) => new(lookAway ? UmadConstants.ActionId.DeathShriek : UmadConstants.ActionId.DeathShriek_Lie)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Gaze(lookAway)],
        Timing = new() { DamageDelay = 0.58f },
    };

    public static readonly EnemyAction StrayFlamesChariot = StrayBait(UmadConstants.ActionId.StrayFlames_Chariot);
    public static readonly EnemyAction StrayFlamesDonut = StrayBait(UmadConstants.ActionId.StrayFlames_Donut);
    public static readonly EnemyAction StraySprayDonut = StrayBait(UmadConstants.ActionId.StraySpray_Donut);
    public static readonly EnemyAction StraySprayChariot = StrayBait(UmadConstants.ActionId.StraySpray_Chariot);

    private static EnemyAction StrayBait(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, OmenDelay = 4f },
        Area = new() { Size = 6f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.93f },
    };

    public static readonly EnemyAction DeathBomb = new(UmadConstants.ActionId.DeathBomb)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.18f },
        DeathExplanation = "failed Acceleration Bomb",
    };

    public static readonly EnemyAction DeathSurge = new(UmadConstants.ActionId.DeathSurge)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(kindOverride: DamageKind.Typeless)],
        Timing = new() { DamageDelay = 0.8f },
    };

    public static readonly EnemyAction DeathSurgeWipe = DeathSurge with
    {
        Effects = [Damage(Lethal, kindOverride: DamageKind.Typeless)],
        DeathExplanation = "Allagan Field holder died",
    };

    // -- P5 Celestriad --

    public static readonly EnemyAction CelestriadFireTower = CelestriadTower(
        UmadConstants.ActionId.CelestriadFireIII, UmadConstants.StatusId.FireResistanceDownII);

    public static readonly EnemyAction CelestriadIceTower = CelestriadTower(
        UmadConstants.ActionId.CelestriadBlizzardIII, UmadConstants.StatusId.IceResistanceDownII);

    public static readonly EnemyAction CelestriadLightningTower = CelestriadTower(
        UmadConstants.ActionId.CelestriadThunderIII, UmadConstants.StatusId.LightningResistanceDownII);

    public static readonly EnemyAction StardustFireIII = Stardust(UmadConstants.ActionId.StardustFireIII);
    public static readonly EnemyAction StardustBlizzardIII = Stardust(UmadConstants.ActionId.StardustBlizzardIII);
    public static readonly EnemyAction StardustThunderIII = Stardust(UmadConstants.ActionId.StardustThunderIII);

    private static EnemyAction CelestriadTower(uint actionId, ushort resistanceDown) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            Damage(VulnerableTo(resistanceDown), split: Stack(2)),
            ApplyStatus(resistanceDown, 20f, delayToEffectResult: true),
        ],
        Timing = new() { DamageDelay = 0.64f },
    };

    private static EnemyAction Stardust(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            Damage(),
            ApplyStatus(UmadConstants.StatusId.DamageDown, 180f),
        ],
        Timing = new() { DamageDelay = 0.63f },
    };

    public static readonly EnemyAction CatastrophicChoiceAero = new(UmadConstants.ActionId.CatastrophicChoiceAero_Resolve)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = 10f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.18f },
    };

    public static readonly EnemyAction CatastrophicChoiceEarth = new(UmadConstants.ActionId.CatastrophicChoiceEarth_Resolve)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.18f },
    };

    // -- P5 Exaflares --

    public static readonly EnemyAction ExaflareHit = new(UmadConstants.ActionId.ExaflareHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.62f },
    };

    public static readonly EnemyAction ExaflareSpread = new(UmadConstants.ActionId.ExaflareSpread)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns), LongMagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.62f },
    };

    // -- P5 Flood --

    public static readonly EnemyAction FloodWave = new(UmadConstants.ActionId.FloodAOE)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.62f },
    };

    public static readonly EnemyAction ChaoticFlood = new(UmadConstants.ActionId.ChaoticFlood)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns, split: Stack(8))],
        Timing = new() { DamageDelay = 0.64f },
    };

    // -- P5 Maddening Orchestra --

    private static readonly VulnSpec OrchestraVulns = InvulnOutlasts(MagicVulns);

    public static readonly EnemyAction OrchestraFlare = OrchestraHit(UmadConstants.ActionId.OrchestraFlare,
        Damage(OrchestraVulns, TankBuster), MagicVulnerabilityUp);

    public static readonly EnemyAction OrchestraHoly = OrchestraHit(UmadConstants.ActionId.OrchestraHoly,
        Damage(OrchestraVulns), ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 3.96f));

    public static readonly EnemyAction ChaoticFlare = OrchestraHit(UmadConstants.ActionId.ChaoticFlare,
        Damage(OrchestraVulns, TankBuster, split: Stack(2, understacked: ShortOfInvuln)), MagicVulnerabilityUp);

    public static readonly EnemyAction FlareDiffusion = OrchestraHit(UmadConstants.ActionId.FlareDiffusion,
        Damage(OrchestraVulns, TankBuster), MagicVulnerabilityUp);

    // UNVERIFIED: that sharing it with the party doesn't make it survivable.
    public static readonly EnemyAction ChaoticHoly = OrchestraHit(UmadConstants.ActionId.ChaoticHoly,
        LethalShortOfInvuln(), MagicVulnerabilityUp);

    public static readonly EnemyAction FellForcesTank = OrchestraHit(UmadConstants.ActionId.FellForces_Tank,
        Damage(OrchestraVulns, TankBuster, split: Stack(2, understacked: ShortOfInvuln)), MagicVulnerabilityUp);

    public static readonly EnemyAction FellForcesHealers = OrchestraHit(UmadConstants.ActionId.FellForces_Healers,
        Damage(OrchestraVulns), MagicVulnerabilityUp);

    // UNVERIFIED: that two DPS alone don't survive it; three do.
    public static readonly EnemyAction FellForcesDps = OrchestraHit(UmadConstants.ActionId.FellForces_Dps,
        Damage(OrchestraVulns, split: Stack(3, understacked: ShortOfInvuln)), MagicVulnerabilityUp);

    private static EnemyAction OrchestraHit(uint actionId, params IEnemyActionEffect[] effects) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = effects,
        Timing = new() { DamageDelay = 0.67f },
    };

    // -- P5 Forsaken --

    public static readonly EnemyAction ForsakenP5 = ForsakenRaidwide(UmadConstants.ActionId.Forsaken_P5);
    public static readonly EnemyAction ForsakenP5Repeat = ForsakenRaidwide(UmadConstants.ActionId.Forsaken_P5_Repeat);
    public static readonly EnemyAction ForsakenGround = ForsakenCircle(UmadConstants.ActionId.ForsakenGround);
    public static readonly EnemyAction ForsakenPuddle = ForsakenCircle(UmadConstants.ActionId.ForsakenPuddle);

    public static readonly EnemyAction ForsakenBonds = new(UmadConstants.ActionId.ForsakenBonds)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns, split: Stack(6))],
        Timing = new() { DamageDelay = 0.81f },
    };

    private static EnemyAction ForsakenRaidwide(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 0.98f },
    };

    private static EnemyAction ForsakenCircle(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [ApplyStatus(UmadConstants.StatusId.Forsaken, 9999f)],
    };

    // -- P1 Opening --

    private const float RevoltingRuinHalfAngle = MathF.PI / 3f;

    // Both hits land on the tank holding the boss.
    public static readonly EnemyAction RevoltingRuinIII = new(UmadConstants.ActionId.RevoltingRuinIII)
    {
        Cast = new() { AnimationLock = 3.1f },
        Area = new() { Size = RevoltingRuinHalfAngle },
        Effects = [Damage(MagicVulns, TankBuster)],
        Timing = new() { DamageDelay = 0.53f },
    };

    public static readonly EnemyAction RevoltingRuinIIISecond = new(UmadConstants.ActionId.RevoltingRuinIII_Second)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = RevoltingRuinHalfAngle },
        Effects = [Damage(MagicVulns, TankBuster)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction Hyperdrive = new(UmadConstants.ActionId.Hyperdrive)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, TankBuster.MinMit(1f))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Hyperdrive needs an invuln",
    };

    public static readonly EnemyAction LightOfJudgmentP1 = new(UmadConstants.ActionId.LightOfJudgment_P1)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 1.1f },
    };

    public static readonly EnemyAction PulseWave = new(UmadConstants.ActionId.PulseWave)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Harmless), Knockback(UmadConstants.KnockbackId.PulseWave, knockbackDelay: 0.6f)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction WaveCannon = new(UmadConstants.ActionId.WaveCannon)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns), ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, 3.94f)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction Explosion = new(UmadConstants.ActionId.Explosion)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction UnmitigatedExplosion = new(UmadConstants.ActionId.UnmitigatedExplosion)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "a tower nobody took",
    };

    // Four of these overlap on one quad stack, which takes them as two-player stacks.
    public static readonly EnemyAction Gravitas = new(UmadConstants.ActionId.Gravitas)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(split: Stack(2))],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction Vitrophyre = new(UmadConstants.ActionId.Vitrophyre)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction GravityIII = new(UmadConstants.ActionId.GravityIII)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(split: Stack(2))],
        Timing = new() { DamageDelay = 0.6f },
    };

    // UNVERIFIED: what retail does to a gravity puddle set off by a rock or never popped.
    public static readonly EnemyAction GravitationalExplosion = new(UmadConstants.ActionId.GravitationalExplosion)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "a gravity puddle went off wrong",
    };

    public static readonly EnemyAction IntemperateWill = HalfRoomWill(UmadConstants.ActionId.IntemperateWill);
    public static readonly EnemyAction GravitationalWave = HalfRoomWill(UmadConstants.ActionId.GravitationalWave);

    private static EnemyAction HalfRoomWill(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 2 },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.6f },
    };

    // -- P2 Trines --

    public static readonly EnemyAction TrineExplosion = new(UmadConstants.ActionId.TrineExplosion)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns), ApplyStatus(UmadConstants.StatusId.DamageDown, 180f, delayToEffectResult: true)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction WingsOfDestructionWest = HalfRoomWings(UmadConstants.ActionId.WingsOfDestruction_West);
    public static readonly EnemyAction WingsOfDestructionEast = HalfRoomWings(UmadConstants.ActionId.WingsOfDestruction_East);

    private static EnemyAction HalfRoomWings(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction WingsOfDestructionBuster = new(UmadConstants.ActionId.WingsOfDestruction_Buster)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns, TankBuster), LongMagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction UltimateEmbrace = new(UmadConstants.ActionId.UltimateEmbrace)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(TankBuster, split: Stack(2, understacked: TankBuster.MinMit(1f)))],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction AeroIIIAssault = new(UmadConstants.ActionId.AeroIIIAssault)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Harmless), Knockback(UmadConstants.KnockbackId.AeroIIIAssault)],
        Timing = new() { DamageDelay = 0.6f },
    };

    // -- P3 Decisive Battle --

    public static readonly EnemyAction BowelsOfAgony = new(UmadConstants.ActionId.BowelsOfAgony)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction ThunderIIIPbaoe = new(UmadConstants.ActionId.ThunderIII_Pbaoe)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction StrayFlamesEntropy = ElementBurst(UmadConstants.ActionId.StrayFlames_Entropy, donut: false);
    public static readonly EnemyAction StraySprayDynamicFluid = ElementBurst(UmadConstants.ActionId.StraySpray_DynamicFluid, donut: true);
    public static readonly EnemyAction InfernoFireCrystal = ElementBurst(UmadConstants.ActionId.Inferno_FireCrystal, donut: true);
    public static readonly EnemyAction TsunamiWaterCrystal = ElementBurst(UmadConstants.ActionId.Tsunami_WaterCrystal, donut: false);

    private static EnemyAction ElementBurst(uint actionId, bool donut) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = donut ? new() { Size = 4f } : new(),
        Effects = [Damage(MagicVulns), LongMagicVulnerabilityUp],
        Timing = new() { DamageDelay = 0.6f },
    };

    private sealed class ConsumeWindEffect : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            foreach (var target in hits)
            {
                if (ctx.IsKilled(target) || !target.IsAlive()) continue;
                if (ClassifyWindFacing(ctx, target) is not (WindFacing.Correct or WindFacing.Opposite)) continue;
                ctx.RemoveStatusAtImpact(target, UmadConstants.StatusId.Headwind);
                ctx.RemoveStatusAtImpact(target, UmadConstants.StatusId.Tailwind);
            }
        }
    }

    private sealed class NothingnessEffect : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            foreach (var target in hits)
            {
                if (ctx.IsKilled(target) || !target.IsAlive()) continue;
                if (target.HasStatus(UmadConstants.StatusId.MeanestExistence))
                {
                    if (!target.HasStatus(UmadConstants.StatusId.PrimordialCrust))
                    {
                        ctx.Kill(target, "hit with Meanest Existence and no Primordial Crust");
                        continue;
                    }
                    target.RemoveStatus(UmadConstants.StatusId.PrimordialCrust);
                    target.RemoveStatus(UmadConstants.StatusId.FirstInLine);
                    target.RemoveStatus(UmadConstants.StatusId.SecondInLine);
                    target.RemoveStatus(UmadConstants.StatusId.ThirdInLine);
                }
                else if (target.HasStatus(UmadConstants.StatusId.Unbecoming))
                {
                    target.RemoveStatus(UmadConstants.StatusId.Unbecoming);
                    ctx.AddStatus(target, UmadConstants.StatusId.MeanestExistence);
                }
                else
                {
                    ctx.AddStatus(target, UmadConstants.StatusId.Unbecoming);
                }
            }
        }
    }
}
