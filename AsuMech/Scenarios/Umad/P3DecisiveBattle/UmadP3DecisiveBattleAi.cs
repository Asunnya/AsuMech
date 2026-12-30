using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Umad.P3DecisiveBattle.UmadP3DecisiveBattleScenario;

namespace AsuMech.Scenarios.Umad.P3DecisiveBattle;

public sealed class UmadP3DecisiveBattleAi(UmadP3DecisiveBattleAi.Layout layout = UmadP3DecisiveBattleAi.Layout.TankLb3) : IScenarioAi<UmadP3DecisiveBattleState>
{
    public enum Layout { TankLb3, Middeath, Yan, Kr }

    public static UmadP3DecisiveBattleAi Lpdu => new(Layout.Middeath);
    public static UmadP3DecisiveBattleAi Yan => new(Layout.Yan);
    public static UmadP3DecisiveBattleAi Kr => new(Layout.Kr);

    public string Name => layout switch { Layout.Middeath => "EU · LPDU", Layout.Yan => "Yan", Layout.Kr => "KR · 09STOP", _ => "Tank LB3 BoA" };
    public string Group => layout switch { Layout.Middeath => "EU", Layout.Yan => "JP", Layout.Kr => "KR", _ => "NA" };

    private const float OutsideThePbaoe = 17.5f;
    private const float ConeMargin = 0.21f;

    private static readonly PartyRole[] ChaosGroup = [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];
    private static readonly PartyRole[] YanChaosGroup = [PartyRole.OffTank, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];
    private static readonly PartyRole[] KrChaosGroup = [PartyRole.MainTank, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];
    private bool SameSpots => layout is Layout.Yan or Layout.Kr;
    private PartyRole AcrossFromWindWithExdeath => layout == Layout.Kr ? PartyRole.OffTank : PartyRole.MainTank;
    private const float YanExdeathAcrossFromWind = 18.5f, YanInPlaceAt = 38f;
    private static readonly PartyRole[] CrystalBaiters = [PartyRole.PhysRangedDps, PartyRole.CasterDps];
    private static readonly PartyRole[] WaterBaiters = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private const float FireBaitersApart = 0.5f;
    private const float WaterBaitersApart = 6.5f;
    private const float FireHolderStepAside = 7f;
    private static readonly Vector2 ExdeathTankSpot = new(-1f, 1.6f);

    private UmadP3DecisiveBattleState state = null!;
    private SimWorld world = null!;

    public void Run(UmadP3DecisiveBattleState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(StandByYourHeroBoss), jitter: 0f);
        ai.Move(DecisiveBattleAt + 1f, () => ByRole(role => Cluster(new Vector2(0f, 2.5f), role)), jitter: 0f, arrivalTime: BowelsCastAt);
        ai.Move(BowelsAt + 0.3f, () => ByRole(role => ElementSpot(role, state.FireShort, holdExdeath: true)), jitter: 0f, arrivalTime: SameSpots ? YanInPlaceAt : PbaoeCastAt);
        ai.Move(PbaoeCastAt + 0.2f, () => ByRole(role => ElementSpot(role, state.FireShort, holdExdeath: false)), jitter: 0f, arrivalTime: ShortDebuffsAt - 0.6f);
        ai.Move(ShortCrystalAt + 0.3f, () => ByRole(TakeTheBusterOrSwapCrystals), jitter: 0f, arrivalTime: BusterAt[0] - 0.8f);
        ai.Move(ImplosionCastAt + 0.1f, () => ByRole(role => DodgeImplosion(role, firstHit: true)), jitter: 0f, arrivalTime: ShockwaveAt[0] - 0.5f);
        ai.Move(ShockwaveAt[0] + 0.1f, () => ByRole(role => DodgeImplosion(role, firstHit: false)), jitter: 0f, arrivalTime: ShockwaveAt[1] - 0.3f);
        ai.Move(ShockwaveAt[1] + 0.1f, () => ByRole(role => ElementSpot(role, !state.FireShort, holdExdeath: false)), jitter: 0f, arrivalTime: LongDebuffsAt - 0.3f);
    }

    private static Vector2 Cluster(Vector2 centre, PartyRole role)
    {
        var angle = (int)role * MathF.PI / 4f;
        return centre + new Vector2(MathF.Sin(angle), MathF.Cos(angle)) * 0.6f;
    }

    private Vector2 StandByYourHeroBoss(PartyRole role)
        => Cluster(new Vector2(GroupOnChaos.Contains(role) ? -4.5f : 4.5f, 0f), role);

    private PartyRole[] GroupOnChaos => layout switch { Layout.Yan => YanChaosGroup, Layout.Kr => KrChaosGroup, _ => ChaosGroup };

    private static Vector2 Toward(int spot, float radius) => UmadP3DecisiveBattleState.Intercardinal(spot) * radius;

    private static Vector2 LeftLookingIn(int spot)
    {
        var outward = UmadP3DecisiveBattleState.Intercardinal(spot);
        return new Vector2(outward.Y, -outward.X);
    }

    private Vector2 ElementSpot(PartyRole role, bool fire, bool holdExdeath)
        => layout switch
        {
            Layout.Middeath => MiddeathSpot(role, fire, holdExdeath),
            Layout.Yan or Layout.Kr => SameSpotForBothElements(role, holdExdeath),
            _ => WindGroupSpot(role, fire, holdExdeath),
        };

    private Vector2 SameSpotForBothElements(PartyRole role, bool holdExdeath)
    {
        var wind = Toward(state.WindSpot, 1f);
        var water = Toward(state.WaterSpot, 1f);
        if (holdExdeath && role == AcrossFromWindWithExdeath) return wind * -YanExdeathAcrossFromWind;
        return role switch
        {
            PartyRole.PhysRangedDps => wind * -6.4f + water * 17.6f,
            PartyRole.CasterDps => wind * 6.4f + water * 15.2f,
            PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => Cluster(wind * 18.3f, role),
            _ => Cluster(wind * 6.3f, role),
        };
    }

    private Vector2 MiddeathSpot(PartyRole role, bool fire, bool holdExdeath)
    {
        if (CrystalBaiters.Contains(role))
            return Toward(state.FireSpot, OutsideThePbaoe) + LeftLookingIn(state.FireSpot) * (CrystalBaiters[0] == role ? FireBaitersApart : -FireBaitersApart);
        if (WaterBaiters.Contains(role))
            return Toward(state.WaterSpot, OutsideThePbaoe) + LeftLookingIn(state.WaterSpot) * (WaterBaiters[0] == role ? WaterBaitersApart : -WaterBaitersApart);
        if (holdExdeath && role == PartyRole.OffTank) return ExdeathTankSpot;
        var wind = Toward(state.WindSpot, OutsideThePbaoe);
        if (fire && state.HoldsEntropy(role))
            return wind + EastOfWind() * (role.IsDps() ? -FireHolderStepAside : FireHolderStepAside);
        return Cluster(wind, role);
    }

    private Vector2 EastOfWind()
    {
        var north = UmadP3DecisiveBattleState.Intercardinal(state.WindSpot);
        return new Vector2(-north.Y, north.X);
    }

    private Vector2 WindGroupSpot(PartyRole role, bool fire, bool holdExdeath)
    {
        var crystal = fire ? state.FireSpot : state.WaterSpot;
        if (CrystalBaiters.Contains(role))
        {
            var across = LeftLookingIn(crystal) * CrystalBaiterSpread(fire) * (CrystalBaiters[0] == role ? 1f : -1f);
            return Toward(crystal, OutsideThePbaoe) + across;
        }
        if (holdExdeath && role == PartyRole.OffTank) return new Vector2(-1f, 1.6f);
        var group = Toward(state.WindSpot, OutsideThePbaoe);
        if (fire && state.HoldsEntropy(role))
            return group + LeftLookingIn(state.WindSpot) * (role.IsDps() ? -7f : 7f);
        return Cluster(group, role);
    }

    private float CrystalBaiterSpread(bool fire)
        => fire && !CrystalBaiters.Any(state.HoldsEntropy) ? 0.3f : 6f;

    private Vector2 TakeTheBusterOrSwapCrystals(PartyRole role)
    {
        if (SameSpots) return SameSpotForBothElements(role, holdExdeath: true);
        return role == PartyRole.OffTank ? new Vector2(-1f, 1.6f) : ElementSpot(role, !state.FireShort, holdExdeath: false);
    }

    private Vector2 DodgeImplosion(PartyRole role, bool firstHit)
    {
        var wanted = !SameSpots && role == PartyRole.OffTank && firstHit ? new Vector2(-1f, 1.6f) : ElementSpot(role, !state.FireShort, holdExdeath: false);
        var sidesNow = firstHit == state.Latitudinal;
        var chaos = Toward(state.WindSpot, ChaosAtWall);
        var facing = UmadP3DecisiveBattleState.Intercardinal(state.WindSpot);
        if (!InShockwave(wanted, chaos, facing, sidesNow)) return wanted;
        var best = wanted;
        var bestDistance = float.MaxValue;
        for (var x = -19f; x <= 19f; x += 0.5f)
            for (var z = -19f; z <= 19f; z += 0.5f)
            {
                var spot = new Vector2(x, z);
                if (spot.Length() > 18.8f || Vector2.Distance(spot, chaos) < 3f || InShockwave(spot, chaos, facing, sidesNow)) continue;
                var distance = Vector2.Distance(spot, wanted);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = spot;
            }
        return best;
    }

    private static bool InShockwave(Vector2 spot, Vector2 chaos, Vector2 facing, bool sides)
    {
        var offset = spot - chaos;
        if (offset.LengthSquared() < 0.01f) return true;
        var along = MathF.Abs(Vector2.Dot(Vector2.Normalize(offset), facing));
        var angleFromAxis = MathF.Acos(Math.Clamp(along, 0f, 1f));
        return sides ? angleFromAxis >= MathF.PI / 4f - ConeMargin : angleFromAxis <= MathF.PI / 4f + ConeMargin;
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(r => (Vector2?)at(r)).ToArray()).NaturalOrder();
}
