using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P5Pandora.FruP5PandoraState;

namespace AsuMech.Scenarios.Fru.P5Pandora;

public sealed class FruP5PandoraAi : IScenarioAi<FruP5PandoraState>
{
    public string Name { get; }
    public string Group { get; }

    private readonly Func<Action<ParadiseRegainedRolls, SimWorld>> paradiseRegained;

    private FruP5PandoraAi(string name, string group, Func<Action<ParadiseRegainedRolls, SimWorld>> paradiseRegained)
    {
        Name = name;
        Group = group;
        this.paradiseRegained = paradiseRegained;
    }

    public static FruP5PandoraAi Na() => new("NA", "NA", () => new ParadiseRegained(ParadiseRegained.Layout.Na).Run);

    public static FruP5PandoraAi JpMana() => new("JP · Mana", "JP", () => new ParadiseRegainedJp().Run);

    public static FruP5PandoraAi EuLpdu() => new("EU · LPDU", "EU", () => new ParadiseRegained(ParadiseRegained.Layout.Lpdu).Run);

    public static FruP5PandoraAi Kr() => new("KR · 09STOP", "KR", () => new ParadiseRegained(ParadiseRegained.Layout.HitboxLine).Run);

    public void Run(FruP5PandoraState state, SimWorld world)
    {
        foreach (var blade in state.FulgentBlade)
            if (blade is not null) new FulgentBlade().Run(blade, world);
        foreach (var paradise in state.ParadiseRegained)
            if (paradise is not null) paradiseRegained()(paradise, world);
        if (state.LimitBreakTank is { } limitBreakTank) new PandorasBox().Run(limitBreakTank, world);
        if (state.Plays(FruP5Practice.ParadiseLost)) new ParadiseLost().Run(world);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();

    private static void BotTankProvokes(SimWorld world, PartyRole role)
    {
        if (world.Party.Get(role) is not { } tank || !tank.IsAlive() || !world.Party.IsBotDriven(tank)) return;
        world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.Pandora)?.Provoke(tank);
    }

    private static void TanksSwapForTheSecondWing(ParadiseRegainedRolls state, SimWorld world)
    {
        world.Events.Add(state.WingsCastAt + 3.5f, () => BotTankProvokes(world, PartyRole.OffTank));
        world.Events.Add(state.CastAt + 21.8f, () => BotTankProvokes(world, PartyRole.MainTank));
    }

    private static void TanksTakeTurnsOnTheInvuln(ParadiseRegainedRolls state, SimWorld world)
    {
        var secondPass = state.CastAt >= ParadiseRegainedRolls.CastAtOf(1);
        var (invulning, covered) = secondPass ? (PartyRole.OffTank, PartyRole.MainTank) : (PartyRole.MainTank, PartyRole.OffTank);
        world.Events.Add(state.WingCleaveAt(0) - 1.5f, () => BotTankPresses(world, invulning, InvulnOf, onTank: null));
        world.Events.Add(state.WingCleaveAt(0) - 0.5f, () => BotTankPresses(world, invulning, ShortCooldownForACoTankOf, onTank: covered));
    }

    private static void TanksMitigateTheFirstPassAndInvulnTheSecond(ParadiseRegainedRolls state, SimWorld world)
    {
        Func<byte, uint> biggest = state.CastAt >= ParadiseRegainedRolls.CastAtOf(1) ? InvulnOf : LongCooldownOf;
        foreach (var tank in new[] { PartyRole.MainTank, PartyRole.OffTank })
            world.Events.Add(state.WingCleaveAt(0) - 1.5f, () => BotTankPresses(world, tank, biggest, onTank: null));
    }

    private static void BotTankPresses(SimWorld world, PartyRole role, Func<byte, uint> actionOfJob, PartyRole? onTank)
    {
        if (world.Party.Get(role) is not { } tank || !tank.IsAlive() || !world.Party.IsBotDriven(tank)) return;
        var target = onTank is { } other ? world.Party.Get(other) : null;
        if (onTank is not null && target is null) return;
        if (tank is ISimPartyMember member && actionOfJob(member.ClassJob) is var action and not 0) member.UseAction(action, target);
    }

    private const float TanksSetUpBeforeTheFirstWing = 1.5f;
    private const float TanksSetUpBeforeTheSecondWing = 0.5f;

    private static readonly Vector3 UnderPandoraOnTheFirstTowersSide = new(0f, 0f, 1f);

    private static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;

    private static Vector3 WaitByTheFirstTower(PartyRole role) => WaitByTheFirstTower(role, BesideTheFirstTower);

    private static Vector3 WaitByTheFirstTower(PartyRole role, Func<PartyRole, Vector3> besideTheTower) => role switch
    {
        PartyRole.RegenHealer or PartyRole.ShieldHealer => new(((int)role - 3.5f) * 0.35f, 0f, 7f),
        _ => besideTheTower(role),
    };

    private static Vector3 BesideTheFirstTower(PartyRole role) => role switch
    {
        PartyRole.MeleeDpsA => new(-3.5f, 0f, 9.5f),
        PartyRole.PhysRangedDps => new(-3.8f, 0f, 9.7f),
        PartyRole.MeleeDpsB => new(3.5f, 0f, 9.5f),
        _ => new(3.8f, 0f, 9.7f),
    };

    private static uint InvulnOf(byte job) => (JobId)job switch
    {
        JobId.Paladin => 30,
        JobId.Warrior => 43,
        JobId.DarkKnight => 3638,
        JobId.Gunbreaker => 16152,
        _ => 0,
    };

    private static uint LongCooldownOf(byte job) => (JobId)job switch
    {
        JobId.Paladin => 36920,
        JobId.Warrior => 36923,
        JobId.DarkKnight => 36927,
        JobId.Gunbreaker => 36935,
        _ => 0,
    };

    private static uint ShortCooldownForACoTankOf(byte job) => (JobId)job switch
    {
        JobId.Paladin => 7382,
        JobId.Warrior => 16464,
        JobId.DarkKnight => 25754,
        JobId.Gunbreaker => 25758,
        _ => 0,
    };

    internal sealed class FulgentBlade
    {
        private const float FruSimUnitsToYalms = 5f / 11.855f;

        private FulgentBladeRolls state = null!;

        public void Run(FulgentBladeRolls stateParam, SimWorld world)
        {
            state = stateParam;
            var ai = new AiManager(world);
            ai.Move(state.CastAt - 1.5f, () => ByRole(role => role == PartyRole.MainTank ? MainTankNorthOfBoss : null));
            ai.Move(state.CastAt + 11.7f, () => ByRole(_ => state.Origin), jitter: 0f, arrivalTime: state.CastAt + 15.7f);
            ai.Move(state.CastAt + 15.7f, () => ByRole(_ => Dodge(0)), jitter: 0f, arrivalTime: BeforeStripsRoll(0));
            for (var step = 1; step < 6; step++)
            {
                var dodge = step;
                ai.Move(state.CastAt + 18.1f + step * 2.05f, () => ByRole(_ => Dodge(dodge)), jitter: 0f, arrivalTime: BeforeStripsRoll(dodge));
            }
            ai.Move(state.CastAt + 30.4f, () => ByRole(LightPartyStack), arrivalTime: state.CastAt + 32.5f);
        }

        private float BeforeStripsRoll(int dodge) => state.HitAt(0, dodge + 1) - 0.2f;

        private static readonly Vector3 MainTankNorthOfBoss = new(0f, 0f, -6f);

        private Vector3 Dodge(int step)
        {
            var offset = step switch
            {
                0 or 5 => new Vector3(-1.15f, 0f, -2.77f),
                1 or 4 => new Vector3(1.15f, 0f, 2.77f),
                2 => new Vector3(-2.77f, 0f, 1.15f),
                _ => new Vector3(2.77f, 0f, -1.15f),
            };
            return state.Place(state.Pocket + Vector3.Transform(offset * FruSimUnitsToYalms, Quaternion.CreateFromAxisAngle(Vector3.UnitY, state.Rotation)));
        }

        private Vector3? LightPartyStack(PartyRole role)
        {
            var outward = Vector3.Normalize(state.Origin);
            var bossLeft = new Vector3(outward.Z, 0f, -outward.X);
            var side = (int)role % 2 == 0 ? -1f : 1f;
            return outward * (14.6f * FruSimUnitsToYalms) + bossLeft * (side * 9.6f * FruSimUnitsToYalms);
        }
    }

    internal sealed class ParadiseRegained(ParadiseRegained.Layout layout)
    {
        private ParadiseRegainedRolls state = null!;

        public void Run(ParadiseRegainedRolls stateParam, SimWorld world)
        {
            state = stateParam;
            var ai = new AiManager(world);
            ai.Move(state.CastAt + 0.7f, () => ByRole(role => IsTank(role) ? null : state.Rotate(WaitByTheFirstTower(role, layout.BesideTheFirstTower))), jitter: 0f, arrivalTime: state.CastAt + 7f);
            ai.Move(state.CastAt + 0.7f, () => ByRole(role => IsTank(role) ? state.Rotate(UnderPandoraOnTheFirstTowersSide) : null), arrivalTime: state.CastAt + 7f);
            ai.Move(state.CastAt + 8.7f, () => ByRole(role => IsTank(role) ? null : state.Rotate(FirstWingSpot(role))), jitter: 0f, arrivalTime: state.TowerHitAt(0));
            ai.Move(state.CastAt + 8.7f, () => ByRole(role => IsTank(role) ? state.Rotate(FirstWingSpot(role)) : null), jitter: 0f, arrivalTime: state.TowerHitAt(0) - TanksSetUpBeforeTheFirstWing);
            ai.Move(state.CastAt + 15.45f, () => ByRole(role => IsTank(role) ? null : state.Rotate(SecondWingSpot(role))), jitter: 0f, arrivalTime: state.TowerHitAt(1));
            ai.Move(state.CastAt + 15.45f, () => ByRole(role => IsTank(role) ? state.Rotate(SecondWingSpot(role)) : null), jitter: 0f, arrivalTime: state.TowerHitAt(1) - TanksSetUpBeforeTheSecondWing);
            TanksSwapForTheSecondWing(state, world);
            layout.TankCooldowns(state, world);
            PolarizingStrikes.Run(state, ai);
        }

        private Vector3 FirstWingSpot(PartyRole role) => role switch
        {
            PartyRole.MainTank => new(state.DarkFirst ? -6.0622f : 6.0622f, 0f, -3.5f),
            PartyRole.OffTank => state.DarkFirst ? new(0f, 0f, 1f) : new(10f, 0f, 10f),
            PartyRole.RegenHealer => new(-0.65f, 0f, layout.FirstTowerHealerDepth(state.DarkFirst)),
            PartyRole.ShieldHealer => new(0.65f, 0f, layout.FirstTowerHealerDepth(state.DarkFirst)),
            _ => layout.BesideTheFirstTower(role),
        };

        private Vector3 SecondWingSpot(PartyRole role) => role switch
        {
            PartyRole.MainTank => new(0f, 0f, state.DarkFirst ? layout.MainTankBaitsTheSecondWingAt : -1f),
            PartyRole.OffTank => new(state.DarkFirst ? -6.0622f : 6.0622f, 0f, 3.5f),
            PartyRole.RegenHealer => new(-0.65f, 0f, -7.5f),
            PartyRole.ShieldHealer => new(0.65f, 0f, -7.5f),
            PartyRole.MeleeDpsA => MirroredWest(layout.SecondTowerMelee),
            PartyRole.PhysRangedDps => MirroredWest(layout.SecondTowerRanged),
            PartyRole.MeleeDpsB => layout.SecondTowerMelee,
            _ => layout.SecondTowerRanged,
        };

        private static Vector3 MirroredWest(Vector3 spot) => spot with { X = -spot.X };

        public sealed record Layout(
            float FirstTowerHealerDepthLightFirst,
            float FirstTowerHealerDepthDarkFirst,
            Vector3 SecondTowerMelee,
            Vector3 SecondTowerRanged)
        {
            public Func<PartyRole, Vector3> BesideTheFirstTower { get; init; } = FruP5PandoraAi.BesideTheFirstTower;
            public float MainTankBaitsTheSecondWingAt { get; init; } = -14f;
            public Action<ParadiseRegainedRolls, SimWorld> TankCooldowns { get; init; } = TanksTakeTurnsOnTheInvuln;

            public static readonly Layout Na = new(
                FirstTowerHealerDepthLightFirst: 7f,
                FirstTowerHealerDepthDarkFirst: 7f,
                SecondTowerMelee: new(5f, 0f, -4.5f),
                SecondTowerRanged: new(5.2f, 0f, -4.7f));

            public static readonly Layout Lpdu = new(
                FirstTowerHealerDepthLightFirst: 5.5f,
                FirstTowerHealerDepthDarkFirst: 8.5f,
                SecondTowerMelee: new(5.16f, 0f, -5.5f),
                SecondTowerRanged: new(5.66f, 0f, -5.8f));

            public static readonly Layout HitboxLine = new(
                FirstTowerHealerDepthLightFirst: 7f,
                FirstTowerHealerDepthDarkFirst: 7f,
                SecondTowerMelee: new(4.7f, 0f, -5.6f),
                SecondTowerRanged: new(4.9f, 0f, -5.8f))
            {
                BesideTheFirstTower = role => role switch
                {
                    PartyRole.MeleeDpsA => new(-5.2f, 0f, 5.2f),
                    PartyRole.PhysRangedDps => new(-4.2f, 0f, 6.2f),
                    PartyRole.MeleeDpsB => new(5.2f, 0f, 5.2f),
                    _ => new(4.2f, 0f, 6.2f),
                },
                MainTankBaitsTheSecondWingAt = -16f,
                TankCooldowns = TanksMitigateTheFirstPassAndInvulnTheSecond,
            };

            public float FirstTowerHealerDepth(bool darkFirst) => darkFirst ? FirstTowerHealerDepthDarkFirst : FirstTowerHealerDepthLightFirst;
        }
    }

    internal sealed class ParadiseRegainedJp
    {
        private const float MainTankNorth = 5.8f;

        private ParadiseRegainedRolls state = null!;

        public void Run(ParadiseRegainedRolls stateParam, SimWorld world)
        {
            state = stateParam;
            var ai = new AiManager(world);
            ai.Move(state.CastAt + 0.7f, () => ByRole(role => IsTank(role) ? null : state.Rotate(WaitByTheFirstTower(role))), jitter: 0f, arrivalTime: state.CastAt + 7f);
            ai.Move(state.CastAt + 0.7f, () => ByRole(role => IsTank(role) ? state.Rotate(UnderPandoraOnTheFirstTowersSide) : null), arrivalTime: state.CastAt + 7f);
            ai.Move(state.CastAt + 8.7f, () => ByRole(role => IsTank(role) ? null : state.Rotate(FirstWingSpot(role))), jitter: 0f, arrivalTime: state.TowerHitAt(0));
            ai.Move(state.CastAt + 8.7f, () => ByRole(role => IsTank(role) ? state.Rotate(FirstWingSpot(role)) : null), jitter: 0f, arrivalTime: state.TowerHitAt(0) - TanksSetUpBeforeTheFirstWing);
            ai.Move(state.CastAt + 15.45f, () => ByRole(role => IsTank(role) ? null : state.Rotate(SecondWingSpot(role))), jitter: 0f, arrivalTime: state.TowerHitAt(1));
            ai.Move(state.CastAt + 15.45f, () => ByRole(role => IsTank(role) ? state.Rotate(SecondWingSpot(role)) : null), jitter: 0f, arrivalTime: state.TowerHitAt(1) - TanksSetUpBeforeTheSecondWing);
            TanksSwapForTheSecondWing(state, world);
            TanksTakeTurnsOnTheInvuln(state, world);
            PolarizingStrikes.Run(state, ai);
        }

        private float FirstCleavedSide => state.DarkFirst ? 1f : -1f;

        private Vector3 FirstWingSpot(PartyRole role) => role switch
        {
            PartyRole.MainTank => new(-FirstCleavedSide * 1.55f, 0f, -MainTankNorth),
            PartyRole.OffTank => state.DarkFirst ? new(0f, 0f, 1f) : new(10f, 0f, 10f),
            PartyRole.RegenHealer => new(-0.65f, 0f, 7f),
            PartyRole.ShieldHealer => new(0.65f, 0f, 7f),
            PartyRole.MeleeDpsA => new(-FirstCleavedSide * 7.2f, 0f, 2.4f),
            PartyRole.MeleeDpsB => new(-FirstCleavedSide * 7.8f, 0f, 2.9f),
            PartyRole.PhysRangedDps => new(-FirstCleavedSide * 7.3f, 0f, 3.1f),
            _ => new(-FirstCleavedSide * 7.7f, 0f, 2.3f),
        };

        private Vector3 SecondWingSpot(PartyRole role) => role switch
        {
            PartyRole.MainTank => new(0f, 0f, state.DarkFirst ? -14f : -1f),
            PartyRole.OffTank => new(state.DarkFirst ? -6.0622f : 6.0622f, 0f, 3.5f),
            PartyRole.RegenHealer => new(-0.65f, 0f, -7.5f),
            PartyRole.ShieldHealer => new(0.65f, 0f, -7.5f),
            PartyRole.MeleeDpsA => new(FirstCleavedSide * 5f, 0f, -4.5f),
            PartyRole.MeleeDpsB => new(FirstCleavedSide * 5.2f, 0f, -4.7f),
            PartyRole.PhysRangedDps => new(-FirstCleavedSide * 5f, 0f, -4.5f),
            _ => new(-FirstCleavedSide * 5.2f, 0f, -4.7f),
        };
    }

    private static class PolarizingStrikes
    {
        public static void Run(ParadiseRegainedRolls state, AiManager ai)
        {
            var prepositionAt = MathF.Min(state.CastAt + 24.2f, state.LinesAt(0) - 8.5f);
            var firstLineSpotsAt = prepositionAt + 4.5f;
            var facingLocksAt = MathF.Min(firstLineSpotsAt, state.PolarizingStrikesAt - 0.3f);
            ai.Move(prepositionAt, () => ByRole(role => BaitOrder(role) == 0 ? Preposition(role) : null), jitter: 0f, arrivalTime: facingLocksAt);
            ai.Move(prepositionAt, () => ByRole(role => BaitOrder(role) == 0 ? null : Preposition(role)), jitter: 0f, arrivalTime: firstLineSpotsAt);
            ai.Move(firstLineSpotsAt, () => ByRole(role => LineSpot(role, 0, dodged: false)), jitter: 0f, arrivalTime: LinesAimedAt(state, 0));
            for (var round = 0; round < 4; round++)
            {
                var r = round;
                if (r > 0) ai.Move(state.LinesAt(r) - 1.4f, () => ByRole(role => LineSpot(role, r, dodged: false)), jitter: 0f, arrivalTime: LinesAimedAt(state, r));
                ai.Move(state.LinesAt(r) + 1.2f, () => ByRole(role => LineSpot(role, r, dodged: true)), jitter: 0f, arrivalTime: state.EchoAt(r));
            }
        }

        private static float LinesAimedAt(ParadiseRegainedRolls state, int round) => state.LinesAt(round) - 0.1f;

        private static int BaitOrder(PartyRole role) => role switch
        {
            PartyRole.MainTank or PartyRole.OffTank => 0,
            PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 1,
            PartyRole.PhysRangedDps or PartyRole.CasterDps => 2,
            _ => 3,
        };

        private static bool StartsWest(PartyRole role)
            => role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

        private static Vector3? Preposition(PartyRole role)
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
    }

    internal sealed class PandorasBox
    {
        private const float CastBarSeconds = 12f;
        private const float LimitBreakAtShareOfTheCastBar = 0.3f;

        public void Run(PartyRole limitBreakTank, SimWorld world)
        {
            var ai = new AiManager(world);
            ai.Move(PandorasBoxAt - 1f, () => ByRole(StackBehindTheMainTank), jitter: 0f, arrivalTime: PandorasBoxAt + 3f);
            world.Events.Add(PandorasBoxAt + LimitBreakAtShareOfTheCastBar * CastBarSeconds, () => TankLimitBreak(limitBreakTank, world));
        }

        private static Vector3? StackBehindTheMainTank(PartyRole role) => role switch
        {
            PartyRole.MainTank => new(0f, 0f, 4f),
            _ => new(((int)role - 4f) * 0.4f, 0f, 6.5f),
        };

        private static void TankLimitBreak(PartyRole limitBreakTank, SimWorld world)
        {
            if (world.Party.Get(limitBreakTank) is not ISimPartyMember tank || tank is not SimCharacter user) return;
            var limitBreak = LimitBreakHandler.ActionId(tank.ClassJob, 3);
            if (limitBreak != 0 && tank.UseAction(limitBreak)) LimitBreakHandler.Resolve(world.Party, user, limitBreak);
        }
    }

    internal sealed class ParadiseLost
    {
        public void Run(SimWorld world)
        {
            var ai = new AiManager(world);
            ai.Move(ParadiseLostAt - 1f, () => ByRole(UptimeAroundPandora), arrivalTime: ParadiseLostAt + 3.5f);
        }

        private static Vector3? UptimeAroundPandora(PartyRole role)
        {
            if (role == PartyRole.MainTank) return new(0f, 0f, -4f);
            var bearing = MathF.PI / 6f + ((int)role - 1) * MathF.PI / 9f;
            return new(MathF.Cos(bearing) * 4f, 0f, MathF.Sin(bearing) * 4f);
        }
    }
}
