using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.M11s.Opener;
using static AsuMech.Scenarios.M11s.OrbitalOmen.M11sOrbitalOmenScenario;

namespace AsuMech.Scenarios.M11s.OrbitalOmen;

public sealed class M11sOrbitalOmenAi : IScenarioAi<M11sOrbitalOmenState>
{
    public string Name => "Hector (Toxic)";

    private static readonly Vector2 MainTankInFrontForTheFirstLine = new(0f, -4.7f);
    private static readonly Vector2 OffTankBehindForTheFirstLine = new(0f, -7.4f);
    private static readonly Vector2 MainTankBehindForTheSecondLine = new(5.3f, -5.3f);
    private static readonly Vector2 OffTankStepsEast = new(5f, 0f);
    private static readonly Vector2 MainTankHoldsTheBossNorth = new(0f, -5f);
    private static readonly Vector2 PartyBehind = new(0f, 6f);
    private static readonly Vector2 BesideTheBoss = new(4f, 2f);

    private M11sOrbitalOmenState state = null!;

    public void Run(M11sOrbitalOmenState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(TanksShareTheFirstLinePartyBehind));
        ai.Move(LineAt[0] + 0.3f, () => ByRole(TanksTurnClockwiseAndSwap), jitter: 0f, sprint: true);
        ai.Move(LineAt[1] + 0.3f, () => ByRole(role => role == PartyRole.OffTank ? OffTankStepsEast : null), jitter: 0f, sprint: true);
        ai.Move(WallExplodesCastAt[0] + WallExplosionResolves + 0.5f, () => ByRole(role => role == PartyRole.MainTank ? MainTankHoldsTheBossNorth : null), jitter: 0f);
        ai.Move(FuryCastAt, () => ByRole(role => InTheSecondPairsQuadrant(1f) + M11sOpenerAi.StackOffset(role)), jitter: 0f, sprint: true);
        ai.Move(PairCastAt[0] + PairResolves + 0.05f, () => ByRole(role => InTheSecondPairsQuadrant(-1f) + M11sOpenerAi.StackOffset(role)), jitter: 0f, sprint: true);
        ai.Move(PairCastAt[1] + PairResolves + 0.05f, () => ByRole(role => InTheSecondPairsQuadrant(1f) + M11sOpenerAi.StackOffset(role)), jitter: 0f, sprint: true);
    }

    private static Vector2? TanksShareTheFirstLinePartyBehind(PartyRole role) => role switch
    {
        PartyRole.MainTank => MainTankInFrontForTheFirstLine,
        PartyRole.OffTank => OffTankBehindForTheFirstLine,
        _ => PartyBehind + M11sOpenerAi.StackOffset(role),
    };

    private static readonly Vector2 OffTankInFrontForTheSecondLine = new(3.6f, -3.6f);

    private static Vector2? TanksTurnClockwiseAndSwap(PartyRole role) => role switch
    {
        PartyRole.MainTank => MainTankBehindForTheSecondLine,
        PartyRole.OffTank => OffTankInFrontForTheSecondLine,
        _ => null,
    };

    private Vector2 InTheSecondPairsQuadrant(float side)
        => side * new Vector2(BesideTheBoss.X * MathF.Sign(state.NorthLines[1]), BesideTheBoss.Y * MathF.Sign(state.EastLines[1]));

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();

    public string Group => "NA";
}
