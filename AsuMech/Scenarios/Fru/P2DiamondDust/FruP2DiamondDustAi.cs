using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.P2DiamondDust.FruP2DiamondDustState;

namespace AsuMech.Scenarios.Fru.P2DiamondDust;

public sealed class FruP2DiamondDustAi(FruP2DiamondDustAi.Layout rim) : IScenarioAi<FruP2DiamondDustState>
{
    public string Name => rim.Name;
    public string Group => rim.Group;

    private static readonly int[] Clocks = [0, 2, 6, 4, 5, 3, 7, 1];
    private const float SlideDistance = 32f;
    private const float SlideSeconds = 1f;
    private const float PuddleRadius = 6f;
    private const float NeedleCircleRadius = 5f;
    private const float NeedleLineHalfWidth = 2.5f;
    private const float EdgeRadius = 19f;
    private const float EdgeSearchOctants = 25f / 45f;
    private const float HolyRimRadius = 18f;
    private const float FirstTwinSlideAt = 45.05f;
    private const float SecondTwinSlideAt = 47.4f;

    private FruP2DiamondDustState state = null!;
    private SimWorld world = null!;
    private readonly List<(int Wave, Vector3 Position)> puddles = [];

    public void Run(FruP2DiamondDustState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        puddles.Clear();
        var ai = new AiManager(world);
        ai.Move(15.3f, () => ByRole(KickSpot), arrivalTime: 20.6f);
        ai.Move(20.7f, () => ByRole(StoneSpot), arrivalTime: 23.3f);
        ai.Move(23.35f, () => ByRole(KnockbackSpot), jitter: 0f, arrivalTime: 27.4f);
        ai.Move(29.05f, () => ByRole(NeedleSafeEdgeSpot), jitter: 0f, arrivalTime: 30.05f);
        ai.Move(30.1f, () => ByRole(role => HolySpot(role, 0)), arrivalTime: 31.4f);
        for (var wave = 0; wave < HolyWaves; wave++)
        {
            var w = wave;
            world.Events.Add(HolyAt(w) - FruPuddles.SnapshotBeforeHit, () => RememberHolyPuddles(w));
            ai.Move(HolyAt(w), () => ByRole(role => HolySpot(role, w + 1)), arrivalTime: HolyAt(w + 1));
        }
        ai.Move(HolyAt(HolyWaves), () => ByRole(IceSpot), arrivalTime: 39.9f);
        world.Events.Add(39.9f, FaceAwayFromGaze);
        world.Events.Add(IceStart + 0.2f, SlideInFrontWhenBesideTheMirror);
        world.Events.Add(FirstTwinSlideAt, () => SlideAcrossTheMirror(behind: state.Stillness));
        world.Events.Add(SecondTwinSlideAt, () => SlideAcrossTheMirror(behind: !state.Stillness));
        world.Events.Add(IceEnd, puddles.Clear);
        ai.Move(IceEnd + 0.3f, () => ByRole(_ => new Vector3(0, 0, 4)));
    }

    private static bool GroupOne(PartyRole role) => ((int)role & 1) == 0;

    private int Clock(PartyRole role)
    {
        var original = Clocks[(int)role];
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

    private static Vector3 Point(float octant, float radius) => FruP2DiamondDustState.Point(octant, radius);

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
        private const float WidestOctantsBetweenPuddles = 0.625f;
        private const float HolyRimRadius = 18f;
        private const float PreIceRadius = 17f;

        public static Layout PartnerSwap { get; } = new("NA · Partner Swap", "NA", AwayFromShiva,
            octant => Point(octant, HolyRimRadius) * (PreIceRadius / HolyRimRadius), SlidesBackOnceTheEarlyPuddlesFade: false);

        public static Layout Lpdu { get; } = new("EU · LPDU", "EU", ClockwiseUnlessShivaIsNext,
            octant => Point(octant, PreIceRadius), SlidesBackOnceTheEarlyPuddlesFade: true);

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
