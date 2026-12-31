using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Legacy;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Umad.P5Orchestra.UmadP5OrchestraScenario;
using static AsuMech.Scenarios.Umad.UmadConstants;

namespace AsuMech.Scenarios.Umad.P5Orchestra;

public sealed class UmadP5OrchestraAi : IScenarioAi<UmadP5OrchestraState>
{
    private sealed record Seats(Vector2 MainTank, Vector2 OffTank, Vector2 RegenHealer, Vector2 ShieldHealer, Vector2 MeleeA, Vector2 MeleeB, Vector2 Ranged, Vector2 Caster)
    {
        public Vector2 this[PartyRole role] => role switch
        {
            PartyRole.MainTank => MainTank,
            PartyRole.OffTank => OffTank,
            PartyRole.RegenHealer => RegenHealer,
            PartyRole.ShieldHealer => ShieldHealer,
            PartyRole.MeleeDpsA => MeleeA,
            PartyRole.MeleeDpsB => MeleeB,
            PartyRole.PhysRangedDps => Ranged,
            _ => Caster,
        };
    }

    private sealed record Layout(Seats FirstRing, Seats SecondRing)
    {
        public Vector2[]? BaitsWestToEast { get; init; }
        public Vector2 TanksShare { get; init; } = new(0f, -9f);
        public Vector2 HolyTank { get; init; } = new(0f, -8.7f);
        public Vector2 FlareTank { get; init; } = new(0f, -18.2f);
        public Vector2 PartySouth { get; init; } = new(0f, 11.2f);
        public Vector2 AutosTank { get; init; } = new(0f, -8.7f);
        public Vector2 AutosHealers { get; init; } = new(-6.6f, 4.7f);
        public Vector2 AutosDps { get; init; } = new(6.1f, 4.6f);
        public Vector2 AutosOtherTank { get; init; } = new(6.3f, -7.5f);
        public bool TanksShareEveryAuto { get; init; }
        public bool OffTankTakesTheFirstFlare { get; init; }
    }

    private static readonly Seats KrRing = new(new(-3.6f, -9.3f), new(3.8f, -9f), new(-3.7f, 9f), new(3.7f, 9.1f), new(-9.2f, 3.6f), new(9f, 3.6f), new(-9.2f, -4.3f), new(9f, -3.5f));
    private static readonly Seats YanRing = new(new(-3.8f, -9.4f), new(3.8f, -9.4f), new(-9.2f, 3.8f), new(9.2f, 3.8f), new(-3.8f, 9f), new(3.8f, 9f), new(-9.2f, -3.8f), new(9.2f, -3.8f));

    public static UmadP5OrchestraAi Standard => new("Standard", "NA", new Layout(
        new(new(3.3f, -9.1f), new(-3.3f, -9.2f), new(-4.3f, 10.6f), new(4.2f, 10.4f), new(-9.6f, -2.1f), new(8.8f, -2.3f), new(-9.1f, 4.1f), new(8.5f, 3.9f)),
        new(new(-3.3f, -9.2f), new(3.3f, -9.1f), new(3.8f, 11f), new(-4f, 11.2f), new(8.6f, -2.7f), new(-10f, -3.1f), new(9.3f, 3.7f), new(-10.2f, 4.1f)))
    {
        BaitsWestToEast = [new(-6.7f, 0.3f), new(-1.3f, 7.4f), new(5.7f, 0.2f)],
        FlareTank = new(0f, -17.6f),
        AutosHealers = new(-8f, 5.2f),
        AutosDps = new(7.6f, 5.9f),
    });

    public static UmadP5OrchestraAi Lpdu => new("EU · LPDU", "EU", new Layout(
        new(new(-3.9f, -10.2f), new(4.2f, -10.3f), new(10.7f, 4f), new(-10.9f, 3.9f), new(-4.7f, 10.6f), new(4.1f, 10.6f), new(-10.7f, -4.1f), new(10.9f, -4.5f)),
        new(new(-3.9f, -10.2f), new(4.2f, -10.3f), new(10.7f, 4f), new(-10.9f, 3.9f), new(-4.7f, 10.6f), new(4.1f, 10.6f), new(10.9f, -4.5f), new(-10.7f, -4.1f)))
    {
        BaitsWestToEast = [new(-6.7f, 0.1f), new(0f, 6.9f), new(6.6f, 0f)],
        PartySouth = new(0f, 12.5f),
        HolyTank = new(0f, -7.6f),
        AutosTank = new(0f, -7.8f),
        AutosOtherTank = new(3.7f, -7.6f),
    });

    public static UmadP5OrchestraAi Yan => new("Yan", "JP", new Layout(YanRing, YanRing)
    {
        AutosTank = new(0f, -8.2f),
        TanksShareEveryAuto = true,
        OffTankTakesTheFirstFlare = true,
    });

    public static UmadP5OrchestraAi Kr => new("KR · 09STOP", "KR", new Layout(KrRing, KrRing)
    {
        TanksShare = new(0f, -9.8f),
        PartySouth = new(0f, 10.4f),
    });

    private const float BaitRadius = 7.6f;
    private const float SteppedOutRadius = 13.5f;
    private const float InvulnSeconds = 10f;

    private readonly Layout layout;
    private UmadP5OrchestraState state = null!;
    private SimWorld world = null!;
    private PartyRole holyTank;

    private UmadP5OrchestraAi(string name, string group, Layout layout)
    {
        Name = name;
        Group = group;
        this.layout = layout;
    }

    public string Name { get; }
    public string Group { get; }

    public void Run(UmadP5OrchestraState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        holyTank = PlannedFlareTank == MainTank ? OffTank : MainTank;
        var ai = new AiManager(world);

        ai.Move(CastAt + 0.5f, SpreadOnTheRing, arrivalTime: FirstHitAt - 1.5f);
        world.Events.Add(CastAt + 1f, FlareTankHoldsKefka);
        ai.Move(FirstHitAt + 0.15f, TradePlacesForTheSecondHolies, sprint: true);
        world.Events.Add(SurpriseAt + 0.7f, HolyTankProvokes);
        ai.Move(SecondHitAt + 0.15f, HolyTankNorthFlareTankOutPartySouth, sprint: true, live: true);
        world.Events.Add(SurpriseAt + SurpriseSeconds - 1.6f, HolyTankInvulns);
        ai.Move(SurpriseAt + SurpriseSeconds + 0.4f, TankNorthHealersSouthwestDpsSoutheast, sprint: true, live: true);
        if (state.IsSecond) ai.Move(FellForcesAt[1] + 0.3f, TanksShareTheLastAuto);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(PerRole.All.Select(at).ToArray()).NaturalOrder();

    private Seats Ring => state.IsSecond ? layout.SecondRing : layout.FirstRing;

    private PartyRole PlannedFlareTank => state.IsSecond == layout.OffTankTakesTheFirstFlare ? MainTank : OffTank;

    private PartyRole? TankWithSurpriseHoly()
        => new[] { MainTank, OffTank }.Where(r => world.Party.Get(r)?.HasStatus(StatusId.SurpriseHoly) == true).Select(r => (PartyRole?)r).FirstOrDefault();

    private IAiMove SpreadOnTheRing() => ByRole(role => Ring[role]);

    private IAiMove TradePlacesForTheSecondHolies() => ByRole(role
        => role.IsTank() ? layout.TanksShare
            : state.FirstHolies.Contains(role) ? SteppedOutRadius * Vector2.Normalize(Ring[role])
            : BaitSpot(role));

    private Vector2 BaitSpot(PartyRole role)
    {
        if (layout.BaitsWestToEast is not { } baits) return BaitRadius * Vector2.Normalize(Ring[role]);
        var unhitWestToEast = UmadP5OrchestraState.NonTanks.Except(state.FirstHolies).OrderBy(r => WestToEastThroughSouth(Ring[r])).ToList();
        return baits[unhitWestToEast.IndexOf(role)];
    }

    private static float WestToEastThroughSouth(Vector2 at) => MathF.Atan2(at.X, at.Y);

    private IAiMove HolyTankNorthFlareTankOutPartySouth()
        => ByRole(role => role == holyTank ? layout.HolyTank : role.IsTank() ? layout.FlareTank : layout.PartySouth + SideBySide(role));

    private static Vector2 SideBySide(PartyRole role) => new((Array.IndexOf(UmadP5OrchestraState.NonTanks, role) - 2.5f) * 1.2f, 0f);

    private IAiMove TankNorthHealersSouthwestDpsSoutheast()
        => ByRole(role => role == holyTank || layout.TanksShareEveryAuto && role.IsTank() ? layout.AutosTank
            : role.IsTank() ? layout.AutosOtherTank
            : role.IsDps() ? layout.AutosDps
            : layout.AutosHealers);

    private IAiMove TanksShareTheLastAuto() => ByRole(role => role.IsTank() ? layout.AutosTank : null);

    private void FlareTankHoldsKefka()
    {
        if (layout.OffTankTakesTheFirstFlare) Provoke(PlannedFlareTank);
    }

    private void HolyTankProvokes()
    {
        holyTank = TankWithSurpriseHoly() ?? holyTank;
        Provoke(holyTank);
    }

    private void Provoke(PartyRole role)
    {
        if (BotTank(role) is { } tank) world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.KefkaP5)?.Provoke(tank);
    }

    private void HolyTankInvulns()
    {
        if (BotTank(holyTank) is { } tank) DamageSolver.GiveBotInvuln(tank, InvulnSeconds);
    }

    private SimCharacter? BotTank(PartyRole role)
        => world.Party.Get(role) is { } tank && tank.IsAlive() && world.Party.IsBotDriven(tank) ? tank : null;
}
