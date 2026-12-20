using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.P5ParadiseRegained.FruP5ParadiseRegainedState;

namespace AsuMech.Scenarios.Fru.P5ParadiseRegained;

public sealed class FruP5ParadiseRegainedAi(FruP5ParadiseRegainedAi.Layout layout) : IScenarioAi<FruP5ParadiseRegainedState>
{
    public string Name => layout.Name;
    public string Group => layout.Group;

    private FruP5ParadiseRegainedState state = null!;

    public void Run(FruP5ParadiseRegainedState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);
        ai.Move(2f, () => ByRole(StackUnderFirstTower), jitter: 0f, arrivalTime: 8.3f);
        ai.Move(10f, () => ByRole(role => state.Rotate(FirstWingSpot(role))), jitter: 0f, arrivalTime: TowerHitAt(0));
        ai.Move(16.75f, () => ByRole(role => state.Rotate(SecondWingSpot(role))), jitter: 0f, arrivalTime: TowerHitAt(1));
        ai.Move(PolarizingPrepositionAt, () => ByRole(PolarizingPreposition), jitter: 0f, arrivalTime: FirstLineSpotsAt);
        ai.Move(FirstLineSpotsAt, () => ByRole(role => LineSpot(role, 0, dodged: false)), jitter: 0f, arrivalTime: LinesAimedAt(0));
        for (var round = 0; round < 4; round++)
        {
            var r = round;
            if (r > 0) ai.Move(state.LinesAt(r) - 1.4f, () => ByRole(role => LineSpot(role, r, dodged: false)), jitter: 0f, arrivalTime: LinesAimedAt(r));
            ai.Move(state.LinesAt(r) + 1.2f, () => ByRole(role => LineSpot(role, r, dodged: true)), jitter: 0f, arrivalTime: state.EchoAt(r));
        }
    }

    private float PolarizingPrepositionAt => MathF.Min(25.5f, state.LinesAt(0) - 8.5f);

    private float FirstLineSpotsAt => PolarizingPrepositionAt + 4.5f;

    private float LinesAimedAt(int round) => state.LinesAt(round) - 0.1f;

    private Vector3? StackUnderFirstTower(PartyRole role) => state.Rotate(new Vector3(((int)role - 3.5f) * 0.35f, 0f, 7f));

    private Vector3 FirstWingSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(state.DarkFirst ? -6.0622f : 6.0622f, 0f, -3.5f),
        PartyRole.OffTank => state.DarkFirst ? new(0f, 0f, 1f) : new(10f, 0f, 10f),
        PartyRole.RegenHealer => new(-0.65f, 0f, layout.FirstTowerHealerDepth(state.DarkFirst)),
        PartyRole.ShieldHealer => new(0.65f, 0f, layout.FirstTowerHealerDepth(state.DarkFirst)),
        PartyRole.MeleeDpsA => new(-3.5f, 0f, 9.5f),
        PartyRole.PhysRangedDps => new(-3.8f, 0f, 9.7f),
        PartyRole.MeleeDpsB => new(3.5f, 0f, 9.5f),
        _ => new(3.8f, 0f, 9.7f),
    };

    private Vector3 SecondWingSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(0f, 0f, state.DarkFirst ? -14f : -1f),
        PartyRole.OffTank => new(state.DarkFirst ? -6.0622f : 6.0622f, 0f, 3.5f),
        PartyRole.RegenHealer => new(-0.65f, 0f, -7.5f),
        PartyRole.ShieldHealer => new(0.65f, 0f, -7.5f),
        PartyRole.MeleeDpsA => MirroredWest(layout.SecondTowerMelee),
        PartyRole.PhysRangedDps => MirroredWest(layout.SecondTowerRanged),
        PartyRole.MeleeDpsB => layout.SecondTowerMelee,
        _ => layout.SecondTowerRanged,
    };

    private static Vector3 MirroredWest(Vector3 spot) => spot with { X = -spot.X };

    private static int BaitOrder(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => 0,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 1,
        PartyRole.PhysRangedDps or PartyRole.CasterDps => 2,
        _ => 3,
    };

    private static bool StartsWest(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

    private static Vector3? PolarizingPreposition(PartyRole role)
        => BaitOrder(role) == 0 ? new Vector3(0f, 0f, -3.5f) : LineSpot(role, 0, dodged: false);

    private static Vector3? LineSpot(PartyRole role, int round, bool dodged)
    {
        var order = BaitOrder(role);
        var crossed = dodged ? order <= round : order < round;
        var sign = StartsWest(role) != crossed ? -1f : 1f;
        if (!dodged)
        {
            var depth = order == round ? 4f : 6f;
            return new Vector3(sign * depth, 0f, depth);
        }
        var next = order == Math.Min(round + 1, 3);
        return new Vector3(sign * (next ? 0.6f : 1.8f), 0f, next ? 6.2f : 8.5f);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

    public sealed record Layout(
        string Name,
        string Group,
        float FirstTowerHealerDepthLightFirst,
        float FirstTowerHealerDepthDarkFirst,
        Vector3 SecondTowerMelee,
        Vector3 SecondTowerRanged)
    {
        public static readonly Layout Na = new(
            "H first / M1-R1 NW / M2-R2 NE; lines T-M-R-H", "NA",
            FirstTowerHealerDepthLightFirst: 7f,
            FirstTowerHealerDepthDarkFirst: 7f,
            SecondTowerMelee: new(5f, 0f, -4.5f),
            SecondTowerRanged: new(5.2f, 0f, -4.7f));

        public static readonly Layout Lpdu = new(
            "EU · LPDU", "EU",
            FirstTowerHealerDepthLightFirst: 5.5f,
            FirstTowerHealerDepthDarkFirst: 8.5f,
            SecondTowerMelee: new(5.16f, 0f, -5.5f),
            SecondTowerRanged: new(5.66f, 0f, -5.8f));

        public float FirstTowerHealerDepth(bool darkFirst) => darkFirst ? FirstTowerHealerDepthDarkFirst : FirstTowerHealerDepthLightFirst;
    }
}
