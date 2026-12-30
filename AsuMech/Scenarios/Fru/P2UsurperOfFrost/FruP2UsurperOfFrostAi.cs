using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Legacy;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState.DiamondDustRolls;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState.MirrorMirrorRolls;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState.LightRampantRolls;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState.IceVeilRolls;

namespace AsuMech.Scenarios.Fru.P2UsurperOfFrost;

public sealed class FruP2UsurperOfFrostAi : IScenarioAi<FruP2UsurperOfFrostState>
{
    public string Name { get; }
    public string Group { get; }
    public IReadOnlyList<PartyRole>? LightRampantChainRing { get; }

    private readonly Action<SimWorld> quadrupleSlap;
    private readonly Action<DiamondDustRolls, SimWorld> diamondDust;
    private readonly Action<MirrorMirrorRolls, SimWorld, bool> mirrorMirror;
    private readonly Action<LightRampantRolls, SimWorld> lightRampant;
    private readonly Action<IceVeilRolls, SimWorld> iceVeil;

    private FruP2UsurperOfFrostAi(string name, string group, Action<DiamondDustRolls, SimWorld> diamondDust,
        Action<MirrorMirrorRolls, SimWorld, bool> mirrorMirror, Action<LightRampantRolls, SimWorld> lightRampant, IReadOnlyList<PartyRole>? lightRampantChainRing = null,
        PartyRole takesBothSlaps = PartyRole.MainTank, IceVeil.Layout? crystals = null)
    {
        Name = name;
        Group = group;
        quadrupleSlap = new QuadrupleSlap(takesBothSlaps).Run;
        this.diamondDust = diamondDust;
        this.mirrorMirror = mirrorMirror;
        this.lightRampant = lightRampant;
        iceVeil = new IceVeil(crystals ?? IceVeil.Layout.TanksNorthAndEast).Run;
        LightRampantChainRing = lightRampantChainRing;
    }

    public static FruP2UsurperOfFrostAi Na() => new("NA", "NA",
        new DiamondDust(DiamondDust.Layout.PartnerSwap).Run, new MirrorMirror(MirrorMirror.Layout.LesBin).Run, new LightRampant(LightRampant.Layout.Conga).Run);

    public static FruP2UsurperOfFrostAi JpMana() => new("JP · Mana", "JP",
        new DiamondDustJp().Run, new MirrorMirror(MirrorMirror.Layout.LesBin).Run, new LightRampantJp(LightRampantJp.FirstOfTheRingStartsSouthwest).Run, LightRampantJp.ClockwiseRing);

    public static FruP2UsurperOfFrostAi EuLpdu() => new("EU · LPDU", "EU",
        new DiamondDust(DiamondDust.Layout.Lpdu).Run, new MirrorMirror(MirrorMirror.Layout.Lpdu).Run, new LightRampant(LightRampant.Layout.Lpdu).Run);

    public static FruP2UsurperOfFrostAi Kr() => new("KR · 09STOP", "KR",
        new DiamondDust(DiamondDust.Layout.ClockPartnerSwap).Run, new MirrorMirror(MirrorMirror.Layout.TanksOnTheOutside).Run,
        new LightRampantJp(LightRampantJp.FartherFromNortheastStartsSouthwest).Run, LightRampantJp.ClockwiseRing,
        takesBothSlaps: PartyRole.OffTank, crystals: IceVeil.Layout.TanksNorthAndSouth);

    public void Run(FruP2UsurperOfFrostState state, SimWorld world)
    {
        if (state.Plays(P2Practice.QuadrupleSlap)) quadrupleSlap(world);
        if (state.DiamondDust is { } diamondDustRolls) diamondDust(diamondDustRolls, world);
        if (state.MirrorMirror is { } mirrorMirrorRolls) mirrorMirror(mirrorMirrorRolls, world, state.Plays(P2Practice.DiamondDust));
        if (state.LightRampant is { } lightRampantRolls) lightRampant(lightRampantRolls, world);
        if (state.IceVeil is { } iceVeilRolls) iceVeil(iceVeilRolls, world);
    }

    internal sealed class IceVeil(IceVeil.Layout crystals)
    {
        private const float MeleeRadius = 17f;
        private const float StormSidestep = 4f;
        private const float BehindDarkRadius = 11.3f;
        private const float VeilRadius = 7f;
        private const int StormsDodgedBesideTheLight = 4;
        private const float LeaveTheSecondRayPuddle = 1.28f;
        private const float StormResolves = 3.3f;

        private IceVeilRolls state = null!;

        public void Run(IceVeilRolls stateParam, SimWorld world)
        {
            state = stateParam;
            var ai = new AiManager(world);
            ai.Move(177.76f, () => ByRole(role => Point(Octant(role), 2)), arrivalTime: 180.26f);
            ai.Move(209.06f, () => ByRole(role => Light(role) is { } light ? BesideLight(light, 1) : BehindDark(role)), jitter: 0f, arrivalTime: 213.26f);
            for (var wave = 0; wave < StormsDodgedBesideTheLight; wave++)
            {
                var w = wave;
                var side = w % 2 == 0 ? -1 : 1;
                ai.Move(StormAt[w] + 0.35f, () => ByRole(role => Light(role) is { } light && state.LightFallsAt(light) > StormAt[w] ? BesideLight(light, side) : null),
                    jitter: 0f, arrivalTime: StormAt[w] + 1.8f);
            }
            ai.Move(HiemalRayAt[1] + LeaveTheSecondRayPuddle, () => ByRole(role => Light(role) is { } light ? Point(light * 2, VeilRadius) : null), jitter: 0f);
            ai.Move(StormAt[^1] + 0.35f, () => ByRole(role => Light(role) is { } light && state.LightFallsAt(light) > StormAt[^1] ? PastTheCentre(light) : null), jitter: 0f);
            ai.Move(StormAt[^1] + StormResolves + 0.3f, () => ByRole(role => Light(role) is { } light ? Point(light * 2, VeilRadius) : null), jitter: 0f);
        }

        private static Vector3 PastTheCentre(int light) => Point(light * 2 + 4, 1);

        private int? Light(PartyRole role) => Array.IndexOf(crystals.Lights, role) is >= 0 and var light ? light : null;

        private int Dark(PartyRole role) => Array.IndexOf(crystals.Darks, role);

        private float Octant(PartyRole role) => Light(role) is { } light ? light * 2 : Dark(role) * 2 + 1;

        private static Vector3 BesideLight(int light, int side)
        {
            var tangent = Point(light * 2 + 2, 1);
            return Point(light * 2, MeleeRadius) + side * StormSidestep * tangent;
        }

        private Vector3 BehindDark(PartyRole role) => Point(Dark(role) * 2 + 1, BehindDarkRadius);

        private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

        public sealed record Layout(PartyRole[] Lights, PartyRole[] Darks)
        {
            public static Layout TanksNorthAndEast { get; } = new(
                Lights: [PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.MeleeDpsA],
                Darks: [PartyRole.CasterDps, PartyRole.ShieldHealer, PartyRole.RegenHealer, PartyRole.PhysRangedDps]);

            public static Layout TanksNorthAndSouth { get; } = new(
                Lights: [PartyRole.MainTank, PartyRole.MeleeDpsB, PartyRole.OffTank, PartyRole.MeleeDpsA],
                Darks: [PartyRole.ShieldHealer, PartyRole.CasterDps, PartyRole.RegenHealer, PartyRole.PhysRangedDps]);
        }
    }

    internal sealed class QuadrupleSlap(PartyRole takesBoth)
    {
        private readonly PartyRole coTank = takesBoth == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;

        private SimWorld world = null!;

        public void Run(SimWorld worldParam)
        {
            world = worldParam;
            var ai = new AiManager(world);
            ai.Move(0.5f, () => ByRole(AroundTheUsurper), arrivalTime: TargetableAt);
            if (takesBoth != PartyRole.MainTank) world.Events.Add(TargetableAt + 0.7f, () => Provoke(takesBoth));
            world.Events.Add(FirstSlapAt + 2.9f, InvulnBothSlaps);
            world.Events.Add(SecondSlapHits + 0.7f, () => Provoke(coTank));
        }

        private void InvulnBothSlaps()
        {
            if (world.Party.Get(takesBoth) is { } tank && tank.IsAlive() && world.Party.IsBotDriven(tank))
                DamageSolver.GiveBotInvuln(tank, 10f);
        }

        private void Provoke(PartyRole provoker)
        {
            if (world.Party.Get(provoker) is not { } tank || !tank.IsAlive() || !world.Party.IsBotDriven(tank)) return;
            world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.UsurperP2)?.Provoke(tank);
        }

        private Vector3? AroundTheUsurper(PartyRole role) => role switch
        {
            _ when role == takesBoth => new Vector3(0, 0, -4),
            _ when role == coTank => new Vector3(2.5f, 0, -3.5f),
            PartyRole.MeleeDpsA => new Vector3(-3, 0, 1),
            PartyRole.MeleeDpsB => new Vector3(3, 0, 1),
            PartyRole.RegenHealer => new Vector3(-3, 0, 8),
            PartyRole.ShieldHealer => new Vector3(3, 0, 8),
            PartyRole.PhysRangedDps => new Vector3(-6, 0, 7),
            _ => new Vector3(6, 0, 7),
        };

        private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
    }

    internal sealed class DiamondDust(DiamondDust.Layout rim)
    {
        private const float SlideDistance = 32f;
        private const float SlideSeconds = 1f;
        private const float PuddleRadius = 6f;
        private const float NeedleCircleRadius = 5f;
        private const float NeedleLineHalfWidth = 2.5f;
        private const float EdgeRadius = 19f;
        private const float EdgeSearchOctants = 25f / 45f;
        private const float HolyRimRadius = 18f;
        private const float FirstTwinSlideAt = 69.03f;
        private const float SecondTwinSlideAt = 71.38f;

        private DiamondDustRolls state = null!;
        private SimWorld world = null!;
        private readonly List<(int Wave, Vector3 Position)> puddles = [];

        public void Run(DiamondDustRolls stateParam, SimWorld worldParam)
        {
            state = stateParam;
            world = worldParam;
            puddles.Clear();
            var ai = new AiManager(world);
            ai.Move(39.28f, () => ByRole(KickSpot), arrivalTime: 44.58f);
            ai.Move(44.68f, () => ByRole(StoneSpot), arrivalTime: 47.28f);
            ai.Move(47.33f, () => ByRole(KnockbackSpot), jitter: 0f, arrivalTime: 51.38f);
            ai.Move(53.03f, () => ByRole(NeedleSafeEdgeSpot), jitter: 0f, arrivalTime: 54.03f);
            ai.Move(54.08f, () => ByRole(role => HolySpot(role, 0)), arrivalTime: 55.38f);
            for (var wave = 0; wave < HolyWaves; wave++)
            {
                var w = wave;
                world.Events.Add(HolyAt(w) - FruPuddles.SnapshotBeforeHit, () => RememberHolyPuddles(w));
                ai.Move(HolyAt(w), () => ByRole(role => HolySpot(role, w + 1)), arrivalTime: HolyAt(w + 1));
            }
            ai.Move(HolyAt(HolyWaves), () => ByRole(IceSpot), arrivalTime: 63.88f);
            world.Events.Add(63.88f, FaceAwayFromGaze);
            world.Events.Add(IceStart + 0.2f, SlideInFrontWhenBesideTheMirror);
            world.Events.Add(FirstTwinSlideAt, () => SlideAcrossTheMirror(behind: state.Stillness));
            world.Events.Add(SecondTwinSlideAt, () => SlideAcrossTheMirror(behind: !state.Stillness));
            world.Events.Add(IceEnd, puddles.Clear);
        }

        private static bool GroupOne(PartyRole role) => ((int)role & 1) == 0;

        private int Clock(PartyRole role)
        {
            var original = rim.Clocks[(int)role];
            var requiredParity = (state.FirstIcicle + (state.Marked(role) ? 1 : 0)) & 1;
            return (original + ((original & 1) == requiredParity ? 0 : (int)role < 4 ? 7 : 1)) % 8;
        }

        private Vector3? KickSpot(PartyRole role) => Point(Clock(role), (state.Axe ? 16 : 0) + (state.Marked(role) ? 3 : 1));

        private Vector3? StoneSpot(PartyRole role)
            => Point(Clock(role), state.Marked(role) ? state.Axe ? 19 : 8 : state.Axe ? 4 : 1);

        private int KnockbackOctant(PartyRole role)
        {
            var groupOne = state.FirstIcicle == 0 ? 0 : state.FirstIcicle + 4;
            return (groupOne + (GroupOne(role) ? 0 : 4)) % 8;
        }

        private Vector3? KnockbackSpot(PartyRole role) => Point(NeedleSafeEdgeOctant(role), 3);

        private Vector3? NeedleSafeEdgeSpot(PartyRole role) => Point(NeedleSafeEdgeOctant(role), EdgeRadius);

        private float NeedleSafeEdgeOctant(PartyRole role)
        {
            var holyOctant = KnockbackOctant(role) + RimWalk(role).Start;
            var stars = Enum.GetValues<PartyRole>().Where(state.Marked).Select(r => StoneSpot(r)!.Value).ToList();
            return Enumerable.Range(-50, 101)
                .Select(step => holyOctant + step / 50f * EdgeSearchOctants)
                .OrderByDescending(octant => NeedleClearance(Point(octant, EdgeRadius), stars))
                .ThenBy(octant => MathF.Abs(octant - holyOctant))
                .First();
        }

        private static float NeedleClearance(Vector3 spot, List<Vector3> stars)
        {
            var clearance = float.PositiveInfinity;
            foreach (var star in stars)
            {
                var offset = spot - star;
                clearance = MathF.Min(clearance, offset.Length() - NeedleCircleRadius);
                for (var line = 0; line < 4; line++)
                {
                    var along = Point(line, 1);
                    var across = MathF.Abs(offset.X * along.Z - offset.Z * along.X);
                    clearance = MathF.Min(clearance, across - NeedleLineHalfWidth);
                }
            }
            return clearance;
        }

        private RimSteps RimWalk(PartyRole role)
            => rim.WalkByOctantsClockwiseToShiva(((state.MirrorOctant - KnockbackOctant(role)) % 8 + 8) % 8);

        private Vector3 HolySpot(PartyRole role, int step)
            => Point(KnockbackOctant(role) + RimWalk(role).Start + RimWalk(role).PerPuddle * step, HolyRimRadius);

        private Vector3? IceSpot(PartyRole role)
            => rim.PreIceSpotAtOctant(KnockbackOctant(role) + RimWalk(role).Start + RimWalk(role).ToPreIce);

        private void RememberHolyPuddles(int wave)
        {
            foreach (var healer in new[] { PartyRole.RegenHealer, PartyRole.ShieldHealer })
                if (world.Party.Get(healer) is { } member && member.IsAlive()) puddles.Add((wave, member.Position));
        }

        private IEnumerable<Vector3> PuddlesLiveAt(float time)
            => puddles.Where(p => PuddleFadesAt(p.Wave) > time).Select(p => p.Position);

        private IEnumerable<SimCharacter> Bots()
            => world.Party.ActiveMembers().Where(world.Party.IsBotDriven).ToList();

        private void FaceAwayFromGaze()
        {
            foreach (var bot in Bots())
            {
                bot.StopMoving();
                bot.Face(2 * bot.Position - state.GazePosition);
            }
        }

        private void SlideInFrontWhenBesideTheMirror()
        {
            var now = world.Events.Elapsed;
            var slideBackAt = state.Stillness ? FirstTwinSlideAt : SecondTwinSlideAt;
            foreach (var bot in Bots())
            {
                if (!IsBesideTheMirrorButNotBehind(bot.Position)
                    || SlideDestination(bot.Position, behind: false, now, rim.SlidesBackOnceTheEarlyPuddlesFade ? slideBackAt : now) is not { } destination) continue;
                bot.IceSlideTo(destination, SlideSeconds);
            }
        }

        private bool IsBesideTheMirrorButNotBehind(Vector3 position)
            => Vector3.Dot(position, state.MirrorPosition) > 0 && !BehindMirror(position);

        private void SlideAcrossTheMirror(bool behind)
        {
            foreach (var bot in Bots())
            {
                if (BehindMirror(bot.Position) == behind
                    || SlideDestination(bot.Position, behind, world.Events.Elapsed) is not { } destination) continue;
                bot.IceSlideTo(destination, SlideSeconds);
            }
        }

        private bool BehindMirror(Vector3 position)
        {
            var offset = position - state.MirrorPosition;
            return offset.LengthSquared() > 0.001f
                && Vector3.Dot(Vector3.Normalize(offset), Vector3.Normalize(state.MirrorPosition)) > MathF.Sqrt(0.5f);
        }

        private Vector3? SlideDestination(Vector3 from, bool behind, float puddlesAt, float? slideBackPuddlesAt = null)
        {
            Vector3? best = null;
            var bestMargin = float.NegativeInfinity;
            var live = PuddlesLiveAt(puddlesAt).ToList();
            for (var degree = 0; degree < 720; degree++)
            {
                var end = from + Point(degree / 90f, SlideDistance);
                if (end.Length() > 19 || BehindMirror(end) != behind) continue;
                var clearance = live.Select(p => DistanceToSegment(p, from, end) - PuddleRadius).DefaultIfEmpty(20).Min();
                if (clearance < 0.35f) continue;
                var relative = end - state.MirrorPosition;
                var backDot = Vector3.Dot(Vector3.Normalize(relative), Vector3.Normalize(state.MirrorPosition));
                var coneMargin = (behind ? backDot - MathF.Sqrt(0.5f) : MathF.Sqrt(0.5f) - backDot) * relative.Length();
                var margin = MathF.Min(MathF.Min(20 - end.Length(), clearance), coneMargin);
                if (margin > bestMargin && (slideBackPuddlesAt is not { } later || SlideDestination(end, true, later) != null))
                {
                    bestMargin = margin;
                    best = end;
                }
            }
            return best;
        }

        private static float DistanceToSegment(Vector3 point, Vector3 from, Vector3 to)
        {
            var line = to - from;
            var t = line.LengthSquared() > 0 ? Math.Clamp(Vector3.Dot(point - from, line) / line.LengthSquared(), 0, 1) : 0;
            return Vector3.Distance(point, from + t * line);
        }

        private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

        public readonly record struct RimSteps(float Start, float PerPuddle, float ToPreIce);

        public sealed record Layout(
            string Name,
            string Group,
            Func<int, RimSteps> WalkByOctantsClockwiseToShiva,
            Func<float, Vector3> PreIceSpotAtOctant,
            bool SlidesBackOnceTheEarlyPuddlesFade)
        {
            public int[] Clocks { get; init; } = [0, 2, 6, 4, 5, 3, 7, 1];

            private const float WidestOctantsBetweenPuddles = 0.625f;
            private const float HolyRimRadius = 18f;
            private const float PreIceRadius = 17f;

            public static Layout PartnerSwap { get; } = new("NA · Partner Swap", "NA", AwayFromShiva,
                octant => Point(octant, HolyRimRadius) * (PreIceRadius / HolyRimRadius), SlidesBackOnceTheEarlyPuddlesFade: false);

            public static Layout Lpdu { get; } = new("EU · LPDU", "EU", ClockwiseUnlessShivaIsNext,
                octant => Point(octant, PreIceRadius), SlidesBackOnceTheEarlyPuddlesFade: true);

            public static Layout ClockPartnerSwap { get; } = Lpdu with { Name = "KR · 09STOP", Group = "KR", Clocks = [0, 4, 6, 2, 5, 3, 7, 1] };

            private static RimSteps AwayFromShiva(int octantsClockwiseToShiva) => octantsClockwiseToShiva switch
            {
                0 or 4 => new(1f / 3, 0.5f, 2.5f),
                1 or 2 or 3 => new(0, -0.5f, -2),
                _ => new(0, 0.5f, 2),
            };

            private static RimSteps ClockwiseUnlessShivaIsNext(int octantsClockwiseToShiva)
            {
                var whole = octantsClockwiseToShiva switch
                {
                    1 => -2,
                    2 or 5 or 6 => 2,
                    _ => 3,
                };
                return new(0, Math.Sign(whole) * MathF.Min(MathF.Abs(whole) / (float)HolyWaves, WidestOctantsBetweenPuddles), whole);
            }
        }
    }

    internal sealed class DiamondDustJp
    {
        private static readonly int[] SpreadClocks = [0, 4, 6, 2, 5, 3, 7, 1];
        private const float HolyRimRadius = 18f;
        private const float PreIceRadius = 17f;
        private const float FirstTwinSlideAt = 69.03f;
        private const float SecondTwinSlideAt = 71.38f;
        private const float SlideDistance = 32f;
        private const float SlideSeconds = 1f;
        private const float PuddleRadius = 6f;
        private const float NeedleCircleRadius = 5f;
        private const float NeedleLineHalfWidth = 2.5f;
        private const float EdgeRadius = 19f;
        private const float EdgeSearchOctants = 25f / 45f;
        private const float StartingSpreadAt = 24.48f;
        private const float PhaseOneSpreadRadius = 8f;

        private DiamondDustRolls state = null!;
        private SimWorld world = null!;
        private readonly List<(int Wave, Vector3 Position)> puddles = [];

        public void Run(DiamondDustRolls stateParam, SimWorld worldParam)
        {
            state = stateParam;
            world = worldParam;
            puddles.Clear();
            var ai = new AiManager(world);
            ai.Move(StartingSpreadAt, () => ByRole(PhaseOneSpread));
            ai.Move(39.28f, () => ByRole(KickSpot), arrivalTime: 44.58f);
            ai.Move(44.68f, () => ByRole(StoneSpot), arrivalTime: 47.28f);
            ai.Move(47.33f, () => ByRole(KnockbackSpot), jitter: 0f, arrivalTime: 51.38f);
            ai.Move(53.03f, () => ByRole(NeedleSafeEdgeSpot), jitter: 0f, arrivalTime: 54.03f);
            ai.Move(54.08f, () => ByRole(role => HolyDropSpot(role, 0)), arrivalTime: 55.38f);
            for (var wave = 0; wave < HolyWaves; wave++)
            {
                var w = wave;
                world.Events.Add(HolyAt(w) - FruPuddles.SnapshotBeforeHit, () => RememberHolyPuddles(w));
                ai.Move(HolyAt(w), () => ByRole(role => HolyDropSpot(role, w + 1)), arrivalTime: HolyAt(w + 1));
            }
            ai.Move(HolyAt(HolyWaves), () => ByRole(PreIceSpot), arrivalTime: 63.88f);
            world.Events.Add(63.88f, FaceAwayFromGaze);
            world.Events.Add(IceStart + 0.2f, SlideInFrontWhenBesideTheMirror);
            world.Events.Add(FirstTwinSlideAt, () => SlideAcrossTheMirror(behind: state.Stillness));
            world.Events.Add(SecondTwinSlideAt, () => SlideAcrossTheMirror(behind: !state.Stillness));
            world.Events.Add(IceEnd, puddles.Clear);
        }

        private static Vector3? PhaseOneSpread(PartyRole role) => Point(SpreadClocks[(int)role], PhaseOneSpreadRadius);

        private bool StonesWouldLandOnTheFirstCircles => (state.FirstIcicle + (state.SupportsMarked ? 1 : 0)) % 2 == 1;

        private int SpreadClock(PartyRole role)
            => (SpreadClocks[(int)role] + (StonesWouldLandOnTheFirstCircles ? 1 : 0)) % 8;

        private Vector3? KickSpot(PartyRole role)
            => Point(SpreadClock(role), (state.Axe ? 16 : 0) + (state.Marked(role) ? 3 : 1));

        private Vector3? StoneSpot(PartyRole role)
            => Point(SpreadClock(role), state.Marked(role) ? state.Axe ? 19 : 8 : state.Axe ? 4 : 1);

        private static bool KnocksBackIntoTheWestToNortheastHalf(PartyRole role)
            => role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

        private int FirstCircleBetweenWestAndNortheast => state.FirstIcicle <= 1 ? state.FirstIcicle : state.FirstIcicle + 4;

        private int KnockbackOctant(PartyRole role)
            => (FirstCircleBetweenWestAndNortheast + (KnocksBackIntoTheWestToNortheastHalf(role) ? 0 : 4)) % 8;

        private Vector3? KnockbackSpot(PartyRole role) => Point(NeedleSafeEdgeOctant(role), 3);

        private Vector3? NeedleSafeEdgeSpot(PartyRole role) => Point(NeedleSafeEdgeOctant(role), EdgeRadius);

        private float NeedleSafeEdgeOctant(PartyRole role)
        {
            var preferred = KnockbackOctant(role);
            var stars = Enum.GetValues<PartyRole>().Where(state.Marked).Select(r => StoneSpot(r)!.Value).ToList();
            return Enumerable.Range(-50, 101)
                .Select(step => preferred + step / 50f * EdgeSearchOctants)
                .OrderByDescending(octant => NeedleClearance(Point(octant, EdgeRadius), stars))
                .ThenBy(octant => MathF.Abs(octant - preferred))
                .First();
        }

        private static float NeedleClearance(Vector3 spot, List<Vector3> stars)
        {
            var clearance = float.PositiveInfinity;
            foreach (var star in stars)
            {
                var offset = spot - star;
                clearance = MathF.Min(clearance, offset.Length() - NeedleCircleRadius);
                for (var line = 0; line < 4; line++)
                {
                    var along = Point(line, 1);
                    var across = MathF.Abs(offset.X * along.Z - offset.Z * along.X);
                    clearance = MathF.Min(clearance, across - NeedleLineHalfWidth);
                }
            }
            return clearance;
        }

        private int OctantsAroundTheRimForHoly(PartyRole role)
            => (((state.MirrorOctant - KnockbackOctant(role)) % 8 + 8) % 8) switch
            {
                1 => -2,
                2 or 5 or 6 => 2,
                _ => 3,
            };

        private Vector3 HolyDropSpot(PartyRole role, int step)
            => Point(KnockbackOctant(role) + OctantsAroundTheRimForHoly(role) * step / (float)HolyWaves, HolyRimRadius);

        private Vector3? PreIceSpot(PartyRole role)
            => Point(KnockbackOctant(role) + OctantsAroundTheRimForHoly(role), PreIceRadius);

        private void RememberHolyPuddles(int wave)
        {
            foreach (var healer in new[] { PartyRole.RegenHealer, PartyRole.ShieldHealer })
                if (world.Party.Get(healer) is { } member && member.IsAlive()) puddles.Add((wave, member.Position));
        }

        private IEnumerable<Vector3> PuddlesLiveAt(float time)
            => puddles.Where(p => PuddleFadesAt(p.Wave) > time).Select(p => p.Position);

        private IEnumerable<SimCharacter> Bots()
            => world.Party.ActiveMembers().Where(world.Party.IsBotDriven).ToList();

        private void FaceAwayFromGaze()
        {
            foreach (var bot in Bots())
            {
                bot.StopMoving();
                bot.Face(2 * bot.Position - state.GazePosition);
            }
        }

        private void SlideInFrontWhenBesideTheMirror()
        {
            var now = world.Events.Elapsed;
            var slideBackAt = state.Stillness ? FirstTwinSlideAt : SecondTwinSlideAt;
            foreach (var bot in Bots())
            {
                if (!IsBesideTheMirrorButNotBehind(bot.Position)
                    || SlideDestination(bot.Position, behind: false, now, slideBackAt) is not { } destination) continue;
                bot.IceSlideTo(destination, SlideSeconds);
            }
        }

        private bool IsBesideTheMirrorButNotBehind(Vector3 position)
            => Vector3.Dot(position, state.MirrorPosition) > 0 && !BehindMirror(position);

        private void SlideAcrossTheMirror(bool behind)
        {
            foreach (var bot in Bots())
            {
                if (BehindMirror(bot.Position) == behind
                    || SlideDestination(bot.Position, behind, world.Events.Elapsed) is not { } destination) continue;
                bot.IceSlideTo(destination, SlideSeconds);
            }
        }

        private bool BehindMirror(Vector3 position)
        {
            var offset = position - state.MirrorPosition;
            return offset.LengthSquared() > 0.001f
                && Vector3.Dot(Vector3.Normalize(offset), Vector3.Normalize(state.MirrorPosition)) > MathF.Sqrt(0.5f);
        }

        private Vector3? SlideDestination(Vector3 from, bool behind, float puddlesAt, float? slideBackAt = null)
        {
            Vector3? best = null;
            var bestMargin = float.NegativeInfinity;
            var live = PuddlesLiveAt(puddlesAt).ToList();
            for (var degree = 0; degree < 720; degree++)
            {
                var end = from + Point(degree / 90f, SlideDistance);
                if (end.Length() > 19 || BehindMirror(end) != behind) continue;
                var clearance = live.Select(p => DistanceToSegment(p, from, end) - PuddleRadius).DefaultIfEmpty(20).Min();
                if (clearance < 0.35f) continue;
                var relative = end - state.MirrorPosition;
                var backDot = Vector3.Dot(Vector3.Normalize(relative), Vector3.Normalize(state.MirrorPosition));
                var coneMargin = (behind ? backDot - MathF.Sqrt(0.5f) : MathF.Sqrt(0.5f) - backDot) * relative.Length();
                var margin = MathF.Min(MathF.Min(20 - end.Length(), clearance), coneMargin);
                if (margin > bestMargin && (slideBackAt is not { } next || SlideDestination(end, true, next) != null))
                {
                    bestMargin = margin;
                    best = end;
                }
            }
            return best;
        }

        private static float DistanceToSegment(Vector3 point, Vector3 from, Vector3 to)
        {
            var line = to - from;
            var t = line.LengthSquared() > 0 ? Math.Clamp(Vector3.Dot(point - from, line) / line.LengthSquared(), 0, 1) : 0;
            return Vector3.Distance(point, from + t * line);
        }

        private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
    }

    internal sealed class MirrorMirror(MirrorMirror.Layout layout)
    {
        private const float BaitDistance = 2.2f;
        private static readonly Vector3 RayStackSpot = new(0, 0, -4);

        private MirrorMirrorRolls state = null!;
        private SimWorld world = null!;

        public void Run(MirrorMirrorRolls stateParam, SimWorld worldParam, bool straightFromDiamondDust)
        {
            state = stateParam;
            world = worldParam;
            var ai = new AiManager(world);
            ai.Move(79.17f, () => ByRole(_ => RayStack()), arrivalTime: 82.17f);
            ai.Move(81.77f, () => ByRole(_ => RayStack()), arrivalTime: 83.07f);
            ai.Move(95.17f, () => ByRole(KickBait), jitter: 0f, arrivalTime: 100.67f);
            ai.Move(108.07f, () => ByRole(RedMirrorBait), jitter: 0f, arrivalTime: 112.17f);
            ai.Move(118.47f, () => ByRole(BanishSpot), arrivalTime: 122.37f);
            if (straightFromDiamondDust) ai.Move(IceEnd + 0.3f, () => ByRole(_ => RayStack()));
        }

        private static bool BaitsWithBoss(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

        private Vector3 RayStack()
            => world.Party.Get(state.RayTarget) is { } target && !world.Party.IsBotDriven(target) ? target.Position : RayStackSpot;

        private Vector3? KickBait(PartyRole role) => BaitsWithBoss(role)
            ? Around(state.BossSpot, Vector3.Normalize(state.BossSpot), layout.BossKickBaitDegrees(role))
            : Around(state.Blue, -Vector3.Normalize(state.Blue), layout.BlueMirrorKickBaitDegrees(role));

        private int RangedRed()
        {
            var reds = state.RedOctants;
            return reds.OrderBy(r => OctantGap(r, state.BlueOctant)).ThenBy(r => (r - state.BlueOctant + 8) % 8).First();
        }

        private int MeleeRed() => state.RedOctants.First(r => r != RangedRed());

        private static int OctantGap(int a, int b) => Math.Min((a - b + 8) % 8, (b - a + 8) % 8);

        private Vector3? RedMirrorBait(PartyRole role)
        {
            var mine = BaitsWithBoss(role) ? MeleeRed() : RangedRed();
            var other = BaitsWithBoss(role) ? RangedRed() : MeleeRed();
            var red = Point(mine, MirrorRadius);
            var inward = -Vector3.Normalize(red);
            var towardsTheOtherRed = Vector3.Dot(Point(other, MirrorRadius) - red, Right(inward)) > 0 ? 1 : -1;
            return Around(red, inward, layout.RedMirrorBaitDegrees(role, towardsTheOtherRed));
        }

        private static Vector3 Right(Vector3 facing) => new(-facing.Z, 0, facing.X);

        private static Vector3 Around(Vector3 source, Vector3 facing, float degrees)
        {
            var a = degrees * MathF.PI / 180f;
            return source + BaitDistance * (MathF.Cos(a) * facing + MathF.Sin(a) * Right(facing));
        }

        private Vector3? BanishSpot(PartyRole role)
            => layout.BanishSpot(role, state.Pairs, Point(MeleeRed(), 1), Point(RangedRed(), 1));

        private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

        public delegate Vector3 SpotForBanish(PartyRole role, bool pairs, Vector3 meleeRed, Vector3 rangedRed);

        public sealed record Layout(
            string Name,
            string Group,
            Func<PartyRole, float> BlueMirrorKickBaitDegrees,
            Func<PartyRole, int, float> RedMirrorBaitDegrees,
            SpotForBanish BanishSpot)
        {
            public Func<PartyRole, float> BossKickBaitDegrees { get; init; } = role => role switch
            {
                PartyRole.MainTank => -35,
                PartyRole.OffTank => 35,
                PartyRole.MeleeDpsA => -100,
                _ => 100,
            };

            public static Layout LesBin { get; } = new("NA · LesBin", "NA",
                role => role switch
                {
                    PartyRole.RegenHealer => 78,
                    PartyRole.ShieldHealer => -78,
                    PartyRole.PhysRangedDps => 45,
                    _ => -45,
                },
                MiddlePairShiftedAwayFromTheOtherRed,
                GroupsKeepTheirSideBetweenTheReds);

            public static Layout Lpdu { get; } = new("EU · LPDU", "EU",
                role => role switch
                {
                    PartyRole.PhysRangedDps => -78,
                    PartyRole.RegenHealer => -45,
                    PartyRole.ShieldHealer => 45,
                    _ => 78,
                },
                (role, towardsTheOtherRed) => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB
                    ? MeleeFanTowardsTheRanged(role, towardsTheOtherRed)
                    : RangedFanAwayFromTheMelee(role, meleeOnGroupTwoSide: towardsTheOtherRed > 0),
                (role, pairs, meleeRed, rangedRed) => pairs ? PairBetweenTheReds(role, meleeRed, rangedRed) : SpreadBetweenTheReds(role, meleeRed, rangedRed));

            public static Layout TanksOnTheOutside { get; } = new("KR · 09STOP", "KR",
                Lpdu.BlueMirrorKickBaitDegrees,
                TanksAndRangedOutsideWithOneMovingOffTheOtherRed,
                (role, pairs, meleeRed, rangedRed) => pairs ? OnePairOfEachGroupStepsIn(role, meleeRed, rangedRed) : SpreadFromTheReds(role, meleeRed, rangedRed))
            {
                BossKickBaitDegrees = role => role switch
                {
                    PartyRole.MainTank => -95,
                    PartyRole.OffTank => 95,
                    PartyRole.MeleeDpsA => -30,
                    _ => 30,
                },
            };

            private static float TanksAndRangedOutsideWithOneMovingOffTheOtherRed(PartyRole role, int towardsTheOtherRed) => role switch
            {
                PartyRole.MainTank or PartyRole.PhysRangedDps => -85,
                PartyRole.OffTank or PartyRole.CasterDps => 85,
                PartyRole.MeleeDpsB or PartyRole.RegenHealer => 0,
                _ => -towardsTheOtherRed * 45,
            };

            private static Vector3 OnePairOfEachGroupStepsIn(PartyRole role, Vector3 meleeRed, Vector3 rangedRed) => BetweenTheReds(role switch
            {
                PartyRole.MainTank or PartyRole.MeleeDpsA => (12f, 13.4f),
                PartyRole.OffTank or PartyRole.MeleeDpsB => (4.2f, 9.9f),
                PartyRole.RegenHealer or PartyRole.PhysRangedDps => (3.2f, -2.5f),
                _ => (11.3f, -14.1f),
            }, meleeRed, rangedRed);

            private static Vector3 SpreadFromTheReds(PartyRole role, Vector3 meleeRed, Vector3 rangedRed) => BetweenTheReds(role switch
            {
                PartyRole.MainTank => (11.6f, 14.4f),
                PartyRole.OffTank => (8.5f, 4.2f),
                PartyRole.MeleeDpsA => (14.8f, 7.8f),
                PartyRole.MeleeDpsB => (3.5f, 10.6f),
                PartyRole.RegenHealer => (2.8f, -2.8f),
                PartyRole.ShieldHealer => (1.6f, -12f),
                PartyRole.PhysRangedDps => (17.7f, -4.9f),
                _ => (11.7f, -14.5f),
            }, meleeRed, rangedRed);

            private static Vector3 BetweenTheReds((float Outward, float TowardsMelee) spot, Vector3 meleeRed, Vector3 rangedRed)
                => spot.Outward * Vector3.Normalize(meleeRed + rangedRed) + spot.TowardsMelee * Vector3.Normalize(meleeRed - rangedRed);

            private static float MiddlePairShiftedAwayFromTheOtherRed(PartyRole role, int towardsTheOtherRed)
            {
                var leftToRightFacingOut = role switch
                {
                    PartyRole.MainTank or PartyRole.RegenHealer => 0,
                    PartyRole.MeleeDpsA or PartyRole.PhysRangedDps => 1,
                    PartyRole.MeleeDpsB or PartyRole.CasterDps => 2,
                    _ => 3,
                };
                float[] degrees = towardsTheOtherRed > 0 ? [75, 0, -40, -75] : [75, 40, 0, -75];
                return degrees[leftToRightFacingOut];
            }

            private static Vector3 GroupsKeepTheirSideBetweenTheReds(PartyRole role, bool pairs, Vector3 meleeRed, Vector3 rangedRed)
            {
                var nextToTheOtherGroup = SeatNextToTheOtherGroup(role, meleeRed, rangedRed);
                var (outward, towardsOwnRed) = (pairs, nextToTheOtherGroup, TakesTheOuterSpread(role)) switch
                {
                    (true, true, _) => (13f, 5.5f),
                    (true, false, _) => (6.5f, 12f),
                    (false, true, true) => (15.5f, 9.4f),
                    (false, true, false) => (9f, 3.9f),
                    (false, false, true) => (9.5f, 15.7f),
                    (false, false, false) => (3f, 9.8f),
                };
                var towardsMelee = BaitsWithBoss(role) ? towardsOwnRed : -towardsOwnRed;
                return outward * Vector3.Normalize(meleeRed + rangedRed) + towardsMelee * Vector3.Normalize(meleeRed - rangedRed);
            }

            private static bool TakesTheOuterSpread(PartyRole role)
                => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.PhysRangedDps or PartyRole.CasterDps;

            private static bool SeatNextToTheOtherGroup(PartyRole role, Vector3 meleeRed, Vector3 rangedRed)
            {
                var groupOne = role is PartyRole.MainTank or PartyRole.MeleeDpsA or PartyRole.RegenHealer or PartyRole.PhysRangedDps;
                var (own, other) = BaitsWithBoss(role) ? (meleeRed, rangedRed) : (rangedRed, meleeRed);
                var otherIsOnTheLeftFacingOut = Vector3.Dot(other, Right(own)) < 0;
                return groupOne == otherIsOnTheLeftFacingOut;
            }

            private static float MeleeFanTowardsTheRanged(PartyRole role, int towardsRanged) => role switch
            {
                PartyRole.MainTank => towardsRanged * 80,
                PartyRole.MeleeDpsA => 0,
                PartyRole.MeleeDpsB => -towardsRanged * 45,
                _ => -towardsRanged * 85,
            };

            private static float RangedFanAwayFromTheMelee(PartyRole role, bool meleeOnGroupTwoSide) => role switch
            {
                PartyRole.PhysRangedDps => -85,
                PartyRole.CasterDps => 85,
                PartyRole.RegenHealer => meleeOnGroupTwoSide ? -50 : 0,
                _ => meleeOnGroupTwoSide ? 0 : 50,
            };

            private static Vector3 SpreadBetweenTheReds(PartyRole role, Vector3 meleeRed, Vector3 rangedRed)
            {
                var (outward, towardsMelee) = role switch
                {
                    PartyRole.OffTank => (7.7f, 15.8f),
                    PartyRole.MainTank => (12.7f, 9.1f),
                    PartyRole.MeleeDpsB => (2f, 11.6f),
                    PartyRole.MeleeDpsA => (6.3f, 5.1f),
                    PartyRole.ShieldHealer => (4f, -2.7f),
                    PartyRole.CasterDps => (16.1f, -4.6f),
                    PartyRole.RegenHealer => (0.8f, -11f),
                    _ => (7.2f, -17.8f),
                };
                return outward * Vector3.Normalize(meleeRed + rangedRed) + towardsMelee * Vector3.Normalize(meleeRed - rangedRed);
            }

            private static Vector3 PairBetweenTheReds(PartyRole role, Vector3 meleeRed, Vector3 rangedRed)
            {
                var (outward, towardsMelee) = role switch
                {
                    PartyRole.OffTank or PartyRole.MeleeDpsA => (4.8f, 13.7f),
                    PartyRole.MainTank or PartyRole.MeleeDpsB => (9.1f, 6.3f),
                    PartyRole.ShieldHealer or PartyRole.CasterDps => (14.8f, -2.8f),
                    _ => (1.9f, -6.6f),
                };
                return outward * Vector3.Normalize(meleeRed + rangedRed) + towardsMelee * Vector3.Normalize(meleeRed - rangedRed);
            }
        }
    }

    internal sealed class LightRampant(LightRampant.Layout layout)
    {
        private const float S = 1f / 2.358f;
        private const float TowerOuterHalfRadius = 18.5f;
        private const float BoxedAt = 135.84f;
        private const float InTowersAt = 140.34f;

        private LightRampantRolls state = null!;
        private SimWorld world = null!;

        public void Run(LightRampantRolls stateParam, SimWorld worldParam)
        {
            state = stateParam;
            world = worldParam;
            var ai = new AiManager(world);
            ai.Move(CastAt - 1f, () => ByRole(role => state.PreFormation ? layout.EarlyFormation(role) : layout.Preposition(role)));
            if (layout.BoxesUpBeforeTowers) BoxUpThenStandInTheOuterHalfOfTowers(ai);
            else LineUpThenTakeTowers(ai);
            for (var wave = 0; wave < HammerWaves - 1; wave++)
            {
                var dropped = wave + 1;
                ai.Move(HammerSnapshotAt(wave) + 0.05f, () => ByRole(role => state.BaitsHammer(role) ? HammerSpot(role, dropped) : null), jitter: 0f,
                    arrivalTime: HammerSnapshotAt(wave + 1));
            }
            ai.Move(HammerSnapshotAt(HammerWaves - 1) + 0.05f, () => ByRole(role => state.BaitsHammer(role) ? LightPartyStack(role) : null),
                arrivalTime: PowerfulLightAt);
            if (layout.BoxesUpBeforeTowers) ai.Move(144.1f, () => ByRole(role => state.BaitsHammer(role) ? null : LightPartyStack(role)), arrivalTime: 148.14f);
            else GatherNorthAndSouthThenStack(ai);
            ai.Move(PowerfulLightAt + 0.05f, () => ByRole(role => OrbSafeSpot(role, first: true)), jitter: 0f, arrivalTime: 151.94f);
            ai.Move(152.04f, () => ByRole(role => OrbSafeSpot(role, first: false)), jitter: 0f, arrivalTime: 154.94f);
            ai.Move(154.99f, () => ByRole(role => Stacks(role) == 2 ? Vector3.Zero : MiddleWait(role)), arrivalTime: 158.64f);
            ai.Move(158.69f, () => ByRole(BanishSpot), arrivalTime: 161.94f);
            ai.Move(161.99f, () => ByRole(ClockSpot), arrivalTime: 170.74f);
        }

        private void LineUpThenTakeTowers(AiManager ai)
        {
            ai.Move(134.59f, () => ByRole(role => state.BaitsHammer(role) ? HammerSpot(role, 0) : null), arrivalTime: HammerSnapshotAt(0));
            ai.Move(135.59f, () => ByRole(role => state.BaitsHammer(role) ? null : Lineup(role)), arrivalTime: 137.14f);
            ai.Move(137.14f, () => ByRole(role => state.BaitsHammer(role) ? null : Tower(state.Index(role))), jitter: 0f, arrivalTime: CursesAt);
        }

        private void BoxUpThenStandInTheOuterHalfOfTowers(AiManager ai)
        {
            ai.Move(134.59f, () => ByRole(role => state.BaitsHammer(role) ? HammerSpot(role, 0) : Box(role)), arrivalTime: BoxedAt);
            ai.Move(BoxedAt + 0.2f, () => ByRole(role => state.BaitsHammer(role) ? null : OuterHalfOfTower(role)), jitter: 0f, arrivalTime: InTowersAt);
        }

        private void GatherNorthAndSouthThenStack(AiManager ai)
        {
            ai.Move(144.1f, () => ByRole(role => state.BaitsHammer(role) ? null : GroupSpot(role)), arrivalTime: 148.14f);
            ai.Move(148.14f, () => ByRole(role => state.BaitsHammer(role) ? null : LightPartyStack(role)), arrivalTime: PowerfulLightAt);
        }

        private static float HammerSnapshotAt(int wave) => HammerAt(wave) - FruPuddles.SnapshotBeforeHit;

        private int Stacks(PartyRole role) => world.Party.Get(role)?.FindStatus(StatusId.Lightsteeped)?.Stacks ?? 0;

        private static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

        private Vector3? Lineup(PartyRole role) => state.Index(role) switch
        {
            0 => FromSim(7, 13.7f),
            1 => FromSim(16.1f, 0),
            2 => FromSim(7, -13.7f),
            3 => FromSim(-7, -13.7f),
            4 => FromSim(-16.1f, 0),
            _ => FromSim(-7, 13.7f),
        };

        private Vector3? Box(PartyRole role) => state.Index(role) switch
        {
            0 => new Vector3(4.4f, 0, -4.4f),
            1 => new Vector3(0, 0, -4.4f),
            2 => new Vector3(-4.4f, 0, -4.4f),
            3 => new Vector3(-4.4f, 0, 4.4f),
            4 => new Vector3(0, 0, 4.4f),
            _ => new Vector3(4.4f, 0, 4.4f),
        };

        private Vector3? OuterHalfOfTower(PartyRole role) => Vector3.Normalize(Tower(state.Index(role))) * TowerOuterHalfRadius;

        private Vector3? HammerSpot(PartyRole role, int dropped) => layout.HammerSpot(state, role, dropped);

        private Vector3? GroupSpot(PartyRole role) => FromSim(state.NorthGroup(role) ? 45 : -45, 0);

        private bool InTheNorthParty(PartyRole role)
            => state.BaitsHammer(role) ? layout.HammerBaiterJoinsTheNorthParty(state, role) : state.NorthGroup(role);

        private Vector3? LightPartyStack(PartyRole role) => FromSim(43, 10.8f) * (InTheNorthParty(role) ? 1 : -1);

        private Vector3? OrbSafeSpot(PartyRole role, bool first)
        {
            var wideNorth = first == state.NorthOrbsFirst;
            return InTheNorthParty(role)
                ? FromSim(wideNorth ? 36.2f : 42, wideNorth ? 26.6f : 16.7f)
                : FromSim(wideNorth ? -42 : -36.2f, wideNorth ? -16.7f : -26.6f);
        }

        private Vector3 MiddleWait(PartyRole role) => InTheNorthParty(role)
            ? state.NorthOrbsFirst ? FromSim(16.1f, 0) : FromSim(7, 12)
            : state.NorthOrbsFirst ? FromSim(-7, -12) : FromSim(-16.1f, 0);

        private Vector3? BanishSpot(PartyRole role) => state.Pairs && (int)role < 4
            ? ClockSpot(role switch
            {
                PartyRole.MainTank => PartyRole.PhysRangedDps,
                PartyRole.OffTank => PartyRole.CasterDps,
                PartyRole.RegenHealer => PartyRole.MeleeDpsA,
                _ => PartyRole.MeleeDpsB,
            })
            : ClockSpot(role);

        private static Vector3? ClockSpot(PartyRole role) => role switch
        {
            PartyRole.MainTank => FromSim(18, 0),
            PartyRole.OffTank => FromSim(0, 18),
            PartyRole.RegenHealer => FromSim(0, -18),
            PartyRole.ShieldHealer => FromSim(-18, 0),
            PartyRole.MeleeDpsA => FromSim(-12, -12),
            PartyRole.MeleeDpsB => FromSim(-12, 12),
            PartyRole.PhysRangedDps => FromSim(12, -12),
            _ => FromSim(12, 12),
        };

        private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

        public sealed record Layout(
            string Name,
            string Group,
            Func<PartyRole, Vector3> Preposition,
            Func<PartyRole, Vector3> EarlyFormation,
            bool BoxesUpBeforeTowers,
            Func<LightRampantRolls, PartyRole, int, Vector3> HammerSpot,
            Func<LightRampantRolls, PartyRole, bool> HammerBaiterJoinsTheNorthParty)
        {
            private const float S = 1f / 2.358f;
            private const float CongaRadius = 8f;
            private const float DegreesBetweenPuddles = 36f;
            private static readonly float[] PuddleRadii = [8f, 9f, 11f, 13f, 15f];

            public static Layout Conga { get; } = new("NA · Conga", "NA",
                CongaRing,
                CongaRing,
                BoxesUpBeforeTowers: false,
                WestThenNorthMirroredForTheSecondBaiter,
                (state, role) => state.NorthGroup(role));

            public static Layout Lpdu { get; } = new("EU · LPDU", "EU",
                role => role switch
                {
                    PartyRole.RegenHealer => new Vector3(-6f, 0, -2.8f),
                    PartyRole.ShieldHealer => new Vector3(-2.2f, 0, -5.4f),
                    PartyRole.MainTank => new Vector3(2.2f, 0, -5.4f),
                    PartyRole.OffTank => new Vector3(6f, 0, -2.8f),
                    PartyRole.MeleeDpsB => new Vector3(6f, 0, 2.8f),
                    PartyRole.MeleeDpsA => new Vector3(2.2f, 0, 5.4f),
                    PartyRole.CasterDps => new Vector3(-2.2f, 0, 5.4f),
                    _ => new Vector3(-6f, 0, 2.8f),
                },
                SupportsNorthAndDpsSouthOnAWideArc,
                BoxesUpBeforeTowers: true,
                (state, role, dropped) => Bearing((LpduBaitsStartingNorth(state, role) ? 0 : 180) + DegreesBetweenPuddles * dropped, PuddleRadii[dropped]),
                (state, role) => !LpduBaitsStartingNorth(state, role));

            public static bool LpduBaitsStartingNorth(LightRampantRolls state, PartyRole role)
            {
                var other = state.HammerBaiters.First(r => r != role);
                return role.IsDps() != other.IsDps() ? !role.IsDps() : LeftToRightInOwnLine(role) < LeftToRightInOwnLine(other);
            }

            private static int LeftToRightInOwnLine(PartyRole role) => role switch
            {
                PartyRole.RegenHealer or PartyRole.PhysRangedDps => 0,
                PartyRole.ShieldHealer or PartyRole.CasterDps => 1,
                PartyRole.MainTank or PartyRole.MeleeDpsA => 2,
                _ => 3,
            };

            private static Vector3 Bearing(float degreesClockwiseFromNorth, float radius)
            {
                var a = degreesClockwiseFromNorth * MathF.PI / 180f;
                return new Vector3(MathF.Sin(a), 0, -MathF.Cos(a)) * radius;
            }

            private static Vector3 SupportsNorthAndDpsSouthOnAWideArc(PartyRole role) => role switch
            {
                PartyRole.RegenHealer => new Vector3(-6.4f, 0, -6.4f),
                PartyRole.ShieldHealer => new Vector3(-2.5f, 0, -8.6f),
                PartyRole.MainTank => new Vector3(2.5f, 0, -8.6f),
                PartyRole.OffTank => new Vector3(6.4f, 0, -6.4f),
                PartyRole.MeleeDpsB => new Vector3(6.4f, 0, 6.4f),
                PartyRole.MeleeDpsA => new Vector3(2.5f, 0, 8.6f),
                PartyRole.CasterDps => new Vector3(-2.5f, 0, 8.6f),
                _ => new Vector3(-6.4f, 0, 6.4f),
            };

            private static Vector3 CongaRing(PartyRole role) => OnTheCongaRing(role switch
            {
                PartyRole.RegenHealer => 0,
                PartyRole.ShieldHealer => 1,
                PartyRole.MainTank => 2,
                PartyRole.OffTank => 3,
                PartyRole.MeleeDpsB => 4,
                PartyRole.MeleeDpsA => 5,
                PartyRole.CasterDps => 6,
                _ => 7,
            });

            private static Vector3 OnTheCongaRing(int clockwiseFromWestNorthwest)
            {
                var bearing = (-67.5f + 45f * clockwiseFromWestNorthwest) * MathF.PI / 180f;
                return new Vector3(MathF.Sin(bearing), 0, -MathF.Cos(bearing)) * CongaRadius;
            }

            private static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

            private static Vector3 WestThenNorthMirroredForTheSecondBaiter(LightRampantRolls state, PartyRole role, int dropped)
            {
                var spot = dropped switch
                {
                    0 => FromSim(0, -45),
                    1 => FromSim(0, -30),
                    2 => FromSim(0, -15),
                    3 => FromSim(15, -15),
                    _ => FromSim(30, -15),
                };
                return state.Index(role) == 6 ? spot : -spot;
            }
        }
    }

    internal sealed class LightRampantJp(Func<LightRampantRolls, PartyRole, bool> baitsStartingSouthwest)
    {
        public static IReadOnlyList<PartyRole> ClockwiseRing { get; } =
        [
            PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
            PartyRole.CasterDps, PartyRole.PhysRangedDps, PartyRole.MeleeDpsB, PartyRole.MeleeDpsA,
        ];

        private const float LastPuddleFadedAt = 157.74f;

        private const float S = 1f / 2.358f;
        private const float RingRadius = 8f;
        private const float NortheastOctant = 1f;
        private const float ClockRadius = 8.5f;
        private const float PairRadius = 10.5f;
        private const float TowerEdgeRadius = 18f;

        private static readonly Vector3[] ClockwisePuddlesFromNortheast =
            [new(2.2f, 0, -2.2f), new(7.4f, 0, -7.8f), new(11.4f, 0, -2.6f), new(11.4f, 0, 4.6f), new(7f, 0, 10.6f)];

        private LightRampantRolls state = null!;
        private SimWorld world = null!;

        public void Run(LightRampantRolls stateParam, SimWorld worldParam)
        {
            state = stateParam;
            world = worldParam;
            var ai = new AiManager(world);
            ai.Move(CastAt - 1f, () => ByRole(RingAroundTheBoss));
            ai.Move(134.59f, () => ByRole(role => state.BaitsHammer(role) ? PuddleDrop(role, 0) : null), arrivalTime: HammerSnapshotAt(0));
            ai.Move(135.59f, () => ByRole(role => state.BaitsHammer(role) ? null : TowerAtTheArenaEdge(role)), jitter: 0f);
            for (var wave = 0; wave < HammerWaves - 1; wave++)
            {
                var next = wave + 1;
                ai.Move(HammerSnapshotAt(wave) + 0.05f, () => ByRole(role => state.BaitsHammer(role) ? PuddleDrop(role, next) : null), jitter: 0f,
                    arrivalTime: HammerSnapshotAt(next));
            }
            ai.Move(HammerSnapshotAt(HammerWaves - 1) + 0.05f, () => ByRole(role => state.BaitsHammer(role) ? NorthNortheastOrSouthSouthwest(role) : null),
                arrivalTime: PowerfulLightAt);
            ai.Move(144.1f, () => ByRole(role => state.BaitsHammer(role) ? null : NorthNortheastOrSouthSouthwest(role)), arrivalTime: PowerfulLightAt);
            ai.Move(PowerfulLightAt + 0.05f, () => ByRole(role => OrbSafeSpot(role, first: true)), jitter: 0f, arrivalTime: 151.94f);
            ai.Move(152.04f, () => ByRole(role => OrbSafeSpot(role, first: false)), jitter: 0f, arrivalTime: 154.94f);
            ai.Move(154.99f, () => ByRole(role => Stacks(role) == 2 ? Vector3.Zero : null), arrivalTime: 158.64f);
            ai.Move(LastPuddleFadedAt, () => ByRole(role => Stacks(role) == 2 ? null : BanishSpot(role)), arrivalTime: 161.94f);
            ai.Move(158.69f, () => ByRole(BanishSpot), arrivalTime: 161.94f);
            ai.Move(161.99f, () => ByRole(ClockSpot), arrivalTime: 170.74f);
        }

        public static bool FirstOfTheRingStartsSouthwest(LightRampantRolls state, PartyRole role) => state.Index(role) == 6;

        public static bool FartherFromNortheastStartsSouthwest(LightRampantRolls state, PartyRole role)
            => role == state.HammerBaiters.OrderBy(OctantsToNortheast).ThenBy(OctantsClockwiseToNortheast).Last();

        private static float OctantsToNortheast(PartyRole role) => MathF.Min(OctantsClockwiseToNortheast(role), 8 - OctantsClockwiseToNortheast(role));

        private static float OctantsClockwiseToNortheast(PartyRole role) => (NortheastOctant - RingOctant(role) + 8) % 8;

        private static float HammerSnapshotAt(int wave) => HammerAt(wave) - FruPuddles.SnapshotBeforeHit;

        private int Stacks(PartyRole role) => world.Party.Get(role)?.FindStatus(StatusId.Lightsteeped)?.Stacks ?? 0;

        private static Vector3 AtOctant(float octant, float radius)
            => new(MathF.Sin(octant * MathF.PI / 4) * radius, 0, -MathF.Cos(octant * MathF.PI / 4) * radius);

        private static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

        private static Vector3? RingAroundTheBoss(PartyRole role) => AtOctant(RingOctant(role), RingRadius);

        private static float RingOctant(PartyRole role) => role switch
        {
            PartyRole.MainTank => 0.5f,
            PartyRole.OffTank => 1.5f,
            PartyRole.CasterDps => 2.5f,
            PartyRole.PhysRangedDps => 3.5f,
            PartyRole.MeleeDpsB => 4.5f,
            PartyRole.MeleeDpsA => 5.5f,
            PartyRole.RegenHealer => 6.5f,
            _ => 7.5f,
        };

        private Vector3? TowerAtTheArenaEdge(PartyRole role)
            => Vector3.Normalize(Tower(state.Index(role))) * TowerEdgeRadius;

        private Vector3? PuddleDrop(PartyRole role, int drop)
            => ClockwisePuddlesFromNortheast[drop] * (baitsStartingSouthwest(state, role) ? -1 : 1);

        private bool InTheNorthParty(PartyRole role) => state.BaitsHammer(role) ? baitsStartingSouthwest(state, role) : state.NorthGroup(role);

        private Vector3? NorthNortheastOrSouthSouthwest(PartyRole role) => FromSim(43, 10.8f) * (InTheNorthParty(role) ? 1 : -1);

        private Vector3? OrbSafeSpot(PartyRole role, bool first)
        {
            var wideNorth = first == state.NorthOrbsFirst;
            return InTheNorthParty(role)
                ? FromSim(wideNorth ? 36.2f : 42, wideNorth ? 26.6f : 16.7f)
                : FromSim(wideNorth ? -42 : -36.2f, wideNorth ? -16.7f : -26.6f);
        }

        private Vector3? BanishSpot(PartyRole role) => state.Pairs ? PairSpot(role) : ClockSpot(role);

        private static Vector3? PairSpot(PartyRole role) => AtOctant(role switch
        {
            PartyRole.MainTank or PartyRole.PhysRangedDps => 7,
            PartyRole.ShieldHealer or PartyRole.CasterDps => 1,
            PartyRole.OffTank or PartyRole.MeleeDpsB => 3,
            _ => 5,
        }, PairRadius);

        private static Vector3? ClockSpot(PartyRole role) => AtOctant(role switch
        {
            PartyRole.MainTank => 0,
            PartyRole.CasterDps => 1,
            PartyRole.ShieldHealer => 2,
            PartyRole.MeleeDpsB => 3,
            PartyRole.OffTank => 4,
            PartyRole.MeleeDpsA => 5,
            PartyRole.RegenHealer => 6,
            _ => 7,
        }, ClockRadius);

        private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
            => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
    }
}
