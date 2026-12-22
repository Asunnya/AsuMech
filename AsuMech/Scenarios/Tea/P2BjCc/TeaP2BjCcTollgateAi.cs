using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Tea.TeaConstants;

namespace AsuMech.Scenarios.Tea.P2BjCc;

public sealed class TeaP2BjCcTollgateAi : IScenarioAi<TeaP2BjCcState>
{
    public string Name => "Tuufless (Elemental)";
    public string Group => "JP";

    private const float LookEvery = 0.1f;
    private const float LastLook = 185f;
    private const float Arrived = 0.15f;
    private const float Clearance = 1.9f;
    private const float ClearanceOfStanding = 1.55f;
    private const float Standing = 0.5f;
    private const float StandingSlack = 0.4f;
    private const float LooksAhead = 0.9f;
    private const float NoticedWithin = 7f;
    private const float PartnerOffItsSpot = 6f;
    private const float LatestStart = 0.4f;
    private const float Scatter = 0.2f;
    private const float EdgeRadius = 18.3f;
    private const float WallSpot = 18.9f;
    private const float ClearOfDash = 5f;
    private const float EdgeSpacing = 11f;
    private const float TollgateOpens = 97.4f;
    private const float WaitsAtTheGateUntil = 106.5f;
    private const float NorthernmostBeforeThePass = -11f;
    private const float FromMineCentre = 1.6f;

    private static readonly float[] Headings = [0f, 20f, -20f, 40f, -40f, 65f, -65f, 90f, -90f, 125f, -125f];
    private static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
    private static readonly PartyRole[] ClockwiseFromNorth = [PhysRangedDps, CasterDps, ShieldHealer, MainTank, MeleeDpsB, MeleeDpsA, OffTank, RegenHealer];

    private static readonly Vector2 FirstLightningSpot = new(9f, 4.1f);
    private static readonly Vector2 SouthOfTheLine = new(0f, 3.7f);

    private TeaP2BjCcState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;
    private readonly Seat[] seats = Enumerable.Range(0, 8).Select(_ => new Seat()).ToArray();
    private readonly List<Vector2> mines = [];
    private bool shieldSeen;
    private bool shieldDown;
    private PartyRole? secondWaterDps;

    private sealed class Seat
    {
        public Vector2? Goal;
        public float StartsAt;
        public PartyRole? Partner;
        public bool Steered;
        public Vector2 LastSeen;
        public Vector2 Velocity;
        public Action? OnceMet;
    }

    public void Run(TeaP2BjCcState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world);
        mines.Clear();
        shieldSeen = shieldDown = false;
        secondWaterDps = null;
        foreach (var role in PerRole.All)
            seats[(int)role] = new Seat { LastSeen = At(role) };

        Go(1.0f, 5f, StartingSpread);
        Go(25.4f, 31f, OutOfTheChakrams);
        Go(32.4f, 36.2f, () => Spread(offTank: new(-0.3f, -2.3f), mainTank: new(5.6f, 1.8f)));
        Go(35.6f, 38.4f, () => [(MainTank, new(-5.7f, 1.2f))]);
        Go(38.9f, 41f, TanksCentreTheRobots);
        Pass(39.6f, 44.5f, FirstPassPairs, FirstPassSpot);
        Go(46.1f, 48.3f, () => [(MainTank, new(-1.1f, 7.2f)), (MeleeDpsA, new(0.3f, 6.9f))]);
        Meet(46.1f, MeleeDpsA, MainTank);
        Go(46.2f, 52f, FirstWaterAndLightning);
        Go(49.2f, 52f, MainTankBackWestAndHisPartnerOut);
        Go(53.7f, 60f, BackSouthOrToTheWalls);
        Go(55.6f, 60f, IntoTheSouthSector);
        Go(61.9f, 63.4f, () => [(RegenHealer, new(-13.1f, 0f)), (ShieldHealer, new(13.1f, 0f))]);
        world.Events.Add(63.67f, SeeTheMinefields);
        Go(63.9f, 68f, EnumerationsAndIce);
        Go(65.0f, 68f, FlexMeleeIntoTheirSide);
        Go(67.2f, 68.7f, () => TankMine(OtherTank(state.IceTank)));
        Go(69.0f, 71.5f, () => TankMine(state.IceTank));
        Go(69.2f, 71.8f, () => TankPassSpot(OtherTank(state.IceTank)));
        Go(71.0f, 73.5f, () => TankPassSpot(state.IceTank));
        Pass(69.2f, 73.4f, SecondPassPairs, SecondPassSpot);
        Go(74.6f, 81f, SecondWater);
        Go(79.6f, 82.8f, SecondLightning);
        Go(83.5f, 89f, () =>
        [
            (MainTank, WestOfCruiseChaser()), (PhysRangedDps, new(-17.4f, -2.1f)), (MeleeDpsA, new(-14.1f, -2.1f)),
        ]);
        Go(83.6f, 87f, () => [(ShieldHealer, new(14f, 1.5f))]);
        Go(84.1f, 90f, () => [(CasterDps, new(-17.4f, 1.7f)), (MeleeDpsB, new(-14.1f, 1.7f))]);
        Go(87.9f, 91f, () => [(OffTank, SouthOfBruteJustice()), (RegenHealer, new(0f, -9.8f))]);
        Go(92.4f, 95f, () => [(MainTank, GateSpot(MainTank))]);
        Go(93.2f, 97f, () => [(OffTank, GateSpot(OffTank)), (ShieldHealer, GateSpot(ShieldHealer))]);
        Go(104.6f, 110f, ThirdLightningAndTheHealer);
        Go(113.4f, 121f, LineUpBesideTheIce);
        Go(113.4f, 118.5f, () => JudgmentPairs().Where(p => p.Dps == SecondWaterHolder).Select(SouthOfInLine));
        Go(113.45f, 120.5f, () => FromTheThirdWaterTo(ShieldHealer));
        Go(113.6f, 120.5f, () => FromTheThirdWaterTo(OffTank));
        Go(113.8f, 120.5f, () => FromTheThirdWaterTo(RegenHealer));
        Go(114.0f, 120.5f, () => FromTheThirdWaterTo(MainTank));
        Go(118.2f, 120.5f, () => [(ShieldHealer, LineSpot(ShieldHealer))]);
        Pass(120.8f, 124f, JudgmentPairs, partner => LineSpot(partner) + new Vector2(0f, 0.6f));
        Go(125.5f, 127f, () => [(MainTank, new(0f, -17.4f))]);
        Go(126.9f, 130f, () => [(MainTank, LineSpot(MainTank))]);
        Go(135.6f, 142f, AfterGavel);
        Go(148.0f, 157f, () => [(PhysRangedDps, new(0f, 16f))]);
        Go(159.2f, 160.8f, () => [(PhysRangedDps, new(0.3f, 18.9f))]);
        Go(168.4f, 175f, () => [(PhysRangedDps, new(-5.5f, -13.5f))]);

        world.Events.Add(0f, Look);
    }

    private static IEnumerable<(PartyRole, Vector2)> StartingSpread() => Spread(offTank: new(-5.7f, 1.5f), mainTank: new(5.8f, 1.5f));

    private static IEnumerable<(PartyRole, Vector2)> Spread(Vector2 offTank, Vector2 mainTank) =>
    [
        (PhysRangedDps, new(-2f, -5.9f)), (CasterDps, new(2.1f, -5.9f)), (RegenHealer, new(-5.6f, -2.8f)), (ShieldHealer, new(5.7f, -2.8f)),
        (OffTank, offTank), (MainTank, mainTank), (MeleeDpsA, new(-2f, 5.2f)), (MeleeDpsB, new(2.1f, 5.2f)),
    ];

    private IEnumerable<(PartyRole, Vector2)> OutOfTheChakrams()
    {
        var dashes = state.Objects.Chakrams.Where(c => c.IsActive)
            .Select(c => (From: Flat(c.Position), Along: new Vector2(MathF.Sin(c.Rotation), MathF.Cos(c.Rotation)))).ToList();
        var homes = StartingSpread().ToDictionary(s => s.Item1, s => Bearing(s.Item2));
        var taken = new List<float>();
        foreach (var role in ClockwiseFromNorth)
        {
            var bearing = ClearBearings(homes[role]).FirstOrDefault(b => dashes.All(d => MathF.Abs(Cross(d.Along, OnCompass(b) - d.From)) >= ClearOfDash)
                                                                          && taken.All(t => Apart(t, b) >= EdgeSpacing), homes[role]);
            taken.Add(bearing);
            yield return (role, OnCompass(bearing));
        }
    }

    private static IEnumerable<float> ClearBearings(float home)
    {
        for (var turn = 0f; turn <= 180f; turn += 2f)
        {
            yield return home + turn;
            yield return home - turn;
        }
    }

    private static IEnumerable<(PartyRole, Vector2)> TanksCentreTheRobots()
        => [(MainTank, new(-7.1f, 0f)), (OffTank, new(7f, 0f)), (RegenHealer, new(-5f, -7.3f)), (ShieldHealer, new(4.7f, -7.3f)), (MeleeDpsA, new(0f, 7.3f))];

    private static IEnumerable<(PartyRole, PartyRole)> FirstPassPairs()
        => [(MeleeDpsB, OffTank), (PhysRangedDps, RegenHealer), (CasterDps, ShieldHealer)];

    private static Vector2 FirstPassSpot(PartyRole partner) => partner switch
    {
        OffTank => new(7.4f, 0.5f),
        RegenHealer => new(-4.7f, -7.8f),
        _ => new(4.4f, -7.8f),
    };

    private IEnumerable<(PartyRole, Vector2)> FirstWaterAndLightning()
    {
        var carrier = state.FirstWater;
        yield return (carrier, new(0f, -12.4f));
        yield return carrier == RegenHealer ? (ShieldHealer, new(WallSpot, 0f)) : (RegenHealer, new(-WallSpot, 0f));
        yield return (OffTank, new(6.5f, 0f));
        foreach (var dps in Dps.Where(d => d != MeleeDpsA))
            if (dps == state.FirstLightning) yield return (dps, FirstLightningSpot);
            else if (dps == MeleeDpsB) yield return (dps, new(0.3f, -7.9f));
            else if (dps == PhysRangedDps) yield return (dps, new(-5f, -11.4f));
            else if (dps == CasterDps) yield return (dps, new(5.3f, -11.6f));
    }

    private IEnumerable<(PartyRole, Vector2)> MainTankBackWestAndHisPartnerOut()
        => [(MainTank, new(-7.3f, 0f)), (MeleeDpsA, state.FirstLightning == MeleeDpsA ? FirstLightningSpot : new(-0.5f, 6.2f))];

    private IEnumerable<(PartyRole, Vector2)> BackSouthOrToTheWalls()
    {
        yield return (RegenHealer, new(-WallSpot, 0f));
        yield return (ShieldHealer, new(WallSpot, 0f));
        yield return (OffTank, new(7.3f, 0f));
        yield return (MeleeDpsA, new(-4f, 7f));
        yield return (MeleeDpsB, new(4f, 7f));
        yield return (PhysRangedDps, state.FirstLightning == PhysRangedDps ? new(-2.8f, 9.8f) : new(-11.8f, 1f));
        yield return (CasterDps, state.FirstLightning == CasterDps ? new(2.8f, 9.8f) : new(11.8f, 1f));
    }

    private static IEnumerable<(PartyRole, Vector2)> IntoTheSouthSector()
        => [(PhysRangedDps, new(-2.8f, 9.8f)), (CasterDps, new(2.8f, 9.8f))];

    private void SeeTheMinefields()
    {
        if (state.Objects.BruteJustice is not { } bruteJustice) return;
        var from = Flat(bruteJustice.Position);
        mines.AddRange(PerRole.All.Where(IsUp).Select(At).OrderByDescending(at => Vector2.Distance(at, from)).Take(2).OrderBy(at => at.X));
    }

    private bool MeleeSwapSides => state.Enumerations.Contains(MeleeDpsA) == state.Enumerations.Contains(PhysRangedDps);

    private PartyRole WestMelee => MeleeSwapSides ? MeleeDpsB : MeleeDpsA;

    private PartyRole EastMelee => MeleeSwapSides ? MeleeDpsA : MeleeDpsB;

    private static PartyRole OtherTank(PartyRole tank) => tank == MainTank ? OffTank : MainTank;

    private IEnumerable<(PartyRole, Vector2)> EnumerationsAndIce()
    {
        yield return (RegenHealer, new(-6f, 10.2f));
        yield return (ShieldHealer, new(6f, 10.2f));
        yield return (state.IceTank, state.IceTank == OffTank ? new(5.3f, -5.8f) : new(-5.3f, -5.8f));
        if (!MeleeSwapSides) yield break;
        yield return (MeleeDpsA, new(0f, 4.4f));
        yield return (MeleeDpsB, new(0f, 8f));
    }

    private IEnumerable<(PartyRole, Vector2)> FlexMeleeIntoTheirSide()
        => MeleeSwapSides ? [(MeleeDpsA, new(4f, 7f)), (MeleeDpsB, new(-4f, 7f))] : [];

    private IEnumerable<(PartyRole, Vector2)> TankMine(PartyRole tank)
    {
        if (mines.Count < 2) yield break;
        var mine = tank == MainTank ? mines[0] : mines[1];
        yield return (tank, mine + Vector2.Normalize(At(tank) - mine) * FromMineCentre);
    }

    private static IEnumerable<(PartyRole, Vector2)> TankPassSpot(PartyRole tank) => [(tank, tank == MainTank ? new(-3.9f, 4.3f) : new(3.3f, 4.3f))];

    private IEnumerable<(PartyRole, PartyRole)> SecondPassPairs()
        => [(WestMelee, MainTank), (EastMelee, OffTank), (PhysRangedDps, RegenHealer), (CasterDps, ShieldHealer)];

    private static Vector2 SecondPassSpot(PartyRole partner) => partner switch
    {
        MainTank => new(-3.6f, 4.9f),
        OffTank => new(3.6f, 4.9f),
        RegenHealer => new(-5.4f, 10.2f),
        _ => new(5.4f, 10.2f),
    };

    private static IEnumerable<(PartyRole, Vector2)> SecondWater() =>
    [
        (MeleeDpsA, new(-2.1f, 12.5f)), (MeleeDpsB, new(2f, 12.5f)), (PhysRangedDps, new(-2.1f, 16.1f)), (CasterDps, new(2f, 16.1f)),
        (RegenHealer, new(-12.5f, 3.5f)), (ShieldHealer, new(14.1f, 6.9f)),
    ];

    private static IEnumerable<(PartyRole, Vector2)> SecondLightning()
        => [(MainTank, new(-2.2f, -2.4f)), (OffTank, new(2.6f, -2.4f)), (RegenHealer, new(-11.1f, -10.3f))];

    private Vector2 WestOfCruiseChaser() => Beside(state.Objects.CruiseChaser, new(-3.5f, 0f), new(-7.1f, 0f));

    private Vector2 SouthOfBruteJustice() => Beside(state.Objects.BruteJustice, new(0f, 6f), new(0.1f, 5.9f));

    private static Vector2 Beside(SimEnemy? robot, Vector2 offset, Vector2 otherwise) => robot is null ? otherwise : Flat(robot.Position) + offset;

    private IEnumerable<(PartyRole, PartyRole)> TollgatePairs()
        => from dps in Dps
           from support in Supports
           where NisiOf(dps) is { } brought ? state.Judgment[support] == brought : NisiOf(support) == state.Judgment[dps]
           select (dps, support);

    private IEnumerable<(PartyRole Dps, PartyRole Support)> JudgmentPairs()
        => Dps.Select(dps => (dps, Supports.First(s => state.Judgment[s] == state.Judgment[dps])));

    private static Vector2 GateSpot(PartyRole support) => support switch
    {
        RegenHealer => new(0f, -9.8f),
        MainTank => new(0f, -4.6f),
        OffTank => new(0.1f, 5.9f),
        _ => new(0.2f, 11.8f),
    };

    private void ThroughTheTollgate()
    {
        Pass(0.4f, 104f, TollgatePairs, support => GateSpot(support) + new Vector2(-0.6f, 0f), at: 97f);
        foreach (var dps in Dps)
            seats[(int)dps].OnceMet = () => Go(0f, 111f, () => [(dps, ThirdWaterSpot(dps))], at: 100f);
        world.Events.Add(MathF.Max(0f, WaitsAtTheGateUntil - world.Events.Elapsed), () =>
        {
            foreach (var dps in Dps) MoveOn(seats[(int)dps]);
        });
    }

    private static void MoveOn(Seat seat)
    {
        var then = seat.OnceMet;
        seat.OnceMet = null;
        then?.Invoke();
    }

    private PartyRole? SecondWaterHolder => secondWaterDps ??= Dps.Where(d => Shows(d, StatusId.WaterResistanceDownIIP2)).Cast<PartyRole?>().FirstOrDefault();

    private Vector2 ThirdWaterSpot(PartyRole dps)
    {
        if (dps == SecondWaterHolder) return new(-8.4f, 4.9f);
        return (dps == MeleeDpsB ? SecondWaterHolder ?? dps : dps) switch
        {
            MeleeDpsA => new(5.1f, 8.4f),
            CasterDps => new(8.3f, 8.3f),
            _ => new(8.3f, 4.8f),
        };
    }

    private static IEnumerable<(PartyRole, Vector2)> ThirdLightningAndTheHealer()
        => [(MainTank, new(4.1f, -11.4f)), (OffTank, new(-6f, -2.8f)), (ShieldHealer, new(2.1f, 8.4f))];

    private static Vector2 LineSpot(PartyRole support) => support switch
    {
        MainTank => new(-3.9f, -13.3f),
        RegenHealer => new(-7.4f, -13.3f),
        OffTank => new(-10.9f, -13.3f),
        _ => new(-14.3f, -13.3f),
    };

    private static IEnumerable<(PartyRole, Vector2)> LineUpBesideTheIce()
        => [(MainTank, new(5.2f, -17.4f)), (RegenHealer, LineSpot(RegenHealer)), (OffTank, LineSpot(OffTank)), (ShieldHealer, LineSpot(ShieldHealer) + SouthOfTheLine)];

    private static (PartyRole, Vector2) SouthOfInLine((PartyRole Dps, PartyRole Support) pair) => (pair.Dps, LineSpot(pair.Support) + SouthOfTheLine);

    private IEnumerable<(PartyRole, Vector2)> FromTheThirdWaterTo(PartyRole support)
        => JudgmentPairs().Where(p => p.Support == support && p.Dps != secondWaterDps).Select(SouthOfInLine);

    private bool CutsThroughTheLine(PartyRole role, Vector2 next) => role.IsDps() && world.Events.Elapsed is > 113f and < 120.8f && next.Y < NorthernmostBeforeThePass;

    private static IEnumerable<(PartyRole, Vector2)> AfterGavel() =>
    [
        (MainTank, new(6.2f, -15.5f)), (OffTank, new(7.1f, -16.1f)), (RegenHealer, new(-7.6f, -15.6f)), (ShieldHealer, new(-4.4f, -15.4f)),
        (MeleeDpsA, new(-6.2f, -15f)), (MeleeDpsB, new(-5.2f, -16.4f)), (CasterDps, new(-5.8f, -17.6f)), (PhysRangedDps, new(-5.5f, -13.5f)),
    ];

    private void Go(float time, float by, Func<IEnumerable<(PartyRole Role, Vector2 Spot)>> spots, float? at = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => world.Events.Add(time, () =>
        {
            foreach (var (role, spot) in spots()) Send(role, spot, null, at ?? time, by, NameOf(spots), file, line);
        }, file, line);

    private void Pass(float time, float by, Func<IEnumerable<(PartyRole Dps, PartyRole Support)>> pairs, Func<PartyRole, Vector2> spotBeside, float? at = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => world.Events.Add(time, () =>
        {
            foreach (var (dps, support) in pairs())
            {
                Send(dps, spotBeside(support), support, at ?? time, by, NameOf(pairs), file, line);
                seats[(int)support].Partner = dps;
            }
        }, file, line);

    private void Meet(float time, PartyRole dps, PartyRole support)
        => world.Events.Add(time, () =>
        {
            seats[(int)dps].Partner = support;
            seats[(int)support].Partner = dps;
        });

    private static string NameOf(Delegate positions) => positions.Method.Name.StartsWith('<') ? "" : positions.Method.Name;

    private void Send(PartyRole role, Vector2 spot, PartyRole? partner, float at, float by, string method, string file, int line)
    {
        if (world.Party.Get(role) is not { } member || !member.IsAlive()) return;
        var seat = seats[(int)role];
        ai.Order(member, new Vector3(spot.X, 0f, spot.Y), at, by, method: method, file: file, line: line);
        var dice = world.Stream("tollgate-bots");
        var (turn, off, late) = (dice.NextSingle() * MathF.Tau, dice.NextSingle() * Scatter, dice.NextSingle() * LatestStart);
        var isPlayer = ReferenceEquals(member, world.Party.Player);
        seat.Goal = isPlayer ? spot : spot + new Vector2(MathF.Cos(turn), MathF.Sin(turn)) * off;
        seat.StartsAt = world.Events.Elapsed + (isPlayer ? 0f : late);
        seat.Partner = partner ?? seat.Partner;
        seat.Steered = false;
    }

    private void Look()
    {
        foreach (var role in PerRole.All)
        {
            var seat = seats[(int)role];
            seat.Velocity = (At(role) - seat.LastSeen) / LookEvery;
            seat.LastSeen = At(role);
        }
        WatchTheShield();
        foreach (var role in PerRole.All)
        {
            if (!IsUp(role)) continue;
            FinishThePass(role);
            Steer(role);
        }
        if (world.Events.Elapsed < LastLook) world.Events.Add(LookEvery, Look);
    }

    private void WatchTheShield()
    {
        if (shieldDown) return;
        var up = state.Objects.PlasmaShield is { IsActive: true, Dead: false };
        if (shieldSeen && !up)
        {
            shieldDown = true;
            ThroughTheTollgate();
        }
        shieldSeen |= up;
    }

    private void FinishThePass(PartyRole role)
    {
        var seat = seats[(int)role];
        if (seat.Partner is not { } partner || NisiOf(role) is not { } mine || NisiOf(partner) != mine) return;
        seat.Partner = null;
        MoveOn(seat);
    }

    private void Steer(PartyRole role)
    {
        var seat = seats[(int)role];
        if (world.Party.Get(role) is not { } member || seat.Goal is not { } spot || world.Events.Elapsed < seat.StartsAt) return;
        var from = At(role);
        var goal = role.IsDps() && seat.Partner is { } partner && Vector2.Distance(At(partner), spot) < PartnerOffItsSpot ? At(partner) : spot;
        var toGoal = goal - from;
        var distance = toGoal.Length();
        var threats = PerRole.All.Where(other => other != role && IsUp(other) && Harmful(role, other) && Vector2.Distance(At(other), from) < NoticedWithin).ToList();
        if (distance < Arrived) return;
        var ahead = MathF.Min(LooksAhead, distance / AiManager.RunSpeed);
        var straight = toGoal / distance;
        if (Room(from, straight * AiManager.RunSpeed, ahead, threats) >= 0f)
        {
            if (seat.Steered || member.MoveDestination is not { } headed || Vector2.Distance(Flat(headed), goal) > 0.1f) Head(role, member, goal);
            seat.Steered = false;
            return;
        }
        seat.Steered = true;
        var ways = Headings.Select(turn => Rotate(straight, turn))
            .Where(way => !CutsThroughTheLine(role, from + way * 1.5f))
            .Where(way => (from + way * 1.5f).Length() < WallSpot || from.Length() >= WallSpot && Vector2.Dot(way, from) < 0f)
            .Select(way => (Way: way, Room: Room(from, way * AiManager.RunSpeed, LooksAhead, threats))).ToList();
        var clear = ways.Where(w => w.Room >= 0f).ToList();
        if (clear.Count > 0) Head(role, member, from + clear[0].Way * 1.5f);
        else if (ways.Count == 0 || Room(from, Vector2.Zero, LooksAhead, threats) >= -StandingSlack) Halt(role, member);
        else Head(role, member, from + ways.MaxBy(w => w.Room).Way * 1.5f);
    }

    private float Room(Vector2 from, Vector2 velocity, float ahead, List<PartyRole> threats)
        => threats.Count == 0 ? float.MaxValue : threats.Min(other =>
        {
            var offset = At(other) - from;
            var closing = seats[(int)other].Velocity - velocity;
            var nearest = closing.LengthSquared() < 1e-3f ? 0f : Math.Clamp(-Vector2.Dot(offset, closing) / closing.LengthSquared(), 0f, ahead);
            return (offset + closing * nearest).Length() - MathF.Min(seats[(int)other].Velocity.Length() < Standing ? ClearanceOfStanding : Clearance, offset.Length() - 0.01f);
        });

    private bool Harmful(PartyRole role, PartyRole other)
    {
        var (mine, theirs) = (NisiOf(role), NisiOf(other));
        if (mine == theirs || CopyLastsToGavel(role, mine, theirs) || CopyLastsToGavel(other, theirs, mine)) return false;
        return mine is not null && theirs is not null || seats[(int)role].Partner != other;
    }

    private bool CopyLastsToGavel(PartyRole taker, NisiLetter? held, NisiLetter? offered)
        => world.Events.Elapsed > TollgateOpens && held is null && offered == state.Judgment[taker];

    private void Head(PartyRole role, SimCharacter member, Vector2 to)
    {
        member.MoveTo(new Vector3(to.X, 0f, to.Y), AiManager.RunSpeed);
        var way = to - At(role);
        if (way.LengthSquared() > 1e-4f) seats[(int)role].Velocity = Vector2.Normalize(way) * AiManager.RunSpeed;
    }

    private void Halt(PartyRole role, SimCharacter member)
    {
        member.StopMoving();
        seats[(int)role].Velocity = Vector2.Zero;
    }

    private bool IsUp(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive();

    private bool Shows(PartyRole role, ushort status) => world.Party.Get(role)?.ShowsStatus(status) ?? false;

    private NisiLetter? NisiOf(PartyRole role)
    {
        foreach (var letter in Enum.GetValues<NisiLetter>())
            if (Shows(role, StatusId.FinalDecreeNisi(letter))) return letter;
        return null;
    }

    private Vector2 At(PartyRole role) => world.Party.Get(role) is { } member ? Flat(member.Position) : Vector2.Zero;

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    private static float Bearing(Vector2 at) => float.RadiansToDegrees(MathF.Atan2(at.X, -at.Y));

    private static Vector2 OnCompass(float bearing) => Flat(Geometry.OnCompass(bearing, EdgeRadius));

    private static float Apart(float a, float b) => MathF.Abs(MathF.IEEERemainder(a - b, 360f));

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        var (sin, cos) = MathF.SinCos(float.DegreesToRadians(degrees));
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }
}
