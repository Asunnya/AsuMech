using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.M12s.M12sConstants;
using Scenario = AsuMech.Scenarios.M12s.Replication1.M12sReplication1Scenario;

namespace AsuMech.Scenarios.M12s.Replication1;

public sealed class M12sReplication1Ai(bool korean = false) : IScenarioAi<M12sReplication1State>
{
    public string Name => korean ? M12sKr.Name : "DN Replication";

    private const float PairRing = 11f;
    private const float NearTheAxis = 40f;
    private const float AwayFromTheAxis = 50f;
    private static readonly Vector2 BehindTheBoss = new(0f, 7f);
    private static readonly Vector2 InFrontOfTheBoss = new(0f, -4f);
    private const float HuddleRadius = 1.5f;
    private const float PartyAwayFromTheFollowUp = 10f;
    private const float TanksBehindTheFollowUp = 2f;
    private const float TanksApart = 9.5f;

    private static readonly IReadOnlyDictionary<int, Vector2> LetterSpotsWhenOuterFireSouthEastAndCleavesVertical = new Dictionary<int, Vector2>
    {
        [0] = new(0.7f, -13.6f),
        [1] = new(13.7f, 0f),
        [2] = new(-0.7f, 13.55f),
        [3] = new(-13.6f, 0f),
    };

    private static readonly IReadOnlyDictionary<int, Vector2> NumberSpotsWhenInnerDarkSouthEastAndCleavesVertical = new Dictionary<int, Vector2>
    {
        [1] = new(6.7f, -1.4f),
        [2] = new(-1.4f, 6.7f),
    };

    private M12sReplication1State state = null!;
    private SimWorld world = null!;

    public void Run(M12sReplication1State stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(korean ? KrPairs : PairsOnTheIntercardinals));
        ai.Move(Scenario.FirstDarkAt + 0.05f, () => ByRole(role => Huddle(BehindTheBoss, role)), sprint: true);
        ai.Move(Scenario.ElementClonesDashAt + 1f, () => ByRole(SecondSetSpot), jitter: 0f);
        ai.Move(Scenario.SecondDarkAt + 0.05f, () => ByRole(korean ? KrTanksInFrontPartyBehind : MainTankInFrontEveryoneElseBehind), sprint: true);
        ai.Move(Scenario.SobatKickAt + 0.05f, () => ByRole(korean ? KrEveryoneBehindTheSecondKick : AwayFromTheFollowUpKick), sprint: true);
        if (korean) ai.Move(Scenario.SobatRepeatAt + 0.5f, () => AiMove.Create(Enum.GetValues<PartyRole>().Select(KrTanksToElevenAndOne).ToArray()).NaturalOrder(), jitter: 0f, sprint: true);
    }

    private static Vector2 PairsOnTheIntercardinals(PartyRole role) => role switch
    {
        PartyRole.MeleeDpsA => PairSpot(0, NearTheAxis),
        PartyRole.MainTank => PairSpot(0, AwayFromTheAxis),
        PartyRole.ShieldHealer => PairSpot(1, NearTheAxis),
        PartyRole.CasterDps => PairSpot(1, AwayFromTheAxis),
        PartyRole.MeleeDpsB => PairSpot(2, NearTheAxis),
        PartyRole.OffTank => PairSpot(2, AwayFromTheAxis),
        PartyRole.RegenHealer => PairSpot(3, NearTheAxis),
        _ => PairSpot(3, AwayFromTheAxis),
    };

    private static Vector2 PairSpot(int intercard, float degreesFromNorthSouth)
    {
        var east = intercard is 0 or 1 ? 1f : -1f;
        var south = intercard is 1 or 2 ? 1f : -1f;
        var angle = degreesFromNorthSouth * MathF.PI / 180f;
        return new Vector2(east * PairRing * MathF.Sin(angle), south * PairRing * MathF.Cos(angle));
    }

    private static Vector2 Huddle(Vector2 around, PartyRole role)
    {
        var angle = (int)role * MathF.PI / 4f;
        return around + HuddleRadius * new Vector2(MathF.Sin(angle), MathF.Cos(angle));
    }

    private Vector2 SecondSetSpot(PartyRole role)
    {
        var hasDark = world.Party.Get(role)?.HasStatus(StatusId.DarkResistanceDownII) == true;
        if (korean) return KrSecondSetSpot(role, hasDark);
        var outerFire = state.OuterFireIntercard;
        var outerDark = state.OuterDarkIntercard;
        return (IsMelee(role), hasDark) switch
        {
            (true, true) => Vector2.Zero,
            (false, true) => LetterSpot(FirstClockwiseFromNorth(outerFire)),
            (false, false) => LetterSpot(IsHealer(role) ? FirstClockwiseFromNorth(outerDark) : FirstCounterclockwiseFromNorthwest(outerDark)),
            (true, false) => NumberSpot(IsTank(role) ? FirstClockwiseFromNorth(outerFire) : FirstCounterclockwiseFromNorthwest(outerFire)),
        };
    }

    private static int FirstClockwiseFromNorth(int intercard) => intercard == 3 ? 0 : intercard;

    private static int FirstCounterclockwiseFromNorthwest(int intercard) => intercard == 3 ? 3 : intercard + 1;

    private Vector2 LetterSpot(int cardinal) => FromTheReferenceLayout(LetterSpotsWhenOuterFireSouthEastAndCleavesVertical[IntoTheReferenceLayout(cardinal)]);

    private Vector2 NumberSpot(int cardinal) => FromTheReferenceLayout(NumberSpotsWhenInnerDarkSouthEastAndCleavesVertical[IntoTheReferenceLayout(cardinal)]);

    private int QuarterTurnsFromTheReferenceLayout => (state.OuterFireIntercard + 3) % 4;

    private bool MirroredFromTheReferenceLayout => state.VerticalCleaves != (QuarterTurnsFromTheReferenceLayout % 2 == 0);

    private int IntoTheReferenceLayout(int cardinal)
    {
        var turned = (cardinal - QuarterTurnsFromTheReferenceLayout + 4) % 4;
        return MirroredFromTheReferenceLayout ? 3 - turned : turned;
    }

    private Vector2 FromTheReferenceLayout(Vector2 spot)
    {
        var p = MirroredFromTheReferenceLayout ? new Vector2(spot.Y, spot.X) : spot;
        for (var i = 0; i < QuarterTurnsFromTheReferenceLayout; i++)
            p = new Vector2(-p.Y, p.X);
        return p;
    }

    private static Vector2 MainTankInFrontEveryoneElseBehind(PartyRole role)
        => role == PartyRole.MainTank ? InFrontOfTheBoss : Huddle(BehindTheBoss, role);

    private Vector2 AwayFromTheFollowUpKick(PartyRole role)
    {
        var tank = world.Party.Get(PartyRole.MainTank);
        var towardTheTank = tank is null ? MathF.PI : MathF.Atan2(tank.Position.X, tank.Position.Z);
        var heading = towardTheTank + state.SobatTurns * MathF.PI / 2f;
        var kick = new Vector2(MathF.Sin(heading), MathF.Cos(heading));
        var side = new Vector2(-kick.Y, kick.X);
        return role switch
        {
            PartyRole.MainTank => -TanksBehindTheFollowUp * kick + TanksApart * side,
            PartyRole.OffTank => -TanksBehindTheFollowUp * kick - TanksApart * side,
            _ => Huddle(-PartyAwayFromTheFollowUp * kick, role),
        };
    }

    private static bool IsMelee(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    private static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;

    private static bool IsHealer(PartyRole role) => role is PartyRole.RegenHealer or PartyRole.ShieldHealer;

    public string? Group => korean ? M12sKr.Group : null;

    private const float KrPairRing = 9.5f;
    private const float KrTankBesideTheAxis = 41f;
    private const float KrPartnerBesideTheAxis = 49f;
    private const float KrTowardTheInnerFireClone = 1.34f;
    private const float KrTanksInFront = 7f;
    private const float KrBesideTheParty = 3f;
    private Vector2 secondKick;

    private static Vector2 KrPairs(PartyRole role) => role switch
    {
        PartyRole.MainTank => KrPairSpot(-1, -1, KrTankBesideTheAxis),
        PartyRole.MeleeDpsA => KrPairSpot(-1, -1, KrPartnerBesideTheAxis),
        PartyRole.CasterDps => KrPairSpot(1, -1, KrTankBesideTheAxis),
        PartyRole.ShieldHealer => KrPairSpot(1, -1, KrPartnerBesideTheAxis),
        PartyRole.OffTank => KrPairSpot(1, 1, KrTankBesideTheAxis),
        PartyRole.MeleeDpsB => KrPairSpot(1, 1, KrPartnerBesideTheAxis),
        PartyRole.PhysRangedDps => KrPairSpot(-1, 1, KrTankBesideTheAxis),
        _ => KrPairSpot(-1, 1, KrPartnerBesideTheAxis),
    };

    private static Vector2 KrPairSpot(int east, int south, float degreesFromNorthSouth)
    {
        var (sin, cos) = MathF.SinCos(degreesFromNorthSouth * MathF.PI / 180f);
        return KrPairRing * new Vector2(east * sin, south * cos);
    }

    private Vector2 KrSecondSetSpot(PartyRole role, bool hasDark)
    {
        var outerFire = state.OuterFireIntercard;
        var outerDark = state.OuterDarkIntercard;
        return (IsMelee(role), hasDark) switch
        {
            (true, true) => KrTowardTheInnerFireClone * new Vector2(outerDark is 0 or 1 ? 1f : -1f, outerDark is 1 or 2 ? 1f : -1f),
            (false, true) => LetterSpot(LeftOfTheClone(outerFire)),
            (false, false) => LetterSpot(IsHealer(role) ? LeftOfTheClone(outerDark) : RightOfTheClone(outerDark)),
            (true, false) => NumberSpot(IsTank(role) ? RightOfTheClone(outerFire) : LeftOfTheClone(outerFire)),
        };
    }

    private static int LeftOfTheClone(int intercard) => intercard;

    private static int RightOfTheClone(int intercard) => (intercard + 1) % 4;

    private static Vector2 KrTanksInFrontPartyBehind(PartyRole role) => role switch
    {
        PartyRole.MainTank => InFrontOfTheBoss + new Vector2(-0.5f, 0f),
        PartyRole.OffTank => InFrontOfTheBoss + new Vector2(0.5f, 0f),
        _ => Huddle(BehindTheBoss, role),
    };

    private Vector2 KrEveryoneBehindTheSecondKick(PartyRole role)
    {
        var tank = world.Party.Get(PartyRole.MainTank);
        var towardTheTank = tank is null ? MathF.PI : MathF.Atan2(tank.Position.X, tank.Position.Z);
        var heading = towardTheTank + state.SobatTurns * MathF.PI / 2f;
        secondKick = new Vector2(MathF.Sin(heading), MathF.Cos(heading));
        return role switch
        {
            PartyRole.MainTank => KrBesideTheParty * (LeftOf(secondKick) - secondKick),
            PartyRole.OffTank => KrBesideTheParty * (-LeftOf(secondKick) - secondKick),
            _ => Huddle(-PartyAwayFromTheFollowUp * secondKick, role),
        };
    }

    private Vector2? KrTanksToElevenAndOne(PartyRole role) => role switch
    {
        PartyRole.MainTank => KrTanksInFront * (secondKick + LeftOf(secondKick)),
        PartyRole.OffTank => KrTanksInFront * (secondKick - LeftOf(secondKick)),
        _ => null,
    };

    private static Vector2 LeftOf(Vector2 facing) => new(facing.Y, -facing.X);

    private static IAiMove ByRole(Func<PartyRole, Vector2> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => (Vector2?)at(role)).ToArray()).NaturalOrder();
}
