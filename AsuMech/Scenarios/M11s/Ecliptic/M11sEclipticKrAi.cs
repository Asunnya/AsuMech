using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Legacy;
using AsuMech.Scenarios.M11s.Opener;
using static AsuMech.Scenarios.M11s.Ecliptic.M11sEclipticScenario;

namespace AsuMech.Scenarios.M11s.Ecliptic;

public sealed class M11sEclipticKrAi : IScenarioAi<M11sEclipticState>
{
    public string Name => M11sKr.Name;
    public string? Group => M11sKr.Group;

    private static readonly PartyRole[] SouthLineWestToEast = [PartyRole.RegenHealer, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer];
    private static readonly float[] SouthLineX = [-6.9f, -2.4f, 2.4f, 6.9f];
    private const float SouthLineZ = 6f;

    private static readonly Vector2[] WestWallDropsFromNorth = [new(-18.8f, -10f), new(-18.8f, -3.9f), new(-18.8f, 2.2f), new(-18.8f, 7.9f), new(-14f, 4.4f), new(-13f, -2f)];
    private const float MeteorCircle = 8.5f;
    private static readonly float[] ClockwiseFromNorth = [MathF.PI, 2f * MathF.PI / 3f, MathF.PI / 3f, 0f, -MathF.PI / 3f];

    private const float InnerEdgeOfThePairTower = 5.5f;
    private const float InsideTheSingleTower = 7f;
    private static readonly Vector2 AroundTheWallPuddles = new(6f, 16f);
    private const float MeleeInFront = 3f;
    private const float MarkedBehindTheMelee = 4.5f;
    private const float TetheredAtTheBack = 6f;
    private const float TetheredApart = 0.7f;

    private static readonly Vector2 InTheKickTower = new(0f, -2f);
    private static readonly Vector2 OutOfTheKickTower = new(0f, 8f);

    private M11sEclipticState state = null!;
    private SimWorld world = null!;

    public void Run(M11sEclipticState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(HealersAndRangedLineUpSouth), jitter: 0f);
        ai.Move(AtomicMarkedAt + 0.15f, () => ByRole(role => IsMarked(role) ? AlongYourWall(role, 0) : UnderTheBoss(role)), jitter: 0f, sprint: true);
        for (var k = 1; k < AtomicHitAt.Length; k++)
        {
            var drop = k;
            ai.Move(AtomicHitAt[drop - 1] + 0.05f, () => ByRole(role => IsMarked(role) ? AlongYourWall(role, drop) : null), jitter: 0f, sprint: true);
        }
        for (var w = 1; w < MeteorBaitAt.Length; w++)
        {
            var wave = w;
            ai.Move(MeteorBaitAt[wave - 1] + 0.05f, () => ByRole(role => IsMarked(role) ? null : NorthThenClockwise(role, wave)), jitter: 0f, sprint: true);
        }
        ai.Move(MeteorBaitAt[^1] + 0.05f, () => ByRole(role => IsMarked(role) ? null : UnderTheBoss(role)), jitter: 0f, sprint: true);
        ai.Move(MeteorBaitAt[^1] + MeteorResolves + 0.05f, () => ByRole(TowerSpot), jitter: 0f, sprint: true);
        ai.Move(AtomicHitAt[^1] + 0.15f, () => ByRole(role => IsMarked(role) ? UnderTheBoss(role) : null), jitter: 0f, sprint: true);
        ai.Move(TetherAt + 0.1f, () => ByRole(role => Corner(role) is { } corner ? AroundTheWallPuddles * corner : UnderTheBoss(role)), jitter: 0f, sprint: true);
        ai.Move(TetherAt + 3.5f, () => ByRole(role => M11sEclipticState.CornerOffset * Corner(role)), jitter: 0f, sprint: true);
        ai.Move(WrathAt + 0.1f, () => ByRole(LineStackSpot), jitter: 0f, sprint: true);
        ai.Move(FireballLinesAt + 0.5f, () => ByRole(role => UnderTheBoss(role)));

        ai.Move(KickCastAt[0], () => ByRole(role => role == PartyRole.OffTank ? InTheKickTower : OutOfTheKickTower + UnderTheBoss(role)), jitter: 0f, sprint: true);
        world.Events.Add(KickCastAt[0] + FirstKickAfter - 0.5f, () => Invuln(PartyRole.OffTank, KickHits[0]));
        ai.Move(KickCastAt[1], () => ByRole(role => role.IsTank() ? InTheKickTower + UnderTheBoss(role) : OutOfTheKickTower + UnderTheBoss(role)), jitter: 0f, sprint: true);
        ai.Move(KickCastAt[1] + FirstKickAfter + 0.5f, () => ByRole(role => role == PartyRole.OffTank ? OutOfTheKickTower + UnderTheBoss(role) : null), jitter: 0f, sprint: true);
        world.Events.Add(KickCastAt[1] + FirstKickAfter + 0.5f, () => Invuln(PartyRole.MainTank, KickHits[1] - 1));
        ai.Move(KickCastAt[2], () => ByRole(role => UnderTheBoss(role)), jitter: 0f, sprint: true);
    }

    private void Invuln(PartyRole role, int hits)
    {
        if (world.Party.Get(role) is { } tank && tank.IsAlive() && world.Party.IsBotDriven(tank))
            DamageSolver.GiveBotInvuln(tank, (hits - 1) * KickEvery + 2f);
    }

    private static Vector2 UnderTheBoss(PartyRole role) => M11sOpenerAi.StackOffset(role);

    private static Vector2? HealersAndRangedLineUpSouth(PartyRole role)
        => Array.IndexOf(SouthLineWestToEast, role) is >= 0 and var i ? new Vector2(SouthLineX[i], SouthLineZ) : UnderTheBoss(role);

    private bool IsMarked(PartyRole role) => state.Marked.Contains(role);

    private bool TakesTheWestWall(PartyRole role)
        => state.Marked.OrderBy(r => Array.IndexOf(SouthLineWestToEast, r)).FirstOrDefault() == role;

    private Vector2? AlongYourWall(PartyRole role, int drop)
    {
        var west = WestWallDropsFromNorth[drop];
        if (!state.MammothNortheast) west = new Vector2(west.X, -west.Y);
        return TakesTheWestWall(role) ? west : -west;
    }

    private static Vector2 NorthThenClockwise(PartyRole role, int wave)
    {
        var bearing = ClockwiseFromNorth[wave - 1];
        return MeteorCircle * new Vector2(MathF.Sin(bearing), MathF.Cos(bearing)) + M11sOpenerAi.StackOffset(role);
    }

    private Vector2? TowerSpot(PartyRole role)
    {
        if (IsMarked(role)) return null;
        var singles = Enumerable.Range(0, 4).Where(state.IsSingleTower).ToList();
        var pairs = Enumerable.Range(0, 4).Except(singles).ToList();
        var tanks = Unmarked(PartyRole.MainTank, PartyRole.OffTank);
        var melees = Unmarked(PartyRole.MeleeDpsA, PartyRole.MeleeDpsB);
        var outs = Unmarked(PartyRole.RegenHealer, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer);
        FillFromTheOuts(tanks, outs);
        FillFromTheOuts(melees, outs);
        if (tanks.Contains(role)) return InsideTheSingleTower * Corner(singles[tanks.IndexOf(role)]);
        if (melees.Contains(role)) return InnerEdgeOfThePairTower * Corner(pairs[melees.IndexOf(role)]);
        return M11sEclipticState.TowerOffset * Corner(pairs[outs.IndexOf(role)]);
    }

    private List<PartyRole> Unmarked(params PartyRole[] roles) => roles.Where(r => !IsMarked(r)).ToList();

    private static void FillFromTheOuts(List<PartyRole> group, List<PartyRole> outs)
    {
        while (group.Count < 2 && outs.Count > 0)
        {
            group.Add(outs[^1]);
            outs.RemoveAt(outs.Count - 1);
        }
    }

    private static Vector2 Corner(int intercard)
    {
        var at = M11sEclipticState.Intercard(intercard, 1f);
        return new Vector2(at.X, at.Z);
    }

    private Vector2? Corner(PartyRole role)
    {
        foreach (var (tower, tethered) in state.Tethered)
            if (tethered == role) return Corner(CornerForShade(state.ShadeForTower[tower]));
        return null;
    }

    public static int CornerForShade(int shade) => shade switch
    {
        0 => 1,
        1 => 2,
        2 => 3,
        _ => 0,
    };

    private Vector2? LineStackSpot(PartyRole role)
    {
        if (Corner(role) is { } corner) return new Vector2(corner.X * TetheredApart, corner.Y * TetheredAtTheBack);
        if (IsMarked(role)) return new Vector2(0f, TakesTheWestWall(role) ? -MarkedBehindTheMelee : MarkedBehindTheMelee);
        var free = Enum.GetValues<PartyRole>().Where(r => Corner(r) == null && !IsMarked(r)).ToList();
        return new Vector2(0f, free.IndexOf(role) == 0 ? -MeleeInFront : MeleeInFront);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
