using System.Collections.Generic;
using System.Linq;
using AsuMech.Scenarios.Dsr.P1Knights;
using AsuMech.Scenarios.Dsr.P2Thordan;
using AsuMech.Scenarios.Dsr.P3Nidhogg;
using AsuMech.Scenarios.Dsr.P4Eyes;
using AsuMech.Scenarios.Dsr.P5Wrath;
using AsuMech.Scenarios.Dsr.P5Death;
using AsuMech.Scenarios.Dsr.P6DoubleDragons;
using AsuMech.Scenarios.Dsr.P7DragonKing;
using AsuMech.Scenarios.M10s.AlleyOopTwo;
using AsuMech.Scenarios.M10s.ArenaSplit;
using AsuMech.Scenarios.M10s.DeepAerial;
using AsuMech.Scenarios.M10s.DeepVarial;
using AsuMech.Scenarios.M10s.InsaneAir;
using AsuMech.Scenarios.M10s.Opener;
using AsuMech.Scenarios.M10s.SickestTakeoff;
using AsuMech.Scenarios.M10s.Snaking;
using AsuMech.Scenarios.M10s.XtremeSnaking;
using AsuMech.Scenarios.M11s.ArenaSplit;
using AsuMech.Scenarios.M11s.Ecliptic;
using AsuMech.Scenarios.M11s.Meteorain;
using AsuMech.Scenarios.M11s.Opener;
using AsuMech.Scenarios.M11s.OrbitalOmen;
using AsuMech.Scenarios.M11s.UltimateWeapons;
using AsuMech.Scenarios.M12s.Act1;
using AsuMech.Scenarios.M12s.Opener;
using AsuMech.Scenarios.M12s.CurtainCall;
using AsuMech.Scenarios.M12s.Slaughtershed;
using AsuMech.Scenarios.M12s.Replication1;
using AsuMech.Scenarios.M12s.Act2;
using AsuMech.Scenarios.M12s.Act3;
using AsuMech.Scenarios.M12s.MutatingCells;
using AsuMech.Scenarios.M12s.Replication2;
using AsuMech.Scenarios.M12s.Finale;
using AsuMech.Scenarios.M12s.IdyllicDream;
using AsuMech.Scenarios.M9s.Aetherletting;
using AsuMech.Scenarios.M9s.Coffinmaker;
using AsuMech.Scenarios.M9s.Deathmatch;
using AsuMech.Scenarios.M9s.Final;
using AsuMech.Scenarios.M9s.Flails;
using AsuMech.Scenarios.M9s.HellInACell;
using AsuMech.Scenarios.M9s.VampStomp;
using AsuMech.Scenarios.M9s.VampStomp2;
using AsuMech.Scenarios.Fru.IntermissionIceVeil;
using AsuMech.Scenarios.Fru.P1FallOfFaith;
using AsuMech.Scenarios.Fru.P1TurnOfTheHeavens;
using AsuMech.Scenarios.Fru.P1UtopianSky;
using AsuMech.Scenarios.Fru.P2DiamondDust;
using AsuMech.Scenarios.Fru.P2LightRampant;
using AsuMech.Scenarios.Fru.P2MirrorMirror;
using AsuMech.Scenarios.Fru.P2QuadrupleSlap;
using AsuMech.Scenarios.Fru.P3Apocalypse;
using AsuMech.Scenarios.Fru.P3UltimateRelativity;
using AsuMech.Scenarios.Fru.P4CrystallizeTime;
using AsuMech.Scenarios.Fru.P4DarklitDragonsong;
using AsuMech.Scenarios.Fru.P4Materialization;
using AsuMech.Scenarios.Fru.P5FulgentBlade;
using AsuMech.Scenarios.Fru.P5PandorasBox;
using AsuMech.Scenarios.Fru.P5ParadiseLost;
using AsuMech.Scenarios.Fru.P5ParadiseRegained;
using AsuMech.Scenarios.Top.P1Pantokrator;
using AsuMech.Scenarios.Top.P1ProgramLoop;
using AsuMech.Scenarios.Top.P2PartySynergy;
using AsuMech.Scenarios.Top.P3HelloWorld;
using AsuMech.Scenarios.Top.P3Intermission;
using AsuMech.Scenarios.Top.P3Monitors;
using AsuMech.Scenarios.Top.P4BlueScreen;
using AsuMech.Scenarios.Top.P5Delta;
using AsuMech.Scenarios.Top.P5Omega;
using AsuMech.Scenarios.Top.P5Sigma;
using AsuMech.Scenarios.Tea.P1LivingLiquid;
using AsuMech.Scenarios.Tea.I1LimitCut;
using AsuMech.Scenarios.Tea.I2TemporalStasis;
using AsuMech.Scenarios.Tea.P2BjCc;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using AsuMech.Scenarios.Tea.P4PerfectAlexander;
using AsuMech.Scenarios.Top.P6AlphaOmega;
using AsuMech.Scenarios.Top.P6WaveCannon2;
using AsuMech.Scenarios.Ucob.P1Twintania;
using AsuMech.Scenarios.Ucob.P2Nael;
using AsuMech.Scenarios.Ucob.P3Blackfire;
using AsuMech.Scenarios.Ucob.P3Quickmarch;
using AsuMech.Scenarios.Ucob.P3SeventhUmbralEra;
using AsuMech.Scenarios.Ucob.P3Fellruin;
using AsuMech.Scenarios.Ucob.P3Heavensfall;
using AsuMech.Scenarios.Ucob.P3GrandOctet;
using AsuMech.Scenarios.Ucob.P3Tenstrike;
using AsuMech.Scenarios.Ucob.P4Adds;
using AsuMech.Scenarios.Ucob.P5Exaflares;
using AsuMech.Scenarios.Ucob.P5GoldenBahamut;
using AsuMech.Scenarios.Ucob.P5PhoenixTransition;
using AsuMech.Scenarios.Umad;
using AsuMech.Scenarios.Umad.P1Opening;
using AsuMech.Scenarios.Umad.P1TeleTrouncing;
using AsuMech.Scenarios.Umad.P2Forsaken;
using AsuMech.Scenarios.Umad.P2Trines;
using AsuMech.Scenarios.Umad.P3BlackHole;
using AsuMech.Scenarios.Umad.P3DecisiveBattle;
using AsuMech.Scenarios.Umad.P3LimitCut;
using AsuMech.Scenarios.Umad.P4KefkaSays;
using AsuMech.Scenarios.Umad.P5Celestriad;
using AsuMech.Scenarios.Umad.P5Exaflares;
using AsuMech.Scenarios.Umad.P5Flood;
using AsuMech.Scenarios.Uwu.P1Garuda;
using AsuMech.Scenarios.Uwu.P2Ifrit;
using AsuMech.Scenarios.Uwu.P3Titan;
using AsuMech.Scenarios.Uwu.PrimalRoulette;
using AsuMech.Scenarios.Uwu.UltimateAnnihilation;
using AsuMech.Scenarios.Uwu.UltimatePredation;
using AsuMech.Scenarios.Uwu.UltimateSuppression;

namespace AsuMech.Scenarios;

// Every runnable scenario, in menu order, plus the zone -> phase -> scenario tree derived from it in
// first-appearance order. Fresh instances per Create: a scenario holds its run state.
public sealed class ScenarioCatalog
{
    public IReadOnlyList<IScenario> Scenarios { get; }
    public IReadOnlyList<IZone> Zones { get; }
    private readonly Dictionary<IZone, IReadOnlyList<IPhase>> phasesByZone;
    private readonly Dictionary<IPhase, IReadOnlyList<IScenario>> scenariosByPhase;
    private readonly Dictionary<IZone, IReadOnlyList<IReadOnlyList<IScenario>>> partsByZone = new();

    private ScenarioCatalog(IReadOnlyList<IScenario> scenarios)
    {
        Scenarios = scenarios;
        var zones = new List<IZone>();
        var phases = new Dictionary<IZone, List<IPhase>>();
        var byPhase = new Dictionary<IPhase, List<IScenario>>();
        foreach (var scenario in scenarios)
        {
            var phase = scenario.Phase;
            var zone = phase.Zone;
            if (!phases.TryGetValue(zone, out var zonePhases))
            {
                zonePhases = [];
                phases[zone] = zonePhases;
                zones.Add(zone);
            }
            if (!zonePhases.Contains(phase)) zonePhases.Add(phase);
            if (!byPhase.TryGetValue(phase, out var phaseScenarios))
            {
                phaseScenarios = [];
                byPhase[phase] = phaseScenarios;
            }
            phaseScenarios.Add(scenario);
        }
        Zones = zones;
        phasesByZone = phases.ToDictionary(kv => kv.Key, IReadOnlyList<IPhase> (kv) => kv.Value);
        scenariosByPhase = byPhase.ToDictionary(kv => kv.Key, IReadOnlyList<IScenario> (kv) => kv.Value);
        foreach (var zone in zones) partsByZone[zone] = GroupParts(zone, FightOf(zone));
    }

    // An ultimate's phase is picked first, then one of its parts; phases split across Phase
    // objects (TOP's intermission, P6 continued) still share the name the fight gives them.
    private static IReadOnlyList<IReadOnlyList<IScenario>> GroupParts(IZone zone, IReadOnlyList<IScenario> fight)
    {
        var groups = new List<List<IScenario>>();
        foreach (var scenario in fight)
        {
            if (zone.Category == IZone.Ultimate && groups.Count > 0 && groups[^1][0].Phase.Name is { Length: > 0 } name && scenario.Phase.Name == name)
                groups[^1].Add(scenario);
            else
                groups.Add([scenario]);
        }
        return groups.Select(IReadOnlyList<IScenario> (g) => g).ToList();
    }

    public IReadOnlyList<IPhase> PhasesOf(IZone zone) => phasesByZone[zone];
    public IReadOnlyList<IScenario> ScenariosOf(IPhase phase) => scenariosByPhase[phase];

    // The fight as the menu offers it: one entry per phase, each holding its parts in fight order.
    public IReadOnlyList<IReadOnlyList<IScenario>> PhaseGroupsOf(IZone zone) => partsByZone[zone];

    public IReadOnlyList<IScenario> PartsOf(IScenario scenario)
        => partsByZone[scenario.Phase.Zone].First(g => g.Contains(scenario));

    // The fight's scenarios in the order the fight plays them.
    public IReadOnlyList<IScenario> FightOf(IZone zone) => PhasesOf(zone).SelectMany(ScenariosOf).ToList();

    public static ScenarioCatalog Create() => new(
    [
        new UmadP1OpeningScenario(),
        new UmadP1TeleTrouncingScenario(),
        new UmadP2ForsakenScenario(),
        new UmadP2TrinesScenario(),
        new UmadP3DecisiveBattleScenario(),
        new UmadP3LimitCutScenario(),
        new UmadP3BlackHoleScenario(),
        new UmadP4KefkaSaysScenario(),
        new UmadP5FloodScenario(),
        new UmadP5CelestriadScenario(),
        new UmadP5ExaflaresScenario(),
        new UmadP5ForsakenNull(),
        new FruP1UtopianSkyScenario(),
        new FruP1TurnOfTheHeavensScenario(),
        new FruP1FallOfFaithScenario(),
        new FruP2QuadrupleSlapScenario(),
        new FruP2DiamondDustScenario(),
        new FruP2MirrorMirrorScenario(),
        new FruP2LightRampantScenario(),
        new FruIceVeilScenario(),
        new FruP3UltimateRelativityScenario(),
        new FruP3ApocalypseScenario(),
        new FruP4MaterializationScenario(),
        new FruP4DarklitDragonsongScenario(),
        new FruP4CrystallizeTimeScenario(),
        new FruP5FulgentBladeScenario(),
        new FruP5ParadiseRegainedScenario(),
        new FruP5PandorasBoxScenario(),
        new FruP5FulgentBlade2Scenario(),
        new FruP5ParadiseRegained2Scenario(),
        new FruP5FulgentBlade3Scenario(),
        new FruP5ParadiseLostScenario(),
        new TopP1ProgramLoopScenario(),
        new TopP1PantokratorScenario(),
        new TopP2PartySynergyScenario(),
        new TopP3IntermissionScenario(),
        new TopP3HelloWorldScenario(),
        new TopP3MonitorsScenario(),
        new TopP4BlueScreenScenario(),
        new TopP5DeltaScenario(),
        new TopP5SigmaScenario(),
        new TopP5OmegaScenario(),
        new TopP6WaveCannon2Scenario(),
        new TopP6AlphaOmegaScenario(),
        new UwuP1GarudaScenario(),
        new UwuP2IfritScenario(),
        new UwuP3TitanScenario(),
        new UwuP3TitanGaolsScenario(),
        new UltimatePredationScenario(),
        new UltimateAnnihilationScenario(),
        new UltimateSuppressionScenario(),
        new PrimalRouletteScenario(),
        new TeaP1LivingLiquidScenario(),
        new TeaI1LimitCutScenario(),
        new TeaP2BjCcScenario(),
        new TeaI2TemporalStasisScenario(),
        new TeaP3AlexanderPrimeScenario(),
        new TeaP4PerfectAlexanderScenario(),
        new UcobP1TwintaniaScenario(),
        new UcobP2NaelScenario(),
        new UcobP3SeventhUmbralEraScenario(),
        new UcobP3QuickmarchScenario(),
        new UcobP3BlackfireScenario(),
        new UcobP3FellruinScenario(),
        new UcobP3HeavensfallScenario(),
        new UcobP3TenstrikeScenario(),
        new UcobP3GrandOctetScenario(),
        new UcobP4AddsScenario(),
        new UcobP5ExaflaresScenario(),
        new UcobP5PhoenixTransitionScenario(),
        new UcobP5GoldenBahamutScenario(),
        new DsrP1KnightsScenario(),
        new DsrP2ThordanScenario(),
        new DsrP3NidhoggScenario(),
        new DsrP4EyesScenario(),
        new DsrP5WrathScenario(),
        new DsrP5DeathScenario(),
        new DsrP6DoubleDragonsScenario(),
        new DsrP6CauterizeScenario(),
        new DsrP7DragonKingScenario(),
        new M9sVampStompScenario(),
        new M9sCoffinmakerScenario(),
        new M9sAetherlettingScenario(),
        new M9sVampStomp2Scenario(),
        new M9sFlailsScenario(),
        new M9sHellInACellScenario(),
        new M9sDeathmatchScenario(),
        new M9sFinalScenario(),
        new M10sOpenerScenario(),
        new M10sSickestTakeoffScenario(),
        new M10sInsaneAirScenario(),
        new M10sSnakingScenario(),
        new M10sDeepVarialScenario(),
        new M10sDeepAerialScenario(),
        new M10sArenaSplitScenario(),
        new M10sXtremeSnakingScenario(),
        new M10sAlleyOopTwoScenario(),
        new M11sOpenerScenario(),
        new M11sUltimateWeaponsScenario(),
        new M11sOrbitalOmenScenario(),
        new M11sMeteorainScenario(),
        new M11sArenaSplitScenario(),
        new M11sEclipticScenario(),
        new M12sOpenerScenario(),
        new M12sAct1Scenario(),
        new M12sAct2Scenario(),
        new M12sAct3Scenario(),
        new M12sCurtainCallScenario(),
        new M12sSlaughtershedScenario(),
        new M12sReplication1Scenario(),
        new M12sReplication2Scenario(),
        new M12sMutatingCellsScenario(),
        new M12sIdyllicDreamScenario(),
        new M12sFinaleScenario(),
    ]);
}
