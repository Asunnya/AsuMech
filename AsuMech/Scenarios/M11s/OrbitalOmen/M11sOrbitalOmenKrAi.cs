using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Legacy;
using AsuMech.Scenarios.M11s.Opener;
using static AsuMech.Scenarios.M11s.OrbitalOmen.M11sOrbitalOmenScenario;

namespace AsuMech.Scenarios.M11s.OrbitalOmen;

public sealed class M11sOrbitalOmenKrAi : IScenarioAi<M11sOrbitalOmenState>
{
    public string Name => M11sKr.Name;
    public string? Group => M11sKr.Group;

    private static readonly Vector2 OffTankTakesTheFirstLineSoutheast = new(1.8f, 4.6f);
    private static readonly Vector2 OffTankTakesTheSecondLineSouthwest = new(-2.1f, 4.4f);
    private static readonly Vector2 PartyNorthOfTheBoss = new(2.8f, -6.4f);

    private static readonly Vector2 OffTankInFrontNorthwest = new(-1.7f, -4.1f);
    private static readonly Vector2 MainTankBehindNorthwest = new(-2.6f, -6.4f);
    private static readonly Vector2 MainTankInFrontNortheast = new(2f, -4.4f);
    private static readonly Vector2 OffTankBehindNortheast = new(2.9f, -6.6f);
    private static readonly Vector2 MainTankClearOfTheSecondWall = new(-2.6f, -6.4f);
    private static readonly Vector2 OffTankClearOfTheSecondWall = new(-4.9f, -5.4f);
    private static readonly Vector2 PartySouthOfTheBoss = new(0f, 3f);

    private static readonly Vector2 MainTankHoldsTheBossNorth = new(0f, -5f);
    private static readonly Vector2 BesideTheBoss = new(4f, 2f);
    private const float InvulnThroughBothLines = 10f;

    private M11sOrbitalOmenState state = null!;

    public void Run(M11sOrbitalOmenState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);
        if (state.KrSecondOmen) TanksShareAndSwap(ai);
        else OffTankInvulnsBothLines(ai, world);

        ai.Move(WallExplodesCastAt[1] + WallExplosionResolves + 0.5f, () => ByRole(role => role == PartyRole.MainTank ? MainTankHoldsTheBossNorth : null), jitter: 0f, sprint: true);
        ai.Move(FuryCastAt, () => ByRole(role => InTheSecondPairsQuadrant(role, 1f)), jitter: 0f, sprint: true);
        ai.Move(PairCastAt[0] + PairResolves + 0.05f, () => ByRole(role => InTheSecondPairsQuadrant(role, -1f)), jitter: 0f, sprint: true);
        ai.Move(PairCastAt[1] + PairResolves + 0.05f, () => ByRole(role => InTheSecondPairsQuadrant(role, 1f)), jitter: 0f, sprint: true);
    }

    private void OffTankInvulnsBothLines(AiManager ai, SimWorld world)
    {
        state.WallTanks = [PartyRole.OffTank, PartyRole.OffTank];
        ai.Move(0.3f, () => ByRole(role => role == PartyRole.OffTank ? OffTankTakesTheFirstLineSoutheast : PartyNorthOfTheBoss + M11sOpenerAi.StackOffset(role)));
        world.Events.Add(LineAt[0] - 0.5f, () => InvulnTheOffTank(world));
        ai.Move(LineAt[0] + 0.5f, () => ByRole(role => role == PartyRole.OffTank ? OffTankTakesTheSecondLineSouthwest : null), jitter: 0f, sprint: true);
        ai.Move(WallExplodesCastAt[0] + WallExplosionResolves + 0.5f, () => ByRole(role => role == PartyRole.OffTank ? OffTankTakesTheFirstLineSoutheast : null), jitter: 0f, sprint: true);
    }

    private static void InvulnTheOffTank(SimWorld world)
    {
        if (world.Party.Get(PartyRole.OffTank) is { } tank && tank.IsAlive() && world.Party.IsBotDriven(tank))
            DamageSolver.GiveBotInvuln(tank, InvulnThroughBothLines);
    }

    private void TanksShareAndSwap(AiManager ai)
    {
        state.WallTanks = [PartyRole.OffTank, PartyRole.MainTank];
        ai.Move(0.3f, () => ByRole(role => role switch
        {
            PartyRole.OffTank => OffTankInFrontNorthwest,
            PartyRole.MainTank => MainTankBehindNorthwest,
            _ => PartySouthOfTheBoss + M11sOpenerAi.StackOffset(role),
        }));
        ai.Move(LineAt[0] + 0.5f, () => ByRole(role => role switch
        {
            PartyRole.MainTank => MainTankInFrontNortheast,
            PartyRole.OffTank => OffTankBehindNortheast,
            _ => null,
        }), jitter: 0f, sprint: true);
        ai.Move(WallExplodesCastAt[0] + WallExplosionResolves + 0.5f, () => ByRole(role => role switch
        {
            PartyRole.MainTank => MainTankClearOfTheSecondWall,
            PartyRole.OffTank => OffTankClearOfTheSecondWall,
            _ => null,
        }), jitter: 0f, sprint: true);
    }

    private Vector2? InTheSecondPairsQuadrant(PartyRole role, float side)
        => side * new Vector2(BesideTheBoss.X * MathF.Sign(state.NorthLines[1]), BesideTheBoss.Y * MathF.Sign(state.EastLines[1])) + M11sOpenerAi.StackOffset(role);

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
