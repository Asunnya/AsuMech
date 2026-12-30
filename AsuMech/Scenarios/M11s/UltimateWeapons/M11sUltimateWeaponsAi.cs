using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.M11s.Opener;
using static AsuMech.Scenarios.M11s.UltimateWeapons.M11sUltimateWeaponsScenario;

namespace AsuMech.Scenarios.M11s.UltimateWeapons;

public sealed class M11sUltimateWeaponsAi(bool korean = false) : IScenarioAi<M11sUltimateWeaponsState>
{
    public string Name => korean ? M11sKr.Name : "Hector (Toxic)";

    private static readonly Vector2 TanksInFront = new(0f, -5f);
    private static readonly Vector2 PartyBehind = new(0f, 4f);
    private static readonly Vector2 WaitInTheMiddle = new(0f, 2f);

    private const float OutsideTheTornado = 4.5f;
    private const float BesideTheTornado = 6f;
    private const float AcrossThePair = 3f;
    private const float QuarterTurn = MathF.PI / 2f;
    private const float UnderTheScytheClearOfTheTornado = 4.5f;
    private const float RouteSeconds = 3.6f;

    private M11sUltimateWeaponsState state = null!;

    public void Run(M11sUltimateWeaponsState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(TanksInFrontPartyBehind));
        ai.Move(EyeCastAt + 0.3f, () => ByRole(PairUpInTheGap), jitter: 0f);
        ai.Move(ExplosionCastAt + ExplosionResolves + 0.6f, () => ByRole(TanksInFrontPartyBehind));
        ai.Move(TrophyCastAt + 0.4f, () => ByRole(role => korean ? M11sOpenerKrAi.RawSteelSpot(role, state.AxeTrophy) : M11sOpenerAi.RawSteelSpot(role, state.AxeTrophy)), jitter: 0f);
        ai.Move(RawSteelHitAt + 0.8f, () => ByRole(role => WaitInTheMiddle + M11sOpenerAi.StackOffset(role)));
        ai.Move(WeaponAppearsAt[0] + 0.2f, () => ByRole(role => AroundTheWeapon(role, 0)), jitter: 0f);
        for (var i = 1; i < M11sUltimateWeaponsState.Strikes; i++)
        {
            var index = i;
            ai.Move(StrikeAt[index - 1] + StrikeResolves + 0.1f, () => ByRole(role => AroundTheWeapon(role, index)), jitter: 0f, sprint: true);
        }
        var baitAt = StrikeAt[^1] + StrikeResolves + 0.1f;
        ai.Move(baitAt, () => ByRole(role => TornadoBait(role, BesideTheTornado, 0f)), jitter: 0f, sprint: true);
        ai.Move(baitAt + RouteSeconds + 0.3f, () => ByRole(role => TornadoBait(role, AcrossThePair, OutsideTheTornado)), jitter: 0f);

        ai.Move(GustAt + 0.6f, () => ByRole(role => WaitInTheMiddle + M11sOpenerAi.StackOffset(role)));
    }

    public string? Group => korean ? M11sKr.Group : "NA";

    private static Vector2? TanksInFrontPartyBehind(PartyRole role) =>
        (role.IsTank() ? TanksInFront : PartyBehind) + M11sOpenerAi.StackOffset(role);

    private Vector2? PairUpInTheGap(PartyRole role)
    {
        var southOpen = role switch
        {
            PartyRole.MainTank or PartyRole.MeleeDpsA => new Vector3(-9f, 0f, 0f),
            PartyRole.OffTank or PartyRole.MeleeDpsB => new Vector3(9f, 0f, 0f),
            PartyRole.RegenHealer or PartyRole.PhysRangedDps => new Vector3(-7.5f, 0f, 18f),
            _ => new Vector3(7.5f, 0f, 18f),
        };
        var p = state.FromSouthOpen(southOpen);
        return new Vector2(p.X, p.Z) + M11sOpenerAi.StackOffset(role);
    }

    private Vector2? AroundTheWeapon(PartyRole role, int index)
    {
        var kind = state.Weapons[index];
        var spot = state.WeaponSpot(index);
        var arrival = state.ArrivalBearing(index);
        if (kind == Weapon.Scythe && index >= M11sUltimateWeaponsState.FirstTornadoWeapon)
        {
            var under = M11sOpenerAi.AroundTheWeapon(role, kind, spot, arrival) - new Vector2(spot.X, spot.Z);
            return new Vector2(spot.X, spot.Z) + Vector2.Normalize(under) * UnderTheScytheClearOfTheTornado;
        }
        return M11sOpenerAi.AroundTheWeapon(role, kind, spot, arrival);
    }

    private Vector2? TornadoBait(PartyRole role, float across, float outward)
    {
        foreach (var tornado in state.TornadoSpots())
        {
            var bearing = MathF.Atan2(tornado.X, tornado.Z);
            var pair = BaitersOf(MathF.Round(bearing / QuarterTurn));
            var side = role == pair.First ? -1f : role == pair.Second ? 1f : 0f;
            if (side == 0f) continue;
            var at = new Vector2(tornado.X, tornado.Z) + outward * Toward(bearing) + across * Toward(bearing + side * QuarterTurn);
            return at;
        }
        return null;
    }

    private static (PartyRole First, PartyRole Second) BaitersOf(float quarter) => (((int)quarter % 4 + 4) % 4) switch
    {
        0 => (PartyRole.OffTank, PartyRole.MeleeDpsB),
        1 => (PartyRole.ShieldHealer, PartyRole.CasterDps),
        2 => (PartyRole.MainTank, PartyRole.PhysRangedDps),
        _ => (PartyRole.RegenHealer, PartyRole.MeleeDpsA),
    };

    private static Vector2 Toward(float bearing) => new(MathF.Sin(bearing), MathF.Cos(bearing));

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
