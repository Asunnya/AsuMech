using System;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Scenarios.Fru.P5Pandora;

// What a run of P5 rolled. The rolls of a mechanic the practice leaves out are null.
public sealed class FruP5PandoraState
{
    public const int FulgentBladePasses = 3;
    public const int ParadiseRegainedPasses = 2;
    public const float PandorasBoxAt = 100.3f;
    public const float ParadiseLostAt = 250.52f;

    public FruP5Practice Practice { get; }
    public FulgentBladeRolls?[] FulgentBlade { get; } = new FulgentBladeRolls?[FulgentBladePasses];
    public ParadiseRegainedRolls?[] ParadiseRegained { get; } = new ParadiseRegainedRolls?[ParadiseRegainedPasses];
    // Who answers Pandora's Box with the tank limit break; null when the practice leaves it out.
    public PartyRole? LimitBreakTank { get; }
    // Pandora falls just before the enrage lands unless it is asked to play out.
    public bool PlayOutEnrage { get; }

    public static FruP5Practice FulgentBladePractice(int pass)
        => pass switch { 0 => FruP5Practice.FulgentBlade, 1 => FruP5Practice.FulgentBlade2, _ => FruP5Practice.FulgentBlade3 };

    public static FruP5Practice ParadiseRegainedPractice(int pass)
        => pass == 0 ? FruP5Practice.ParadiseRegained : FruP5Practice.ParadiseRegained2;

    public FruP5PandoraState(Rng rng, FruP5PandoraStateOverrides overrides)
    {
        Practice = overrides.Practice;
        for (var pass = 0; pass < FulgentBladePasses; pass++)
            if (Plays(FulgentBladePractice(pass))) FulgentBlade[pass] = new FulgentBladeRolls(rng, overrides, pass);
        for (var pass = 0; pass < ParadiseRegainedPasses; pass++)
            if (Plays(ParadiseRegainedPractice(pass))) ParadiseRegained[pass] = new ParadiseRegainedRolls(rng, overrides, pass);
        if (Plays(FruP5Practice.PandorasBox))
        {
            var rolled = rng.NextBool() ? PartyRole.MainTank : PartyRole.OffTank;
            LimitBreakTank = overrides.LimitBreakTank ?? rolled;
        }
        PlayOutEnrage = overrides.PlayOutEnrage && Plays(FruP5Practice.ParadiseLost);
    }

    // A peer's shadow of the host's roll (see IMultiplayerReplayable): nothing rolled.
    public FruP5PandoraState(FruP5Practice practice, FulgentBladeRolls?[] fulgentBlade, ParadiseRegainedRolls?[] paradiseRegained, PartyRole? limitBreakTank)
    {
        Practice = practice;
        Array.Copy(fulgentBlade, FulgentBlade, Math.Min(fulgentBlade.Length, FulgentBladePasses));
        Array.Copy(paradiseRegained, ParadiseRegained, Math.Min(paradiseRegained.Length, ParadiseRegainedPasses));
        LimitBreakTank = limitBreakTank;
    }

    public bool Plays(FruP5Practice mechanic) => Practice == FruP5Practice.WholePhase || Practice == mechanic;

    // Three groups of two seams, a cardinal one and a diagonal one crossing at a corner of the safe
    // path. Each seam splits into a light and a dark strip rolling apart 5y every 2s until they leave
    // the arena. The corners sit a 90° turn apart around a pocket 7y off centre; the pattern is any
    // rotation or mirror image of that layout.
    public sealed class FulgentBladeRolls
    {
        public const int GroupCount = 3;
        public const int SeamsPerGroup = 2;
        public const int MaxHitCount = 8;
        public const float Step = 5f;
        // A strip stops rolling once its helper would stand further out than this.
        private const float RollLimit = Geometry.ArenaRadius + Step / 2f;
        private const float PocketDistance = 7f;

        public static float CastAtOf(int pass) => pass switch { 0 => 5.26f, 1 => 118.5f, _ => 209.12f };

        public float CastAt { get; }
        public float SeamsAppearAt => CastAt + 7.95f;
        public float SeamsArmAt(int group) => CastAt + 9.95f + group * 4f;
        public float StripsStartAt(int group) => CastAt + 10.06f + group * 4.01f;
        public float SeamsFireAt(int group) => CastAt + 17f + group * 4f;
        public float SeamsLeaveAt(int group) => CastAt + 19.25f + group * 4f;
        public float HitAt(int group, int hit) => CastAt + 17.1f + group * 4f + hit * 2.05f;
        public float AkhMornCastAt => CastAt + 24.9f;
        public float AkhMornTargetsAt => CastAt + 32.55f;
        public float AkhMornAt => CastAt + 32.96f;

        // Which cardinal the pocket sits at, before the mirror: 0 = south, 1 = north, 2 = east, 3 = west.
        public int PositionIndex { get; }
        public int RotationIndex { get; }
        public bool Mirrored { get; }
        // Per group: whether the cardinal seam's dark strip rolls towards the centre; the diagonal's
        // dark strip always rolls the other way.
        private readonly bool[] cardinalDarkInward = new bool[GroupCount];

        // Which of the four furthest to Pandora's left / right each Akh Morn stack picks, counted from
        // that side.
        public int AkhMornLeftPick { get; }
        public int AkhMornRightPick { get; }

        public FulgentBladeRolls(Rng rng, FruP5PandoraStateOverrides overrides, int pass)
        {
            CastAt = CastAtOf(pass);
            var rolledPositionIndex = rng.Next(4);
            PositionIndex = overrides.PositionIndex ?? rolledPositionIndex;
            var rolledRotationIndex = rng.Next(4);
            RotationIndex = overrides.RotationIndex ?? rolledRotationIndex;
            var rolledMirrored = rng.NextBool();
            Mirrored = overrides.Mirrored ?? rolledMirrored;
            for (var group = 0; group < GroupCount; group++)
            {
                var rolled = rng.NextBool();
                cardinalDarkInward[group] = overrides.CardinalDarkInward?[group] ?? rolled;
            }
            var rolledAkhMornLeftPick = rng.Next(4);
            AkhMornLeftPick = overrides.AkhMornLeftPick ?? rolledAkhMornLeftPick;
            var rolledAkhMornRightPick = rng.Next(4);
            AkhMornRightPick = overrides.AkhMornRightPick ?? rolledAkhMornRightPick;
        }

        // A peer's shadow of the host's roll (see IMultiplayerReplayable): only what the Ai reads.
        private FulgentBladeRolls(int pass, int positionIndex, int rotationIndex, bool mirrored)
        {
            CastAt = CastAtOf(pass);
            PositionIndex = positionIndex;
            RotationIndex = rotationIndex;
            Mirrored = mirrored;
        }

        public static FulgentBladeRolls? FromNetworkReplay(int pass, int positionIndex, int rotationIndex, bool mirrored)
            => pass is >= 0 and < FulgentBladePasses && positionIndex is >= 0 and < 4 && rotationIndex is >= 0 and < 4
                ? new(pass, positionIndex, rotationIndex, mirrored)
                : null;

        public float Rotation => RotationIndex * MathF.PI / 2f;

        public Vector3 Pocket => PositionIndex switch
        {
            0 => new Vector3(0f, 0f, PocketDistance),
            1 => new Vector3(0f, 0f, -PocketDistance),
            2 => new Vector3(PocketDistance, 0f, 0f),
            _ => new Vector3(-PocketDistance, 0f, 0f),
        };

        public Vector3 Origin => Place(Pocket);

        // Maps a point of the unmirrored layout into the arena.
        public Vector3 Place(Vector3 layout) => Mirrored ? new Vector3(-layout.X, layout.Y, layout.Z) : layout;

        private float Place(float yaw) => Mirrored ? -yaw : yaw;

        // The seam's spot closest to the centre, facing the way its light strip rolls.
        public Placement Seam(int group, int seam)
        {
            var (corner, cardinalYaw) = group switch
            {
                0 => (new Vector3(4.2f, 0f, 10f), MathF.PI),
                1 => (new Vector3(10f, 0f, -4.2f), 3f * MathF.PI / 2f),
                _ => (new Vector3(-4.2f, 0f, -10f), 0f),
            };
            var position = Place(Pocket + Vector3.Transform(corner, Quaternion.CreateFromAxisAngle(Vector3.UnitY, Rotation)));
            var normal = Place(Rotation + cardinalYaw + (seam == 0 ? 0f : 5f * MathF.PI / 4f));
            var forward = new Vector3(MathF.Sin(normal), 0f, MathF.Cos(normal));
            var distance = Vector3.Dot(position, forward);
            var darkInward = cardinalDarkInward[group] == (seam == 0);
            var lightForward = (distance < 0f) == darkInward ? -forward : forward;
            return new Placement(lightForward * Vector3.Dot(position, lightForward), MathF.Atan2(lightForward.X, lightForward.Z));
        }

        // Where a strip stands on its nth hit, or null once it has rolled out of the arena.
        public Placement? Strip(int group, int seam, bool isLight, int hit)
        {
            var seamPlacement = Seam(group, seam);
            var facing = isLight ? seamPlacement.Rotation : seamPlacement.Rotation + MathF.PI;
            var forward = new Vector3(MathF.Sin(facing), 0f, MathF.Cos(facing));
            var position = seamPlacement.Position + forward * (hit * Step);
            if (MathF.Abs(Vector3.Dot(position, forward)) > RollLimit) return null;
            return new Placement(position, facing);
        }
    }

    // Three two-person towers 3.5s apart, the first two resolving with a wing: a cleave on the boss's
    // target and a buster on the nearest (dark) or farthest (light) player. Polarizing Strikes
    // follows: four rounds of a light and a dark line stack, one on each of the two players nearest
    // Pandora, split by which of them stands further to each side. The second pass comes to its
    // Polarizing Strikes sooner.
    public sealed class ParadiseRegainedRolls
    {
        public const float TowerRadius = 3f;

        public static float CastAtOf(int pass) => pass == 0 ? 42.45f : 159.78f;

        public float CastAt { get; }
        private readonly float firstLinesAt;
        public float TowerShowAt(int tower) => CastAt + 4.81f + 3.5f * tower;
        public float TowerHitAt(int tower) => CastAt + 14.39f + 3.51f * tower;
        public float WingsCastAt => CastAt + 7.12f;
        public float WingTargetedAt => CastAt + 11.3f;
        public float WingCleaveAt(int wing) => CastAt + 14.41f + 3.7f * wing;
        public float WingBusterAt(int wing) => CastAt + 15.21f + 3.7f * wing;
        public float SecondWingTetherAt => CastAt + 15.59f;
        public float WingsFoldAt => CastAt + 18.87f;
        public float LinesAt(int round) => firstLinesAt + 4.63f * round;
        public float PolarizingStrikesAt => LinesAt(0) - 6.55f;
        public float PathsCastAt(int round) => LinesAt(round) + 2.05f;
        public float EchoAt(int round) => LinesAt(round) + 2.58f;

        // Which third the towers turn to, whether the east tower is second, and the wing order.
        public int Rotation { get; }
        public bool EastSecond { get; }
        public bool DarkFirst { get; }

        public ParadiseRegainedRolls(Rng rng, FruP5PandoraStateOverrides overrides, int pass) : this(pass)
        {
            var rolledRotation = rng.Next(3);
            Rotation = overrides.Rotation ?? rolledRotation;
            var rolledEastSecond = rng.NextBool();
            EastSecond = overrides.EastSecond ?? rolledEastSecond;
            var rolledDarkFirst = rng.NextBool();
            DarkFirst = overrides.DarkFirst ?? rolledDarkFirst;
        }

        private ParadiseRegainedRolls(int pass)
        {
            CastAt = CastAtOf(pass);
            firstLinesAt = CastAt + (pass == 0 ? 35.58f : 30.24f);
        }

        // A peer's shadow of the host's roll (see IMultiplayerReplayable): only what the Ai reads.
        private ParadiseRegainedRolls(int pass, int rotation, bool darkFirst) : this(pass)
        {
            Rotation = rotation;
            DarkFirst = darkFirst;
        }

        public static ParadiseRegainedRolls? FromNetworkReplay(int pass, int rotation, bool darkFirst)
            => pass is >= 0 and < ParadiseRegainedPasses && rotation is >= 0 and < 3 ? new(pass, rotation, darkFirst) : null;

        public bool IsDark(int wing) => wing == 0 ? DarkFirst : !DarkFirst;

        private int TowerIndex(int tower)
        {
            var index = tower == 0 ? 0 : (tower == 1) == EastSecond ? 2 : 1;
            return (index + Rotation) % 3;
        }

        public byte TowerSlot(int tower) => (byte)(MapEffect.ParadiseFirstTower + TowerIndex(tower) switch { 1 => 0, 2 => 1, _ => 2 });

        public Vector3 TowerPosition(int tower) => TowerIndex(tower) switch
        {
            1 => new(-6.0622f, 0f, -3.5f),
            2 => new(6.0622f, 0f, -3.5f),
            _ => new(0f, 0f, 7f),
        };

        public Vector3 Rotate(Vector3 position)
        {
            var angle = -Rotation * 2f * MathF.PI / 3f;
            var sin = MathF.Sin(angle);
            var cos = MathF.Cos(angle);
            return new(position.X * cos + position.Z * sin, position.Y, position.Z * cos - position.X * sin);
        }
    }
}
