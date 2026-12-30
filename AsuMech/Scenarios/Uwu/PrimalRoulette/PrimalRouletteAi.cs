using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Uwu.PrimalRoulette;

public sealed class PrimalRouletteAi(bool lpdu = false, bool kr = false) : IScenarioAi<PrimalRouletteState>
{
    public static PrimalRouletteAi Lpdu => new(lpdu: true);
    public static PrimalRouletteAi Kr => new(kr: true);

    public string Name => kr ? "KR" : lpdu ? "EU · LPDU" : "NAUR (party right)";
    public string Group => kr ? "KR" : lpdu ? "EU" : "NA";

    public static readonly Vector2 North = new(0f, -17.5f);
    public static readonly Vector2 NorthWest = new(-12f, -12.5f);
    public static readonly Vector2 JustInsideWaymarkThree = new(-7.1f, -6.9f);
    public static readonly Vector2 JustInsideWaymarkFour = new(-13.4f, -13.4f);

    private readonly Vector2 home = kr ? JustInsideWaymarkThree : North;
    private readonly Vector2 outOfTheDash = kr ? JustInsideWaymarkFour : NorthWest;

    private const float WickedWheelEdge = 10.5f;
    private const float InsideTheTornado = 3.5f;
    private const float LimitBreakReady = 27.8f;
    private const float TankLimitBreakAt = 28.8f;

    private static readonly Vector2 TanksBesideUltima = new(-4.3f, 3.5f);
    private static readonly Vector2 PartyBesideUltima = new(4f, 4.5f);
    private static readonly Vector2 TanksSouthOrb = new(-9.5f, 6.5f);
    private static readonly Vector2 PartySouthOrb = new(9.5f, 6.5f);
    private static readonly Vector2 TanksNorthOrb = new(-9.5f, -6.5f);
    private static readonly Vector2 PartyNorthOrb = new(9.5f, -6.5f);

    private PrimalRouletteState state = null!;
    private SimWorld world = null!;

    public void Run(PrimalRouletteState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, () => kr ? CornersCloseToUltima() : TanksAndParty(TanksBesideUltima, PartyBesideUltima));
        if (lpdu || kr)
        {
            world.Events.Add(LimitBreakReady, () => world.Party.LimitBreak.Set(1f));
            world.Events.Add(TankLimitBreakAt, MainTankLimitBreakIfBothTanksAreBots);
        }
        if (kr) ai.Move(30.15f, EachCornerOntoItsOwnOrb);
        else
        {
            ai.Move(30.15f, () => TanksAndParty(TanksSouthOrb, PartySouthOrb));
            ai.Move(32.20f, () => TanksAndParty(TanksNorthOrb, PartyNorthOrb));
        }
        ai.Move(35.30f, () => AiMove.All(home));

        for (var segment = 0; segment < PrimalRouletteState.SegmentStarts.Length; segment++)
        {
            var start = PrimalRouletteState.SegmentStarts[segment];
            var anchor = StartAnchor(state, segment);
            switch (state.Order[segment])
            {
                case Primal.Titan: DodgeTripleWeights(ai, start, anchor); break;
                case Primal.Ifrit: BaitEruptionsThenSprintToTheIntercard(ai, start); break;
                default: OutOfTheWheelThenIntoTheTornado(ai, start, anchor); break;
            }
        }

        ai.Move(115.50f, () => AiMove.All(home));
    }

    private void MainTankLimitBreakIfBothTanksAreBots()
    {
        if (world.Party.Get(PartyRole.MainTank) is not { } mainTank || world.Party.Get(PartyRole.OffTank) is not { } offTank) return;
        if (!world.Party.IsBotDriven(mainTank) || !world.Party.IsBotDriven(offTank)) return;
        world.Party.UseLimitBreak(PartyRole.MainTank);
    }

    public Vector2 StartAnchor(PrimalRouletteState roulette, int segment) => roulette.FollowsIfrit(segment) ? outOfTheDash : home;

    private Vector2 OtherAnchor(Vector2 anchor) => anchor == home ? outOfTheDash : home;

    private static Vector2 TowardCentre(Vector2 anchor, float radius) => Vector2.Normalize(anchor) * radius;

    private static IAiMove CornersCloseToUltima() => OneOneThreeThree(new(-1.6f, -1.6f), new(1.6f, -1.6f), new(-1.6f, 1.6f), new(1.6f, 1.6f));

    private static IAiMove EachCornerOntoItsOwnOrb() => OneOneThreeThree(TanksNorthOrb, PartyNorthOrb, TanksSouthOrb, PartySouthOrb);

    private static IAiMove OneOneThreeThree(Vector2 northWest, Vector2 northEast, Vector2 southWest, Vector2 southEast) =>
        AiMove.Create(northWest, northEast, southEast, southWest, southWest, southWest, southEast, southEast).NaturalOrder();

    private static IAiMove TanksAndParty(Vector2 tanks, Vector2 party) =>
        AiMove.Create(tanks, tanks, party, party, party, party, party, party).NaturalOrder();

    private void DodgeTripleWeights(AiManager ai, float start, Vector2 anchor)
    {
        var other = OtherAnchor(anchor);
        ai.Move(start + 4.30f, () => AiMove.All(other), sprint: true);
        ai.Move(start + 7.30f, () => AiMove.All(anchor), sprint: true);
        ai.Move(start + 10.30f, () => AiMove.All(other), sprint: true);
        ai.Move(start + 16.50f, () => AiMove.All(home));
    }

    private void BaitEruptionsThenSprintToTheIntercard(AiManager ai, float start) =>
        ai.Move(start + 6.40f, () => AiMove.All(outOfTheDash), sprint: true);

    private void OutOfTheWheelThenIntoTheTornado(AiManager ai, float start, Vector2 anchor)
    {
        ai.Move(start + 1.00f, () => AiMove.All(TowardCentre(anchor, WickedWheelEdge)));
        ai.Move(start + 9.25f, () => AiMove.All(TowardCentre(anchor, InsideTheTornado)));
        ai.Move(start + 22.65f, () => AiMove.All(home), sprint: true);
    }
}
