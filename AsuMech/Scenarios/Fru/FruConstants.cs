using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Fru;

public static class FruConstants
{
    // UNVERIFIED: how far Utopian Sky's fog lets a Concealed image be seen. Neighbouring images stand 15 apart.
    public const float ConcealedSightRange = 12f;

    public const byte Level = 100;

    public static IReadOnlyList<Waymark> InnerCircleWaymarks =>
    [
        new(WaymarkSlot.A,     new Vector3(     0f, 0f,   -10f)),
        new(WaymarkSlot.B,     new Vector3(    10f, 0f,      0f)),
        new(WaymarkSlot.C,     new Vector3(     0f, 0f,    10f)),
        new(WaymarkSlot.D,     new Vector3(   -10f, 0f,      0f)),
        new(WaymarkSlot.One,   new Vector3( -7.07f, 0f, -7.07f)),
        new(WaymarkSlot.Two,   new Vector3(  7.07f, 0f, -7.07f)),
        new(WaymarkSlot.Three, new Vector3(  7.07f, 0f,  7.07f)),
        new(WaymarkSlot.Four,  new Vector3( -7.07f, 0f,  7.07f)),
    ];

    public static class Geometry
    {
        public const float ArenaRadius = 20f;
    }

    public static class WeatherId
    {
        public const byte Fatebreaker = 2;
        // Utopian Sky's fog.
        public const byte Fog = 4;
        public const byte Usurper = 35;
        public const byte Oracle = 105;
        // Ultimate Relativity and Crystallize Time, while time is stopped.
        public const byte TimeStop = 106;
        // n4gw's combat background uses bg6_1; weather 1 enables the victory scene.
        public const byte Pandora = 108;
    }

    public static class BgmId
    {
        public const ushort Fatebreaker = 20134;
        public const ushort Usurper = 20135;
        public const ushort Oracle = 20105;
        public const ushort OracleAndUsurper = 20137;
        public const ushort Pandora = 20099;
        public const ushort Intermission = 20136;
    }

    // ContentDirectorManagedSG 181. Packet flags: low16 = state, high16 = timeline mask.
    public static class MapEffect
    {
        public const byte P2Platform = 23;
        // The P3/P4 stage controller.
        public const byte OracleStage = 40;
        // UNVERIFIED what it draws: shown through P3, switched for Apocalypse.
        public const byte OracleFloor = 41;
        public const uint OracleFloorApocalypse = 0x00200010;
        public const uint OracleFloorAfterApocalypse = 0x00080001;
        public const byte PandoraArena = 47;

        public const uint FreezeFloor = 0x00200010;
        public const uint ThawFloor = 0x00400001;

        public const byte DiamondDust = 0;
        public const uint DiamondDustStart = 0x00020001;
        public const uint DiamondDustEnd = 0x00080004;

        // One slot per octant clockwise from north, from FirstMirror.
        public const byte FirstMirror = 1;
        public const uint MirrorRed = 0x02000100;
        public const uint MirrorBlue = 0x00020001;
        public const uint MirrorRedKicking = 0x08000001;
        public const uint MirrorHide = 0x00080004;

        // The white blizzard around the arena while the Ice Veil stands.
        public const byte IceVeilArena = 24;
        public const uint IceVeilArenaShow = 0x00020001;
        public const uint IceVeilArenaHide = 0x00080004;
        // UNVERIFIED what it draws: shown as Gaia breaks the Ice Veil, hidden six seconds later.
        public const byte IceVeilBreaking = 25;
        public const uint StageShow = 0x00020001;
        public const uint StageHide = 0x00080004;

        // Clockwise from north. UNVERIFIED which slot is which tower: retail switches them in this
        // order, each beside its helper's move onto a tower.
        public const byte LightRampantNorthTower = 9;
        public const byte LightRampantCenterTower = 21;
        // Each tower's second slot, switched with its tower's show; what it draws is UNVERIFIED.
        public const byte LightRampantNorthTowerBase = 15;
        public const byte LightRampantCenterTowerBase = 22;
        public const uint TowerShow = 0x00020001;
        public const uint TowerHide = 0x00080004;
        public const uint PandorasBoxOpens = 0x00100008;
        public const uint PandorasBoxOpened = 0x00200001;
        public const uint TowerBase = 0x00010004;
        // A tower's state by how many party members stand in it. The outer towers only light up;
        // the centre one counts to four.
        public const uint TowerEmpty = 0x00400001;
        public static readonly uint[] TowerOccupied = [0x00200010, 0x00800040, 0x02000100, 0x08000400];
        // Indexed by clock from true north; the scenery's model sits 10.5y across its origin.
        public const byte RelativityFirstHourglass = 26;
        // UNVERIFIED what each draws: all hourglasses go to Flowing before the tethers resolve,
        // each wave to Draining by its speed, and to Emptying as its lasers start.
        public const uint RelativityHourglassShow = 0x00020001;
        public const uint RelativityHourglassFlowing = 0x00200010;
        public const uint RelativityHourglassDraining = 0x00800040;
        public const uint RelativityHourglassEmptying = 0x02000100;
        public const uint HourglassHide = 0x00080004;
        public const byte CrystallizeFirstHourglass = 34;
        // North, then south; the bases follow in the same order.
        public const byte DarklitFirstTower = 42;
        public const byte DarklitFirstTowerBase = 44;
        // A tower going back to empty when its soakers step out.
        public const uint DarklitTowerEmpty = 0x01000001;
        public const byte FragmentOfFate = 46;
        public const uint FragmentOfFateShow = 0x00020001;
        // 51 = NW, 52 = NE, 53 = S.
        public const byte ParadiseFirstTower = 51;
        public const byte ParadiseFirstTowerBase = 48;
    }

    public static class BNpcBaseId
    {
        public const uint Fatebreaker = 17819;
        public const uint FatebreakerImage = 17820;
        public const uint HaloOfFlame = 17821;
        public const uint HaloOfLevin = 17822;
        public const uint UsurperP2 = 17823;
        public const uint FrozenMirror = 17824;
        public const uint RedMirror = 17825;
        public const uint HolyLight = 17826;
        public const uint OracleP3 = 17831;
        public const uint SorrowsHourglassP3 = 17832;
        public const uint UsurperP4 = 17833;
        public const uint GreatWyrm = 17834;
        public const uint OracleP4 = 17835;
        public const uint DrachenWanderer = 17836;
        public const uint SorrowsHourglassP4 = 17837;
        public const uint Pandora = 17839;
        public const uint FragmentOfFate = 17841;
        public const uint VisionOfRyne = 17844;
        public const uint VisionOfGaia = 17845;
        public const uint CrystalOfLight = 17827;
        public const uint CrystalOfDarkness = 17828;
        public const uint IceVeil = 17829;
        public const uint GaiaIntermission = 17830;
    }

    // Retail's spawn-packet parts for FRU's human and demihuman models.
    public static class Appearance
    {
        public static readonly NpcAppearance Oracle = new(MainHand: 0x100041F53, Equipment: [0x0, 0x10001]);
        public static readonly NpcAppearance VisionOfRyne = new(
            Equipment: [0x0, 0x123C8, 0x126AF, 0x123C8, 0x123C8],
            Customize: [0x01, 0x01, 0x01, 0xFF, 0x01, 0xD9, 0xD4, 0x01, 0x98, 0x98, 0x4B, 0x00, 0x00, 0x00, 0x00, 0x98]);
        public static readonly NpcAppearance VisionOfGaia = new(MainHand: 0x100152349, OffHand: 0x100152349,
            Equipment: [0x10001, 0x10001, 0x10001, 0x10001, 0x10001],
            Customize: [0x01, 0x01, 0x01, 0xFF, 0x01, 0xD5, 0x98, 0x01, 0x98, 0x15, 0x06, 0x00, 0x00, 0x00, 0x03, 0x15, 0x04]);
    }

    public static class BNpcNameId
    {
        public const uint Fatebreaker = 9707;
        public const uint FatebreakerImage = 9708;
        public const uint HaloOfFlame = 9710;
        public const uint HaloOfLevin = 9711;
        public const uint Oracle = 9832;
        public const uint SorrowsHourglass = 9823;
        public const uint DelightsHourglass = 9825;
        public const uint DrachenWanderer = 9323;
        public const uint GreatWyrm = 9324;
        public const uint Ryne = 9829;
        public const uint Gaia = 9830;
        public const uint Usurper = 12809;
        public const uint UsurperAndOracle = 13700;
        public const uint HolyLight = 9318;
        public const uint FrozenMirror = 13554;
        public const uint RedMirror = 9317;
        public const uint FragmentOfFate = 13559;
        public const uint Pandora = 13561;
        public const uint CrystalOfLight = 13555;
        public const uint CrystalOfDarkness = 13556;
        public const uint IceVeil = 9358;
        public const uint GaiaIntermission = 9326;
    }

    public static class ModelCharaId
    {
        public const uint UsurperIce = 4374;
        public const uint UsurperLight = 4375;
    }

    // The Usurper's Redress into her dragon armor.
    public const uint UsurperDragonBNpcState = 45;

    // Diamond Dust's swap: the Usurper turns to light, the Mirror to ice. Each sends a BNpcState
    // transformation and holds Transfiguration with the matching Transformation row.
    public const uint UsurperLightBNpcState = 44;
    public const uint MirrorIceBNpcState = 17;
    public const ushort TransfigurationStatus = 2273;
    public const int UsurperLightTransformation = 546;
    public const int MirrorIceTransformation = 540;
    public const ushort UsurperDragonTransformation = 547;

    public static class LayoutId
    {
        public const uint Fatebreaker = 0xA55BF4;
        public const uint FatebreakerImage = 0xA55BF5;
        public const uint HaloOfFlame = 0xA55BF6;
        public const uint HaloOfLevin = 0xA55BF7;
        public const uint UsurperP2 = 0xA55BF8;
        public const uint FrozenMirror = 0xA55BF9;
        public const uint HolyLight = 0xA55BFA;
        public const uint OracleP3 = 0xA55BFF;
        public const uint RelativityHourglass = 0xA55C00;
        public const uint UsurperP4 = 0xA55C01;
        public const uint OracleP4 = 0xA55C02;
        public const uint DrachenWanderer = 0xA55C03;
        public const uint PandoraP5 = 0xA55C06;
        public const uint CrystallizeHourglass = 0xA55C04;
        public const uint FragmentOfFate = 0xA55C07;
        public const uint VisionOfRyne = 0xA5AF23;
        public const uint VisionOfGaia = 0xA5AF24;
    }

    public const uint FatebreakerBattleTalk = 0x25EB;
    public const uint UsurperBattleTalk = 0x3209;
    public const uint RyneBattleTalk = 0x2483;
    public const uint GaiaBattleTalk = 0x246E;

    public static class ActionId
    {
        // Unnamed; retail uses it on an actor right before moving it.
        public const uint Unnamed = 40175;
        public const uint UsurperFarewell = 40231;
        // Unnamed; the Oracle uses it before walking back to the centre.
        public const uint OracleReposition = 40117;
        public const uint DrachenArmor = 40186;

        // -- P1 Fatebreaker --
        // Each fire / lightning pair is one cast; the element picks the id.
        public const uint CyclonicBreakFire = 40144;
        public const uint CyclonicBreakLightning = 40148;
        public const uint CyclonicBreakImageFire = 40329;
        public const uint CyclonicBreakImageLightning = 40330;
        public const uint CyclonicBreakBait = 40145;
        public const uint CyclonicBreakRepeat = 40146;
        public const uint CyclonicSinsmoke = 40147;
        public const uint CyclonicSinsmite = 40149;
        public const uint PowderMarkTrail = 40168;
        public const uint BurnMark = 40169;
        public const uint UtopianSkyFire = 40154;
        public const uint UtopianSkyLightning = 40155;
        public const uint BlastingZone = 40157;
        public const uint SinboundFireIII = 40159;
        public const uint SinboundThunderIII = 40160;
        public const uint TurnOfTheHeavensFire = 40150;
        public const uint TurnOfTheHeavensLightning = 40151;
        public const uint BrightfireSmall = 40152;
        public const uint BrightfireLarge = 40153;
        public const uint BurntStrikeWest = 40163;
        public const uint BurnoutWest = 40164;
        public const uint BurntStrikeNorth = 40161;
        public const uint BlastburnNorth = 40162;
        public const uint BoundOfFaith = 40165;
        public const uint BoundOfFaithCharge = 40166;
        public const uint BoundOfFaithSinsmoke = 40167;
        public const uint FloatingFetters = 40171;
        public const uint BurnishedGlory = 40170;
        public const uint FallOfFaithFire = 40137;
        public const uint FallOfFaithLightning = 40140;
        public const uint FallOfFaithChargeImage = 40138;
        public const uint FallOfFaithChargeBoss = 40141;
        public const uint FallOfFaithSinsmite = 40142;
        public const uint BowShock = 40143;
        public const uint Sinblaze = 40156;
        public const uint BurntStrikeFire = 40129;
        public const uint BlastburnTowers = 40130;
        public const uint BurntStrikeLightning = 40133;
        public const uint BurnoutTowers = 40134;
        // Fire then lightning towers, by how many they take.
        public static readonly uint[] FireTower = [40131, 40122, 40123, 40124];
        public static readonly uint[] LightningTower = [40135, 40125, 40126, 40127];
        public const uint UnmitigatedExplosionFire = 40132;
        public const uint UnmitigatedExplosionLightning = 40136;
        public const uint BurnishedGloryEnrage = 40128;
        public const uint FatebreakerAttack = 40116;
        // Unnamed; he plays it as he jumps back to the centre.
        public const uint FatebreakerJump = 40173;

        // -- P2 Diamond Dust --
        public const uint MirrorImage = 40180;
        public const uint DiamondDust = 40197;
        public const uint IcicleImpact = 40198;
        public const uint FrigidStone = 40199;
        public const uint FrigidNeedleCircle = 40200;
        public const uint FrigidNeedleCross = 40201;
        public const uint AxeKick = 40202;
        public const uint ScytheKick = 40203;
        public const uint HouseOfLightDiamondDust = 40206;
        public const uint HeavenlyStrike = 40207;
        public const uint SinboundHolyCast = 40208;
        public const uint SinboundHoly = 40209;
        public const uint ShiningArmor = 40185;
        public const uint FrostArmor = 40184;
        public const uint TwinStillnessFirst = 40193;
        public const uint TwinSilenceFirst = 40194;
        public const uint TwinSilenceSecond = 40195;
        public const uint TwinStillnessSecond = 40196;

        // -- P2 Light Rampant --
        public const uint LightRampant = 40212;
        public const uint BrightHunger = 40213;
        public const uint InescapableIllumination = 40214;
        public const uint RefulgentFate = 40215;
        public const uint Lightsteep = 40216;
        public const uint PowerfulLight = 40217;
        public const uint LuminousHammer = 40218;
        public const uint Burst = 40219;
        public const uint BanishPairsCast = 40220;
        public const uint BanishSpreadCast = 40221;
        public const uint BanishPairs = 40222;
        public const uint BanishSpread = 40223;
        public const uint HouseOfLightCast = 40189;
        public const uint HouseOfLight = 40188;

        // -- P2 Quadruple Slap, Mirror, Mirror --
        public const uint UsurperAttack = 40176;
        public const uint UsurperDragonAttack = 40177;
        public const uint QuadrupleSlap = 40191;
        public const uint QuadrupleSlapSecond = 40192;
        public const uint HallowedRayCast = 40210;
        public const uint HallowedRay = 40211;
        public const uint MirrorMirror = 40179;
        public const uint ReflectedScytheKick = 40204;
        public const uint ReflectedScytheKickCast = 40205;

        // -- Intermission --
        public const uint AbsoluteZero = 40224;
        public const uint AbsoluteZeroHit = 40333;
        public const uint AbsoluteZeroEnrage = 40245;
        public const uint SwellingFrost = 40225;
        public const uint HiemalStorm = 40256;
        public const uint HiemalRay = 40257;
        public const uint SinboundBlizzardCast = 40258;
        public const uint SinboundBlizzard = 40262;
        public const uint EndlessIceAge = 40259;
        public const uint Icecrusher = 40121;
        public const uint Junction = 40226;
        public const uint HellsJudgment = 40265;

        // -- P3 --
        public const uint OracleAttack = 40264;
        public const uint MemorysEnd = 40300;
        public const uint MemorysEndHit = 40335;
        public const uint MemorysEndEnrage = 40305;
        public const uint UltimateRelativity = 40266;
        public const uint Return = 40267;
        public const uint ReturnIV = 40268;
        public const uint SpellInWaitingRefrain = 40269;
        public const uint DarkWaterCast = 40270;
        public const uint DarkWater = 40271;
        public const uint DarkWaterTarget = 40272;
        public const uint DarkEruptionCast = 40273;
        public const uint DarkEruption = 40274;
        public const uint DarkFire = 40276;
        public const uint UnholyDarkness = 40277;
        public const uint Shadoweye = 40278;
        public const uint DarkBlizzard = 40279;
        public const uint DarkAero = 40280;
        public const uint Quietus = 40281;
        public const uint ShockwavePulsar = 40282;
        public const uint ShellCrusherCast = 40286;
        public const uint BlackHalo = 40290;
        public const uint ShellCrusher = 40287;
        public const uint SpiritTakerCast = 40288;
        public const uint SpiritTaker = 40289;
        public const uint SinboundMeltdownCast = 40291;
        public const uint SinboundMeltdownFirst = 40235;
        public const uint SinboundMeltdownRest = 40292;
        public const uint Speed = 40293;
        public const uint Quicken = 40294;
        public const uint Slow = 40295;
        public const uint ApocalypseCast = 40296;
        public const uint Apocalypse = 40297;
        public const uint DarkestDanceCast = 40181;
        public const uint DarkestDance = 40182;
        public const uint DarkestDanceKnockback = 40183;

        // -- P4 --
        public const uint Materialization = 40246;
        public const uint AkhRhaiCast = 40237;
        public const uint AkhRhai = 40238;
        public const uint DarklitDragonsong = 40239;
        public const uint DarklitDragonsongOracle = 40301;
        public const uint PathOfLightCast = 40187;
        public const uint PathOfLight = 40190;
        public const uint HallowedWingsLeft = 40227;
        public const uint HallowedWingsRight = 40228;
        public const uint SomberDanceCast = 40283;
        public const uint SomberDanceFar = 40284;
        public const uint SomberDanceNear = 40285;
        public const uint CrystallizeTimeUsurper = 40240;
        public const uint CrystallizeTimeOracle = 40298;
        public const uint EdgeOfOblivion = 40174;
        public const uint LongingOfTheLost = 40241;
        public const uint JoylessDragonsong = 40242;
        public const uint DrachenWandererDisappear = 40244;
        public const uint Maelstrom = 40299;
        public const uint TidalLightCast = 40251;
        public const uint TidalLightFirst = 40252;
        public const uint TidalLightRest = 40253;
        public const uint HallowedWingsCast = 40229;
        public const uint HallowedWingsKnockback = 40332;
        // Between the two knockbacks, the Usurper switching wings.
        public const uint HallowedWingsSwap = 40230;
        public const uint AkhMornUsurper = 40247;
        public const uint AkhMornUsurperHit = 40248;
        public const uint AkhMornOracle = 40302;
        public const uint AkhMornOracleHit = 40303;
        public const uint MornAfahUsurper = 40249;
        public const uint MornAfahOracle = 40304;
        public const uint MornAfah = 40250;

        // -- P5 --
        public const uint PandoraAttack = 40114;
        public const uint PandoraAutoAttack = 40115;
        public const uint FulgentBlade = 40306;
        public const uint PathOfLightFirst = 40307;
        public const uint PathOfDarknessFirst = 40118;
        public const uint PathOfLightRest = 40308;
        public const uint PathOfDarknessRest = 40309;
        public const uint AkhMornPandora = 40310;
        public const uint AkhMornPandoraLeft = 40311;
        public const uint AkhMornPandoraRight = 40312;
        public const uint ParadiseRegained = 40319;
        public const uint WingsDarkThenLight = 40233;
        public const uint WingsLightThenDark = 40313;
        public const uint WingsCleaveLight = 40314;
        public const uint WingsCleaveDark = 40315;
        public const uint WingsBusterLight = 39879;
        public const uint WingsBusterDark = 39880;
        public const uint ParadiseTowerExplosion = 40320;
        public const uint ParadiseTowerFailure = 40321;
        public const uint PolarizingStrikes = 40316;
        public const uint PolarizingPaths = 40234;
        public const uint CruelPathOfLight = 40317;
        public const uint CruelPathOfDarkness = 40318;
        public const uint CruelPathOfLightEcho = 40119;
        public const uint CruelPathOfDarknessEcho = 40120;
        public const uint PandorasBox = 40326;
        public const uint ParadiseLost = 40327;
        public const uint ParadiseLostEnrage = 40328;
    }

    public static class StatusId
    {
        // UNVERIFIED what it draws: on the Usurper from her encasing until Gaia breaks the Veil.
        public const ushort IceVeilAura = 2056;
        public const ushort Prey = 1051;
        // UNVERIFIED that the client hides a Concealed actor from afar, as Utopian Sky's fog does.
        public const ushort Concealed = 1621;
        public const ushort FloatingFetters = 2304;
        public const ushort BurnishedGloryBleeding = 2951;
        public const ushort FatedBurnMark = 4165;
        public const ushort PowderMarkTrail = 4166;
        public const ushort ThinIce = 911;
        public const ushort Levitation = 1390;
        public const ushort Incurable = 2398;
        public const ushort Lightsteeped = 2257;
        public const ushort Bleeding = 3078;
        public const ushort RefulgentChain = 2253;
        public const ushort RefulgentFate = 2255;
        public const ushort ChainsOfEverlastingLight = 4157;
        public const ushort CurseOfEverlastingLight = 4158;
        public const ushort WeightOfLight = 4159;
        public const ushort Return = 2452;
        public const ushort UnholyDarknessWaiting = 2454;
        public const ushort DarkFireWaiting = 2455;
        public const ushort ShadoweyeWaiting = 2456;
        public const ushort DarkEruptionWaiting = 2460;
        public const ushort DarkWaterWaiting = 2461;
        // Hidden; runs out as its holder's Dark Water countdown marker goes up.
        public const ushort DarkWaterMarkerDelay = 2458;
        public const ushort SpellInWaitingRefrain = 4373;
        public const ushort DarkBlizzardWaiting = 2462;
        public const ushort DarkAeroWaiting = 2463;
        public const ushort ReturnWaiting = 2464;
        public const ushort QuietusWaiting = 4174;
        public const ushort CrystallizeReturnWaiting = 4208;
        public const ushort UsurperReturnWaiting = 4171;
        public const ushort UsurperReturn = 4172;
        public const ushort Stun = 4163;
        // Hidden, with Status VFX row 251; UNVERIFIED that it is the clock over each player.
        public const ushort RelativityClock = 2459;
        public const ushort FireResistanceDownII = 4383;
        // Param 0x15C / 0x10D picks the clockwise / counterclockwise StatusLoopVFX.
        public const ushort HourglassRotation = 2970;
        public const ushort Wyrmclaw = 3263;
        public const ushort Wyrmfang = 3264;
        public const ushort MagicVulnerabilityUp = 2941;
        public const ushort LastBastion = 196;
        public const ushort LandWaker = 863;
        public const ushort DarkForce = 864;
        public const ushort GunmetalSoul = 1931;
        public const ushort LightsDesign = 4160;
        public const ushort DarknessDesign = 4161;
        public const ushort PhysicalVulnerabilityUp = 2940;
        public const ushort LightResistanceDown = 4164;
        public const ushort DarkResistanceDown = 3323;
        public const ushort DeepFreeze = 1150;
        public const ushort VulnerabilityDown = 2198;
        public const ushort Invincibility = 775;
        public const ushort QuadrupleSlapVulnerability = 4162;
    }

    // Thin Ice's param is the slide distance in tenths of a yalm, not a stack count.
    public const ushort ThinIceSlideParam = 320;
    public const ushort HourglassClockwiseParam = 0x15C;
    public const ushort HourglassCounterclockwiseParam = 0x10D;

    public static class TetherId
    {
        public const ushort FaithFire = 249;
        public const ushort FaithLightning = 287;
        public const ushort ChainsOfEverlastingLight = 110;
        public const ushort CurseOfEverlastingLight = 111;
        public const ushort Slow = 133;
        public const ushort Quicken = 134;
        public const ushort WingsDark = 1;
        public const ushort WingsLight = 2;
        public const ushort CrystalToVeil = 8;
        public const ushort GaiaToVeil = 112;
        public const ushort CrystalOfLightToPlayer = 84;
        public const ushort DarknessChannel = 37;
    }

    public static class LockonId
    {
        public const uint PowderMarkTrail = 218;
        public const uint Stack = 62;                // com_share0c
        public const uint Spread = 139;              // target_ae_s5f
        public const uint WaterCountdown = 184;      // m0581trg_dice0h
        public const uint FrigidStone = 345;         // tag_ae5m_8s_0v
        public const uint LuminousHammer = 375;      // target_ae_s7k1
        public const uint HallowedRay = 525;
        public const uint QuadrupleSlap = 218;
        public const uint BlackHalo = 259;
    }

    public static class VfxId
    {
        public const uint ReturnMarker = 1013;       // d1049_returnmark_c0k1
        public const uint TidalLightOrigin = 2269;
    }

    public static class KnockbackId
    {
        // Blastburn: to the right or left of its caster's facing, away from its line.
        public const uint BlastburnRight = 134;
        public const uint BlastburnLeft = 135;
        public const uint HeavenlyStrike = 156;
        public const uint DarkestDance = 201;
        public const uint DarkAero = 139;
        public const uint HallowedWings = 108;
        // UNVERIFIED: no replay has anyone clipped by it; the sheet's one 40y away-from-target row.
        public const uint SpiritTaker = 173;
    }

    public static class VoiceLineId
    {
        public const uint DiamondDust = 8205523;
        public const uint AxeKick = 8205519;
        public const uint ScytheKick = 8205520;
        public const uint TwinStillness = 8205521;
        public const uint TwinSilence = 8205522;
        public const uint LightRampant = 8205524;
        public const uint Banish = 8205525;
        public const uint SpellInWaitingRefrain = 8205572;
        public const uint ShockwavePulsar = 8205574;
        public const uint AkhMorn = 8205529;
        public const uint GaiaIcecrusher = 8205558;
    }

    // The duty director's EventId, which retail's director-bound EObjs carry.
    public const uint DirectorEventId = 0x800375BF;

    public static class EObjId
    {
        // ExportedSG 38437: sgvf_n4gw_b3555.sgb.
        public const uint HolyPuddle = 0x1EBC4F;
        public const uint HiemalRayPuddle = 0x1EA1CB;
        // ExportedSG 38841: sgvf_w_btl_b3566.sgb.
        public const uint DragonPuddle = 0x1EBD41;
        public const uint ApocalypseLight = 0x1EB0FF;
        public const uint ExalineSeam = 0x1EBBF7;
    }

    public static class TimelineId
    {
        // Ultimate Relativity's rewind, played by the carry back to each player's Return.
        public const ushort Rewind = 8488;
        // mon_sp/show/mon_sp006, mon_sp/hide/mon_sp008, mon_sp/hide/mon_sp009.
        public const ushort MirrorShow = 4566;
        public const ushort MirrorHide = 4580;
        public const ushort UsurperHide = 4581;
        public const ushort OracleHide = 4576;
        public const ushort OracleShow = 4564;
        // Played by the Visions as Darklit Dragonsong goes off; what they show is UNVERIFIED.
        public const ushort GaiaDarklit = 3207;
        public const ushort RyneDarklit = 11415;
        public const ushort VisionAppear = 7750;
        public const ushort ImageWarpIn = 0x1E43;
        public const ushort ImageHide = 0x11DF;
        public const ushort ActiveImageHide = 0x11E0;
        public const ushort ImageWarpOut = 0x1E39;
    }
}
