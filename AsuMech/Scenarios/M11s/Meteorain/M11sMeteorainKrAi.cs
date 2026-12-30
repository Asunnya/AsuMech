using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.M11s.Opener;
using static AsuMech.Scenarios.M11s.Meteorain.M11sMeteorainScenario;

namespace AsuMech.Scenarios.M11s.Meteorain;

public sealed class M11sMeteorainKrAi : IScenarioAi<M11sMeteorainState>
{
    public string Name => M11sKr.Name;
    public string? Group => M11sKr.Group;

    private static readonly Vector2 TanksInFrontSouth = new(0f, 4.5f);
    private static readonly Vector2 DpsBehindTheTanks = new(0f, 8f);
    private static readonly Vector2 WestHalfOfTheBoss = new(-1f, 0.5f);
    private static readonly Vector2 EastHalfOfTheBoss = new(1f, 0.5f);
    private static readonly Vector2 SouthwestOfTheBossOutside = new(-3.3f, 1.3f);
    private static readonly Vector2 SouthwestOfTheBossInside = new(-1.5f, 2.7f);

    private static readonly Vector2 ElevenOClock = new(-4.8f, -4.7f);
    private static readonly Vector2 OneOClock = new(3.6f, -3.6f);
    private static readonly Vector2 FiveOClock = new(3.6f, 3.6f);
    private static readonly Vector2 BehindTheElevenOClockMeteor = new(-10f, -10f);
    private static readonly Vector2 SevenOClock = new(-4f, 3.7f);
    private static readonly Vector2 NorthwestCorner = new(-16.3f, -16.1f);

    private static readonly Vector2 BehindTheOneOClockMeteor = new(6.9f, -6.7f);
    private static readonly Vector2 BehindTheFiveOClockMeteor = new(6.2f, 6.2f);
    private static readonly Vector2 BehindTheSevenOClockMeteor = new(-7f, 6.2f);
    private static readonly Vector2 AroundTheFirstExplosion = new(-3f, 5f);
    private static readonly Vector2 InsideTheCornerMeteor = new(-14.6f, -14.6f);
    private static readonly Vector2 BehindTheThreeNorthwestMeteors = new(-18f, -18f);

    private static readonly Vector2 MainTankWaitsWest = new(-6.2f, -0.8f);
    private static readonly Vector2 OffTankWaitsEast = new(7.6f, 3.7f);
    private static readonly Vector2 MainTankWaitsNorth = new(-1.6f, -6.2f);
    private static readonly Vector2 OffTankWaitsWest = new(-6.2f, -1.6f);
    private const float NearTheMeteor = 4f;
    private const float PastWhoeverDropsNext = 1.5f;
    private const float WouldTakeTheTether = 2.2f;
    private static readonly Vector2[][] NextDrops = [[FiveOClock, BehindTheElevenOClockMeteor], [SevenOClock, NorthwestCorner], []];

    private M11sMeteorainState state = null!;

    public void Run(M11sMeteorainState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);
        var fall = MeteorMarkedAt.Select(t => t + MeteorFallsAfter).ToArray();
        var line = FireballCastAt.Select(t => t + FireballLineAfter).ToArray();
        var exploded = line.Select(t => t + MeteorExplodesAfter + MeteorExplosionResolves + 0.2f).ToArray();

        ai.Move(0.5f, () => ByRole(HealersOnTheBossTheRestSouth), jitter: 0f);
        ai.Move(MeteorMarkedAt[0] + 0.2f, () => ByRole(role => role switch
        {
            PartyRole.RegenHealer => ElevenOClock,
            PartyRole.ShieldHealer => OneOClock,
            _ => null,
        }), jitter: 0f, sprint: true);
        ai.Move(fall[0] + 0.15f, () => ByRole(role => role switch
        {
            PartyRole.MainTank or PartyRole.OffTank => InFrontOfTheTetheredMeteor(role, 0),
            PartyRole.MeleeDpsA => WestHalfOfTheBoss,
            PartyRole.PhysRangedDps => EastHalfOfTheBoss,
            _ => BehindTheOneOClockMeteor + M11sOpenerAi.StackOffset(role),
        }), jitter: 0f, sprint: true);
        ai.Move(MeteorMarkedAt[1] + 0.2f, () => ByRole(role => role switch
        {
            PartyRole.MeleeDpsA => FiveOClock,
            PartyRole.PhysRangedDps => BehindTheElevenOClockMeteor,
            _ => null,
        }), jitter: 0f, sprint: true);
        ai.Move(fall[0] + FatalityAfterFall + 0.4f, () => ByRole(role => role switch
        {
            PartyRole.MainTank => MainTankWaitsWest,
            PartyRole.OffTank => OffTankWaitsEast,
            _ => null,
        }), jitter: 0f, sprint: true);
        ai.Move(line[1] + 0.15f, () => ByRole(role => role switch
        {
            PartyRole.MeleeDpsB => SouthwestOfTheBossOutside,
            PartyRole.CasterDps => SouthwestOfTheBossInside,
            _ => null,
        }), jitter: 0f, sprint: true);
        ai.Move(fall[1] + 0.15f, () => ByRole(role => role switch
        {
            PartyRole.PhysRangedDps => AroundTheFirstExplosion,
            PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsB or PartyRole.CasterDps => null,
            _ => BehindTheFiveOClockMeteor + M11sOpenerAi.StackOffset(role),
        }), jitter: 0f, sprint: true);
        ai.Move(MeteorMarkedAt[2] + 0.2f, () => ByRole(role => role switch
        {
            PartyRole.MeleeDpsB => SevenOClock,
            PartyRole.PhysRangedDps => BehindTheFiveOClockMeteor + M11sOpenerAi.StackOffset(role),
            _ => null,
        }), jitter: 0f, sprint: true);
        ai.Move(exploded[1], () => ByRole(role => role.IsTank() ? InFrontOfTheTetheredMeteor(role, 1) : role == PartyRole.CasterDps ? NorthwestCorner : null), jitter: 0f, sprint: true);
        ai.Move(fall[1] + FatalityAfterFall + 0.4f, () => ByRole(role => role switch
        {
            PartyRole.MainTank => MainTankWaitsNorth,
            PartyRole.OffTank => OffTankWaitsWest,
            _ => null,
        }), jitter: 0f, sprint: true);
        ai.Move(fall[2] + 0.15f, () => ByRole(role => role switch
        {
            PartyRole.MainTank or PartyRole.OffTank => null,
            PartyRole.CasterDps => InsideTheCornerMeteor,
            _ => BehindTheSevenOClockMeteor + M11sOpenerAi.StackOffset(role),
        }), jitter: 0f, sprint: true);
        ai.Move(exploded[2], () => ByRole(role => role.IsTank() ? InFrontOfTheTetheredMeteor(role, 2) : null), jitter: 0f, sprint: true);
        ai.Move(line[3] + 0.15f, () => ByRole(role => BehindTheThreeNorthwestMeteors + M11sOpenerAi.StackOffset(role)), jitter: 0f, sprint: true);
    }

    private static Vector2? HealersOnTheBossTheRestSouth(PartyRole role) => role switch
    {
        PartyRole.RegenHealer => WestHalfOfTheBoss,
        PartyRole.ShieldHealer => EastHalfOfTheBoss,
        PartyRole.MainTank or PartyRole.OffTank => TanksInFrontSouth + M11sOpenerAi.StackOffset(role),
        _ => DpsBehindTheTanks + M11sOpenerAi.StackOffset(role),
    };

    private Vector2? InFrontOfTheTetheredMeteor(PartyRole role, int set)
    {
        var tethered = state.TetheredMeteors(set).OrderBy(t => Vector3.Distance(t.Meteor, new Vector3(ElevenOClock.X, 0f, ElevenOClock.Y))).ToList();
        if (tethered.Count == 0) return null;
        var (side, meteor) = role == PartyRole.MainTank ? tethered[0] : tethered[^1];
        var shade = M11sMeteorainState.ShadeSpot(side);
        var from = new Vector2(meteor.X, meteor.Z);
        var towardTheShade = Vector2.Normalize(new Vector2(shade.X, shade.Z) - from);
        var reach = NearTheMeteor;
        foreach (var drop in NextDrops[set])
        {
            var along = Vector2.Dot(drop - from, towardTheShade);
            if (along > 0f && Vector2.Distance(drop, from + along * towardTheShade) < WouldTakeTheTether)
                reach = MathF.Max(reach, along + PastWhoeverDropsNext);
        }
        return from + reach * towardTheShade;
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
