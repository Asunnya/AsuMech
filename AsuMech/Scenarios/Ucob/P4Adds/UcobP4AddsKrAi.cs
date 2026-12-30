using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Ucob.UcobConstants;
using Scenario = AsuMech.Scenarios.Ucob.P4Adds.UcobP4AddsScenario;
using State = AsuMech.Scenarios.Ucob.P4Adds.UcobP4AddsState;

namespace AsuMech.Scenarios.Ucob.P4Adds;

public sealed class UcobP4AddsKrAi : UcobP4AddsTuuflessAi
{
    public override string Name => "KR";
    public override UcobMarkers Markers => UcobMarkers.Korean;

    private const float AfterTheLastQuoteMove = 0.05f;

    private static readonly Vector2 LeftTankSpot = new(-3.7f, -17f);
    private static readonly Vector2 RightTankSpot = new(3.7f, -17f);
    private static readonly Dictionary<PartyRole, Vector2> InsideTheTopNeurolinks = new()
    {
        [MeleeDpsA] = new(-1.5f, -7f), [MeleeDpsB] = new(1.5f, -7f),
        [RegenHealer] = new(-2f, -5f), [ShieldHealer] = new(2f, -5f),
        [CasterDps] = new(0f, -6f), [PhysRangedDps] = new(-5f, -4f),
    };
    private static readonly Dictionary<PartyRole, Vector2> HealersOnTheUpperRim = new()
    {
        [RegenHealer] = new(-15f, -11.8f), [ShieldHealer] = new(15f, -11.8f),
    };
    private static readonly Dictionary<PartyRole, Vector2> MeleeBetweenTankAndHealerRangedOffThePuddles = new()
    {
        [MeleeDpsA] = new(-10f, -16.4f), [MeleeDpsB] = new(10f, -16.4f),
        [PhysRangedDps] = new(15f, 4f), [CasterDps] = new(15f, 4f),
    };
    private static readonly Vector2 BetweenOneAndC = new(-15.8f, -3.2f);
    private static readonly Vector2 ShortOfMarkerFour = new(-7.6f, 5.7f);
    private static readonly Vector2 AwayFromThePuddles = new(0f, -4f);
    private static readonly Vector2 EastOfThePuddles = new(3f, 7f);
    private static readonly Vector2[] DiagonallyTowardMarkerFour =
        [.. Enumerable.Range(0, 5).Select(i => Vector2.Lerp(BetweenOneAndC, ShortOfMarkerFour, i / 4f)), EastOfThePuddles];

    private static readonly Vector2 NaelTankSpread = new(0f, -7.4f);
    private static readonly Vector2 TwintaniaTankSpread = Vector2.Zero;
    private static readonly Dictionary<PartyRole, Vector2> SpreadAroundTheCentre = new()
    {
        [MeleeDpsA] = new(-6f, -5.9f), [MeleeDpsB] = new(6f, -5.9f),
        [RegenHealer] = new(-7.8f, 0f), [ShieldHealer] = new(7.8f, 0f),
        [PhysRangedDps] = new(-5.6f, 6.9f), [CasterDps] = new(5.6f, 6.9f),
    };
    private static readonly Vector2 NaelTankOffHisTwister = new(0f, -12f);
    private static readonly Vector2 TwintaniaTankOffHisTwister = new(-3f, -3.8f);
    private static readonly Dictionary<PartyRole, Vector2> RoundTheOutsideTowardTwelve = new()
    {
        [MeleeDpsA] = new(-8f, -11f), [MeleeDpsB] = new(8f, -11f),
        [RegenHealer] = new(-12.5f, -6f), [ShieldHealer] = new(12.5f, -6f),
        [PhysRangedDps] = new(-12.5f, 3f), [CasterDps] = new(12.5f, 3f),
    };

    protected override Dictionary<PartyRole, Vector2> UptimeAround => InsideTheTopNeurolinks;
    protected override Dictionary<PartyRole, Vector2> HealersAtTheHatches => HealersOnTheUpperRim;
    protected override Dictionary<PartyRole, Vector2> UnmarkedDpsAtTheHatches => MeleeBetweenTankAndHealerRangedOffThePuddles;
    protected override Vector2[] LiquidHellPath => DiagonallyTowardMarkerFour;
    protected override Vector2 WaitBesideTheBottomNeurolink => BottomNeurolink + new Vector2(AddsNeurolinks.Radius + 0.4f, 0f);

    public override void Run(State stateParam, SimWorld worldParam)
    {
        stateParam.StratPutsOnTwintania(OffTank);
        base.Run(stateParam, worldParam);

        foreach (var moves in Scenario.QuoteMoves)
            ai.Move(moves[^1] + AfterTheLastQuoteMove, () => AiMove.Create(SpreadForRavenDive()).NaturalOrder(), jitter: 0f, sprint: true);
        ai.UseAction(Scenario.AggroSwap, state.NaelTank, Enmity.ProvokeActionId, () => UcobSim.FindEnemy(world, BNpcBaseId.Twintania));
        ai.UseAction(Scenario.AggroSwap, state.TwintaniaTank, Enmity.ProvokeActionId, () => UcobSim.FindEnemy(world, BNpcBaseId.NaelDeusDarnus));
    }

    protected override Vector2 StepOffTheHatchTwister(Vector2 at) => IsBesideThePuddles(at) ? at + AwayFromThePuddles : base.StepOffTheHatchTwister(at);

    private static bool IsBesideThePuddles(Vector2 at) => Vector2.Distance(at, TopLeftNeurolink) <= AddsNeurolinks.Radius;

    protected override Vector2 TankSpot(PartyRole tank, float at) => tank == state.TwintaniaTank ? LeftTankSpot : RightTankSpot;

    protected override Vector2?[] SpreadForRavenDive() => WithTanks(SpreadAroundTheCentre, NaelTankSpread, TwintaniaTankSpread);

    protected override Vector2?[] StepOffTheQuoteTwisters() => WithTanks(RoundTheOutsideTowardTwelve, NaelTankOffHisTwister, TwintaniaTankOffHisTwister);

    protected override Dictionary<PartyRole, float> DegreesFromInwardAroundNael()
    {
        var twintaniaTank = Scenario.TwintaniaHolder(state, world.Events.Elapsed);
        return new()
        {
            [Scenario.NaelHolder(state, world.Events.Elapsed)] = 0f,
            [twintaniaTank] = twintaniaTank == state.TwintaniaTank ? -80f : 80f,
            [PhysRangedDps] = -20f, [CasterDps] = 20f,
            [RegenHealer] = -40f, [ShieldHealer] = 40f,
            [MeleeDpsA] = -60f, [MeleeDpsB] = 60f,
        };
    }

    private Vector2?[] WithTanks(Dictionary<PartyRole, Vector2> others, Vector2 naelTank, Vector2 twintaniaTank)
    {
        var spots = new Vector2?[8];
        foreach (var (role, spot) in others) spots[(int)role] = spot;
        spots[(int)Scenario.NaelHolder(state, world.Events.Elapsed)] = naelTank;
        spots[(int)Scenario.TwintaniaHolder(state, world.Events.Elapsed)] = twintaniaTank;
        return spots;
    }
}
