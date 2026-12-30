using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.M11s.Opener.M11sOpenerScenario;

namespace AsuMech.Scenarios.M11s.Opener;

public sealed class M11sOpenerKrAi : IScenarioAi<M11sOpenerState>
{
    public string Name => M11sKr.Name;
    public string? Group => M11sKr.Group;

    private static readonly Vector2 TanksInFront = new(0f, -5f);
    private static readonly Vector2 PartyBehind = new(0f, 7f);
    private static readonly Vector2 WaitInTheMiddle = new(0f, 2f);
    private static readonly Vector2 StackBetweenTheBossAndTheMiddle = new(-3.8f, -6.2f);
    private const float PuddleClearance = 6.8f;

    private M11sOpenerState state = null!;

    public void Run(M11sOpenerState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(TanksInFrontPartyBehind));
        ai.Move(TrophyCastAt + 0.4f, () => ByRole(role => RawSteelSpot(role, state.AxeTrophyFirst)), jitter: 0f);
        ai.Move(RawSteelHitAt + 0.8f, () => ByRole(role => WaitInTheMiddle + M11sOpenerAi.StackOffset(role)));
        for (var s = 0; s < 2; s++)
        {
            var set = s;
            var toFirstWeaponAt = set == 0 ? AssaultCastAt[0] + 1f : CometCastAt[0] + CometResolves + 0.1f;
            ai.Move(toFirstWeaponAt, () => ByRole(role => WeaponSpot(role, set, 0)), jitter: 0f, sprint: true);
            for (var i = 1; i < 3; i++)
            {
                var index = i;
                ai.Move(StrikeAt[set][index - 1] + StrikeResolves + 0.1f, () => ByRole(role => WeaponSpot(role, set, index)), jitter: 0f, sprint: true);
            }
        }
        ai.Move(VoidStardustCastAt, () => ByRole(role => PuddleInTheMiddleOrAlongTheWall(role, 0)), jitter: 0f, sprint: true);
        for (var w = 1; w < 4; w++)
        {
            var wave = w;
            ai.Move(CometiteAt[0][wave - 1] + 0.05f, () => ByRole(role => PuddleInTheMiddleOrAlongTheWall(role, wave)), jitter: 0f, sprint: true);
        }
        ai.Move(CometiteAt[0][1] + CometiteResolves + 0.05f, () => ByRole(role => ClearOf(FirstStackOrSpread(role), LastPuddleNearTheMiddle)), jitter: 0f, sprint: true);
        ai.Move(CometiteAt[0][2] + CometiteResolves + 0.05f, () => ByRole(role => FirstStackOrSpread(role)), jitter: 0f, sprint: true);

        ai.Move(StrikeAt[1][2] + StrikeResolves + 0.05f, () => ByRole(role => PuddleRoundTheBossOrFannedOut(role, 0)), jitter: 0f, sprint: true);
        for (var w = 1; w < 3; w++)
        {
            var wave = w;
            ai.Move(CometiteAt[1][wave - 1] + 0.05f, () => ByRole(role => PuddleRoundTheBossOrFannedOut(role, wave)), jitter: 0f, sprint: true);
        }
        ai.Move(CometiteAt[1][1] + CometiteResolves + 0.05f, () => ByRole(role => OffYourOwnLastPuddle(role)), jitter: 0f, sprint: true);
        ai.Move(CometiteAt[1][2] + CometiteResolves + 0.05f, () => ByRole(role => SecondStackOrSpread(role)), jitter: 0f, sprint: true);
        ai.Move(CometCastAt[1] + CometResolves + 0.3f, () => ByRole(role => M11sOpenerAi.StackOffset(role)));
    }

    public static Vector2 RawSteelSpot(PartyRole role, bool axe) => axe ? AxeSpread(role) : M11sOpenerAi.RawSteelSpot(role, axe: false);

    private static Vector2 AxeSpread(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => new Vector2(0f, -4.8f) + M11sOpenerAi.StackOffset(role),
        PartyRole.MeleeDpsA => new Vector2(-6f, 0.7f),
        PartyRole.MeleeDpsB => new Vector2(6f, 0.7f),
        PartyRole.PhysRangedDps => new Vector2(-14f, 9.7f),
        PartyRole.CasterDps => new Vector2(14f, 9.7f),
        PartyRole.RegenHealer => new Vector2(-4f, 18.4f),
        _ => new Vector2(4f, 18.4f),
    };

    private static Vector2? TanksInFrontPartyBehind(PartyRole role) => (role.IsTank() ? TanksInFront : PartyBehind) + M11sOpenerAi.StackOffset(role);

    private Vector2? WeaponSpot(PartyRole role, int set, int index)
        => M11sOpenerAi.AroundTheWeapon(role, state.Weapons[set][index], state.WeaponSpot(set, index), state.ArrivalBearing(set, index));

    private static readonly Vector2[] ClockwiseRoundTheBoss = [new(0f, -7f), new(7f, 0f), new(0f, 7f), new(-7f, 0f)];
    private static readonly Vector2 LastPuddleNearTheMiddle = ClockwiseRoundTheBoss[2];

    public static Vector2? PuddleInTheMiddleOrAlongTheWall(PartyRole role, int wave) => role switch
    {
        PartyRole.PhysRangedDps => Pick(wave, new(-19f, -19f), new(-11.7f, -19f), new(-5f, -18.7f), new(-5f, -12f)),
        PartyRole.CasterDps => Pick(wave, new(19f, -19f), new(19f, -11.7f), new(19f, -5f), new(12.5f, -5f)),
        PartyRole.ShieldHealer => Pick(wave, new(19f, 19f), new(11.7f, 19f), new(5.5f, 18.7f), new(5.5f, 12f)),
        PartyRole.RegenHealer => Pick(wave, new(-19f, 19f), new(-19f, 11.7f), new(-19f, 5f), new(-12.3f, 5f)),
        _ => ClockwiseRoundTheBoss[wave] + M11sOpenerAi.StackOffset(role),
    };

    private Vector2 FirstStackOrSpread(PartyRole role) => state.StackOnSet(0) ? M11sOpenerAi.StackOffset(role) : FirstSpread(role);

    public static Vector2 FirstSpread(PartyRole role) => role switch
    {
        PartyRole.MainTank => new Vector2(-5f, -4.8f),
        PartyRole.OffTank => new Vector2(5f, -4.8f),
        PartyRole.MeleeDpsA => new Vector2(-5f, 4.6f),
        PartyRole.MeleeDpsB => new Vector2(5f, 4.6f),
        PartyRole.PhysRangedDps => new Vector2(0f, -14.7f),
        PartyRole.CasterDps => new Vector2(14f, 0f),
        PartyRole.RegenHealer => new Vector2(-14f, 0f),
        _ => new Vector2(0f, 12.5f),
    };

    private Vector2? PuddleRoundTheBossOrFannedOut(PartyRole role, int wave)
        => FacingTheLastWeapon(SecondPuddles(role, wave)) + M11sOpenerAi.StackOffset(role);

    private static Vector2 SecondPuddles(PartyRole role, int wave) => role switch
    {
        PartyRole.CasterDps => Pick(wave, StackBetweenTheBossAndTheMiddle, new(8.7f, -9.8f), new(2.3f, -8.9f)),
        PartyRole.ShieldHealer => Pick(wave, StackBetweenTheBossAndTheMiddle, new(8.9f, -0.2f), new(2.8f, -2.8f)),
        PartyRole.RegenHealer => Pick(wave, StackBetweenTheBossAndTheMiddle, new(0.6f, 7f), new(-1.4f, 0.6f)),
        PartyRole.PhysRangedDps => Pick(wave, StackBetweenTheBossAndTheMiddle, new(-10.6f, 5.5f), new(-8.7f, -0.8f)),
        _ => Pick(wave, StackBetweenTheBossAndTheMiddle, new(-13f, -11f), new(-7.6f, -15f)),
    };

    private static Vector2 SecondSpread(PartyRole role) => role switch
    {
        PartyRole.MainTank => new Vector2(-14.2f, -10.7f),
        PartyRole.OffTank => new Vector2(-7.5f, -15f),
        PartyRole.MeleeDpsA => new Vector2(-8.6f, -3.5f),
        PartyRole.MeleeDpsB => new Vector2(-2f, -8f),
        PartyRole.CasterDps => new Vector2(7.8f, -6.4f),
        PartyRole.ShieldHealer => new Vector2(4.7f, 0.3f),
        PartyRole.RegenHealer => new Vector2(-2.2f, 5f),
        _ => new Vector2(-10.7f, 5.3f),
    };

    private static readonly Vector2 OffTankStepsOffTheLastPuddle = new(-1f, -14.8f);
    private static readonly Vector2 MeleeAWaitsBetweenThePuddles = new(-8.4f, -7.9f);
    private static readonly Vector2 MeleeBWaitsBetweenThePuddles = new(-4.8f, -8.3f);

    private Vector2? OffYourOwnLastPuddle(PartyRole role)
    {
        if (state.StackOnSet(1)) return SecondStackOrSpread(role);
        return FacingTheLastWeapon(role switch
        {
            PartyRole.OffTank => OffTankStepsOffTheLastPuddle,
            PartyRole.MeleeDpsA => MeleeAWaitsBetweenThePuddles,
            PartyRole.MeleeDpsB => MeleeBWaitsBetweenThePuddles,
            _ => ClearOf(SecondSpread(role), SecondPuddles(role, 2)),
        });
    }

    private Vector2? SecondStackOrSpread(PartyRole role)
        => state.StackOnSet(1) ? FacingTheLastWeapon(StackBetweenTheBossAndTheMiddle) + M11sOpenerAi.StackOffset(role) : FacingTheLastWeapon(SecondSpread(role));

    public Vector2 FacingTheLastWeapon(Vector2 drawnWithTheBossNorthwest)
    {
        var boss = state.WeaponSpot(1, 2);
        var bearing = MathF.Atan2(boss.X, boss.Z) - MathF.Atan2(-1f, -1f);
        var (sin, cos) = MathF.SinCos(bearing);
        var v = drawnWithTheBossNorthwest;
        return new Vector2(v.X * cos + v.Y * sin, -v.X * sin + v.Y * cos);
    }

    private static Vector2 ClearOf(Vector2 spot, Vector2 puddle)
    {
        var away = spot - puddle;
        return away.Length() >= PuddleClearance ? spot : puddle + PuddleClearance * Vector2.Normalize(away);
    }

    private static Vector2 Pick(int wave, params Vector2[] stops) => stops[wave];

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
