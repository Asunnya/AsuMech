using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Legacy;
using AsuMech.Scenarios.Top.P2PartySynergy;
using static AsuMech.Scenarios.Top.TopConstants;

namespace AsuMech.Scenarios.Top.P2Opener;

public sealed class TopP2OpenerAi(TopP2OpenerAi.Layout layout) : IScenarioAi<TopP2OpenerState>
{
    public sealed record Layout(
        string Name, Dictionary<PartyRole, Vector2> AroundTheBosses, Dictionary<PartyRole, Vector2> LineUpForTheSymbols, bool MainTankTakesBothBusters);

    public string Name => layout.Name;

    public void Run(TopP2OpenerState state, SimWorld world)
    {
        var ai = new AiManager(world);
        ai.Move(0.5f, SplitWestAndEast);
        if (layout.MainTankTakesBothBusters)
        {
            world.Events.Add(3f, () => Provoke(world, PartyRole.MainTank, BNpcBaseId.OmegaF));
            world.Events.Add(13.5f, () => InvulnBothBusters(world));
            world.Events.Add(16f, () => Provoke(world, PartyRole.OffTank, BNpcBaseId.OmegaM));
        }
        ai.Move(17.5f, LineUp, jitter: 0.5f);
    }

    private IAiMove SplitWestAndEast() => Spots(layout.AroundTheBosses);

    private IAiMove LineUp() => Spots(layout.LineUpForTheSymbols);

    private static IAiMove Spots(Dictionary<PartyRole, Vector2> spots)
        => AiMove.Create(PerRole.All.OrderBy(role => (int)role).Select(role => (Vector2?)spots[role]).ToArray()).NaturalOrder();

    private static void Provoke(SimWorld world, PartyRole provoker, uint bossBaseId)
    {
        if (BotTank(world, provoker) is not { } tank) return;
        world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == bossBaseId)?.Provoke(tank);
    }

    private static void InvulnBothBusters(SimWorld world)
    {
        if (BotTank(world, PartyRole.MainTank) is { } tank) DamageSolver.GiveBotInvuln(tank, 6f);
    }

    private static SimCharacter? BotTank(SimWorld world, PartyRole role)
        => world.Party.Get(role) is { } tank && tank.IsAlive() && world.Party.IsBotDriven(tank) ? tank : null;

    public static readonly Layout Lpdu = new("LPDU",
        new()
        {
            [PartyRole.MainTank] = new(-4.9f, -5.1f), [PartyRole.OffTank] = new(4.9f, -5.1f),
            [PartyRole.RegenHealer] = new(-9.4f, 1.6f), [PartyRole.ShieldHealer] = new(9.4f, 1.6f),
            [PartyRole.MeleeDpsA] = new(-8.4f, 0f), [PartyRole.MeleeDpsB] = new(8.4f, 0f),
            [PartyRole.PhysRangedDps] = new(-6.4f, 4.8f), [PartyRole.CasterDps] = new(6.4f, 4.8f),
        },
        TopP2PartySynergyLpduAi.Lpdu.LineUp, MainTankTakesBothBusters: true);

    public static readonly Layout Kr = new(TopKr.Name,
        new()
        {
            [PartyRole.MainTank] = new(-4.9f, -5.1f), [PartyRole.OffTank] = new(3.9f, -4.8f),
            [PartyRole.RegenHealer] = new(-9.4f, 0f), [PartyRole.ShieldHealer] = new(-9.2f, 1.8f),
            [PartyRole.MeleeDpsA] = new(8.4f, 0f), [PartyRole.MeleeDpsB] = new(8.2f, 2.6f),
            [PartyRole.PhysRangedDps] = new(6.2f, 4.9f), [PartyRole.CasterDps] = new(-6.6f, 4.7f),
        },
        TopP2PartySynergyLpduAi.Kr.LineUp, MainTankTakesBothBusters: false);
}
