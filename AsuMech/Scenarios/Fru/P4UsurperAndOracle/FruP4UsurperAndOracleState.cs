using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P4UsurperAndOracle;

// Red players carry Wyrmclaw (cleansed by catching a dragon head), blue ones Wyrmfang (cleansed in
// a head's puddle).
public enum CrystallizeDebuff { RedAero, RedIce, BlueEruption, BlueIce, BlueDarkness, BlueWater }

public enum CrystallizeCorner { NW, NE, SE, SW }

// The rolls of the mechanics a run plays, in the order the phase meets them. A practice rolls only
// its own mechanic. Every time is counted from the Usurper's spawn after Memory's End.
public sealed class FruP4UsurperAndOracleState
{
    public const float TargetableAt = 4.7f;
    public const float MaterializationAt = 9.85f;
    public const float FragmentAt = 16.2f;
    public const float DarklitDragonsongStartsAt = 17.46f;
    public const float CrystallizeTimeStartsAt = 89.07f;

    public FruP4Practice Practice { get; }
    // Where she comes back and waits until she takes the centre; south otherwise.
    public bool UsurperNorth { get; }
    public DarklitDragonsongRolls? DarklitDragonsong { get; }
    public CrystallizeTimeRolls? CrystallizeTime { get; }

    public FruP4UsurperAndOracleState(Rng rng, PartyRole playerRole, FruP4UsurperAndOracleStateOverrides overrides)
    {
        Practice = overrides.Practice;
        var usurperNorth = rng.NextBool();
        UsurperNorth = overrides.UsurperNorth ?? usurperNorth;
        if (Plays(FruP4Practice.DarklitDragonsong)) DarklitDragonsong = new DarklitDragonsongRolls(rng, playerRole, overrides, UsurperNorth);
        if (Plays(FruP4Practice.CrystallizeTime)) CrystallizeTime = new CrystallizeTimeRolls(rng, playerRole, overrides);
    }

    // A peer's shadow of the host's roll (see IMultiplayerReplayable): nothing rolled.
    public FruP4UsurperAndOracleState(FruP4Practice practice, bool usurperNorth, DarklitDragonsongRolls? darklitDragonsong, CrystallizeTimeRolls? crystallizeTime)
    {
        Practice = practice;
        UsurperNorth = usurperNorth;
        DarklitDragonsong = darklitDragonsong;
        CrystallizeTime = crystallizeTime;
    }

    public bool Plays(FruP4Practice mechanic) => FruP4UsurperAndOraclePractice.Plays(Practice, mechanic);

    // Four players chained in a loop (a tank, a healer and two DPS, linked as a bowtie, box or
    // hourglass), Dark Water on one chained and one free player, Spirit Taker on a random player and
    // the Usurper's wing on a random side.
    //
    // LineupOrder is the NA lineup the chains and waters are rolled against: 0-3 chained
    // (NW, NE, SE, SW), 4-7 free.
    public sealed class DarklitDragonsongRolls
    {
        public const float ChainsAt = 39.36f;
        public const float CursesAt = 46.36f;
        public const float CursesEndAt = 60.36f;
        public const float TowersAt = 49.66f;
        public const float DarkWaterAt = 57.61f;
        public const float TowerRadius = 4f;

        private static readonly PartyRole[] LineupDps = [PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];
        private static readonly PartyRole[] BaitDps = [PartyRole.CasterDps, PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];

        private readonly PartyRole[] links;

        public IReadOnlyList<PartyRole> LineupOrder { get; }
        public int TetherWaterIndex { get; }
        public int FreeWaterIndex { get; }
        public PartyRole SpiritTakerTarget { get; }
        public bool EastWing { get; }
        public bool UsurperNorth { get; }
        public bool LightPartyAkhMorn { get; }

        public DarklitDragonsongRolls(Rng rng, PartyRole playerRole, FruP4UsurperAndOracleStateOverrides overrides, bool usurperNorth)
        {
            UsurperNorth = usurperNorth;
            // All drawn before any pin replaces one, so a pin leaves the seed's other rolls alone.
            var tank = rng.NextTankRole();
            var healer = rng.NextHealerRole();
            var dps = rng.Shuffle(LineupDps).ToArray();
            var shape = rng.Next(3);
            var tetherWaterIndex = rng.Next(4);
            var freeWaterIndex = rng.Next(4);
            var spiritTakerTarget = rng.NextRole();
            var eastWing = rng.NextBool();
            tank = overrides.ChainedTank ?? tank;
            healer = overrides.ChainedHealer ?? healer;
            dps = overrides.DpsOrder?.ToArray() ?? dps;
            shape = overrides.Shape ?? shape;
            tetherWaterIndex = overrides.TetherWaterIndex ?? tetherWaterIndex;
            freeWaterIndex = overrides.FreeWaterIndex ?? freeWaterIndex;
            SpiritTakerTarget = overrides.SpiritTakerTarget ?? spiritTakerTarget;
            EastWing = overrides.EastWing ?? eastWing;
            LightPartyAkhMorn = overrides.LightPartyAkhMorn;

            var rolled = Loop(tank, healer, dps[0], dps[1], shape).Lineup;
            var deal = new Deal(tank, healer, dps[0], dps[1], rolled[tetherWaterIndex], rolled[4 + freeWaterIndex]);
            if (overrides is { ChainedTank: null, ChainedHealer: null, DpsOrder: null, TetherWaterIndex: null, FreeWaterIndex: null })
                deal = Honour(rng, deal, overrides.Chained.Resolve(playerRole), overrides.DarkWater.Resolve(playerRole));
            var (dealtLinks, lineup) = Loop(deal.Tank, deal.Healer, deal.DpsA, deal.DpsB, shape);
            links = dealtLinks;
            LineupOrder = lineup;
            TetherWaterIndex = Array.IndexOf(lineup, deal.ChainedWater);
            FreeWaterIndex = Array.IndexOf(lineup, deal.FreeWater) - 4;
        }

        // Who the chains and Dark Water go to.
        private sealed record Deal(PartyRole Tank, PartyRole Healer, PartyRole DpsA, PartyRole DpsB, PartyRole ChainedWater, PartyRole FreeWater)
        {
            public bool Honours(IEnumerable<(PartyRole Role, bool Value)> chained, IEnumerable<(PartyRole Role, bool Value)> water)
                => chained.All(c => (c.Role == Tank || c.Role == Healer || c.Role == DpsA || c.Role == DpsB) == c.Value)
                   && water.All(w => (w.Role == ChainedWater || w.Role == FreeWater) == w.Value);
        }

        private static IEnumerable<Deal> Deals()
        {
            foreach (var tank in new[] { PartyRole.MainTank, PartyRole.OffTank })
            foreach (var healer in new[] { PartyRole.RegenHealer, PartyRole.ShieldHealer })
            for (var a = 0; a < LineupDps.Length; a++)
            for (var b = a + 1; b < LineupDps.Length; b++)
            {
                PartyRole[] chained = [tank, healer, LineupDps[a], LineupDps[b]];
                foreach (var chainedWater in chained)
                foreach (var freeWater in Enum.GetValues<PartyRole>().Except(chained))
                    yield return new(tank, healer, LineupDps[a], LineupDps[b], chainedWater, freeWater);
            }
        }

        public static bool CanDeal(IReadOnlyList<(PartyRole Role, bool Value)> chained, IReadOnlyList<(PartyRole Role, bool Value)> water)
            => Deals().Any(d => d.Honours(chained, water));

        // The roll stands when it honours every forced seat; otherwise one of the deals that do is
        // drawn, so each stays as likely as the roll makes it.
        private static Deal Honour(Rng rng, Deal rolled, IReadOnlyList<(PartyRole Role, bool Value)> chained, IReadOnlyList<(PartyRole Role, bool Value)> water)
        {
            if (rolled.Honours(chained, water)) return rolled;
            var deals = Deals().Where(d => d.Honours(chained, water)).ToList();
            if (deals.Count > 0) return deals[rng.Next(deals.Count)];
            DiagnosticLog.Warn("[FruP4DarklitDragonsong] No deal gives every seat the chain and Dark Water it asked for -- leaving them to the roll.");
            return rolled;
        }

        private static (PartyRole[] Links, PartyRole[] Lineup) Loop(PartyRole tank, PartyRole healer, PartyRole dpsA, PartyRole dpsB, int shape)
        {
            var pair = LineupDps.Where(r => r == dpsA || r == dpsB).ToArray();
            var free = BaitDps.Where(r => r != dpsA && r != dpsB).ToArray();
            PartyRole[] links = shape switch
            {
                0 => [healer, pair[1], tank, pair[0]],
                1 => [healer, tank, pair[1], pair[0]],
                _ => [healer, tank, pair[0], pair[1]],
            };
            PartyRole[] lineup = [healer, tank, pair[1], pair[0], (PartyRole)(5 - (int)healer), (PartyRole)(1 - (int)tank), free[1], free[0]];
            if (shape == 1) (lineup[1], lineup[2]) = (lineup[2], lineup[1]);
            if (shape == 2) (lineup[1], lineup[3]) = (lineup[3], lineup[1]);
            return (links, lineup);
        }

        // Who baits Somber Dance, as the strat picked it on the host: it reads who plays which seat
        // there, so a replay takes the host's pick.
        public PartyRole? SomberTank { get; set; }

        // A peer's shadow of the host's roll (see IMultiplayerReplayable): only what the Ai reads.
        private DarklitDragonsongRolls(IReadOnlyList<PartyRole> lineupOrder, int tetherWaterIndex, int freeWaterIndex, bool eastWing, PartyRole somberTank, bool lightPartyAkhMorn, bool usurperNorth)
        {
            links = [];
            LineupOrder = lineupOrder;
            TetherWaterIndex = tetherWaterIndex;
            FreeWaterIndex = freeWaterIndex;
            EastWing = eastWing;
            SomberTank = somberTank;
            UsurperNorth = usurperNorth;
            LightPartyAkhMorn = lightPartyAkhMorn;
        }

        public static DarklitDragonsongRolls? FromNetworkReplay(IReadOnlyList<PartyRole>? lineupOrder, int tetherWaterIndex, int freeWaterIndex,
            bool eastWing, PartyRole somberTank, bool lightPartyAkhMorn = false, bool usurperNorth = false)
            => lineupOrder is { Count: 8 } && lineupOrder.All(Enum.IsDefined) && lineupOrder.Distinct().Count() == 8
               && tetherWaterIndex is >= 0 and < 4 && freeWaterIndex is >= 0 and < 4 && somberTank.IsTank()
                ? new(lineupOrder.ToList(), tetherWaterIndex, freeWaterIndex, eastWing, somberTank, lightPartyAkhMorn, usurperNorth)
                : null;

        public PartyRole TetherWater => LineupOrder[TetherWaterIndex];
        public PartyRole FreeWater => LineupOrder[4 + FreeWaterIndex];
        public PartyRole[] Waters => [TetherWater, FreeWater];

        public (PartyRole, PartyRole) ChainLink(int index) => (links[index], links[(index + 1) % 4]);
    }

    // The debuffs, which hourglass pair is slowed, the corner the Tidal Light waves leave safe last,
    // three Quietus carriers and the Spirit Taker target.
    public sealed class CrystallizeTimeRolls
    {
        public const float DebuffsAt = 100.87f;
        public const float DragonsSpawnAt = 104.37f;
        public const float DragonsMoveAt = 109.27f;
        public const float RedIceCleanseBy = 117.87f;
        public const float CleanseBy = 140.87f;
        public const float ReturnSavedAt = 133.87f;
        public const float StunAt = 140.87f;
        public const float StunEndsAt = 149.87f;
        public const float DragonInitialContactRadius = 2f;
        public const float DragonContactRadius = 1f;
        public const float DragonHitCooldown = 2f;
        public static readonly Vector3 FragmentPosition = new(0, 0, -16);

        // The eight debuffs, in enum order.
        public static readonly IReadOnlyList<CrystallizeDebuff> Dealt =
        [
            CrystallizeDebuff.RedAero, CrystallizeDebuff.RedAero, CrystallizeDebuff.RedIce, CrystallizeDebuff.RedIce,
            CrystallizeDebuff.BlueEruption, CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueDarkness, CrystallizeDebuff.BlueWater,
        ];

        private readonly Dictionary<PartyRole, CrystallizeDebuff> debuffs = new();
        private readonly Dictionary<PartyRole, Vector3> dragonPuddles = new();

        public bool SlowNorthwest { get; }
        public CrystallizeCorner Corner { get; }
        public bool LightPartyAkhMorn { get; }
        public IReadOnlyList<PartyRole> Quietus { get; }
        public PartyRole SpiritTakerTarget { get; }

        public CrystallizeTimeRolls(Rng rng, PartyRole playerRole, FruP4UsurperAndOracleStateOverrides overrides)
        {
            var deck = rng.Shuffle(Dealt).ToArray();
            foreach (var (role, pick) in ForcedDeal.Swap(rng, deck, overrides.PlayerDebuffs.Resolve(playerRole),
                         (wanted, card) => FruP4UsurperAndOracleStateOverrides.Matching(wanted).Contains(card)))
                DiagnosticLog.Warn($"[FruP4CrystallizeTime] {role} asked for {FruP4UsurperAndOracleStateOverrides.Label(pick)}, "
                    + $"already held by other seats -- leaving {role} to the roll.");
            foreach (var role in Enum.GetValues<PartyRole>()) debuffs[role] = overrides.Debuffs?[role] ?? deck[(int)role];
            SlowNorthwest = rng.NextBool();
            Corner = (CrystallizeCorner)rng.Next(4);
            if (overrides.SlowNorthwest is { } slowNorthwest) SlowNorthwest = slowNorthwest;
            if (overrides.Corner is { } corner) Corner = corner;
            var quietus = rng.Shuffle(Enum.GetValues<PartyRole>()).Take(3).ToList();
            Quietus = overrides.Quietus ?? quietus;
            var spiritTakerTarget = rng.NextRole();
            SpiritTakerTarget = overrides.CrystallizeSpiritTakerTarget ?? spiritTakerTarget;
            LightPartyAkhMorn = overrides.LightPartyAkhMorn;
        }

        // A peer's shadow of the host's roll (see IMultiplayerReplayable): only what the Ai reads. The
        // puddles follow as the host's heads drop them.
        private CrystallizeTimeRolls(IReadOnlyList<CrystallizeDebuff> debuffs, bool slowNorthwest, CrystallizeCorner corner, bool lightPartyAkhMorn)
        {
            foreach (var role in Enum.GetValues<PartyRole>()) this.debuffs[role] = debuffs[(int)role];
            SlowNorthwest = slowNorthwest;
            Corner = corner;
            LightPartyAkhMorn = lightPartyAkhMorn;
            Quietus = [];
        }

        public static CrystallizeTimeRolls? FromNetworkReplay(IReadOnlyList<CrystallizeDebuff>? debuffs, bool slowNorthwest, CrystallizeCorner corner,
            bool lightPartyAkhMorn = false)
            => debuffs != null && debuffs.Order().SequenceEqual(Dealt) && Enum.IsDefined(corner) ? new(debuffs, slowNorthwest, corner, lightPartyAkhMorn) : null;

        public CrystallizeDebuff Debuff(PartyRole role) => debuffs[role];
        public IEnumerable<PartyRole> Holders(CrystallizeDebuff debuff) => debuffs.Where(d => d.Value == debuff).Select(d => d.Key);
        public static bool IsRed(CrystallizeDebuff debuff) => debuff is CrystallizeDebuff.RedAero or CrystallizeDebuff.RedIce;

        public bool East => Corner is CrystallizeCorner.NE or CrystallizeCorner.SE;
        public bool North => Corner is CrystallizeCorner.NW or CrystallizeCorner.NE;

        // The six hourglasses: N, NE, SE, S, SW, NW at radius 11.
        public static Vector3 Hourglass(int index)
        {
            var angle = index * MathF.PI / 3f;
            return new(11f * MathF.Sin(angle), 0, -11f * MathF.Cos(angle));
        }

        // The quickened pair goes off first, the slowed one last.
        public int[] HourglassPair(int wave) => wave == 0 ? [0, 3] : (wave == 2) == SlowNorthwest ? [5, 2] : [1, 4];

        // The first Tidal Light set crosses east-west, the second north-south, each towards the corner.
        public Vector3 WaveOrigin(bool second, int step)
            => second ? new(0, 0, (North ? -1 : 1) * (20 - 10 * step)) : new((East ? 1 : -1) * (20 - 10 * step), 0, 0);

        public Vector3 WaveDirection(bool second) => second ? new(0, 0, North ? 1 : -1) : new(East ? -1 : 1, 0, 0);

        // Each head flies half a circle from the north to the south, one either side.
        public static Vector3 DragonPosition(int side, float time)
        {
            var angle = MathF.Min(MathF.PI, MathF.Max(0, time - DragonsMoveAt) * DragonAngularSpeed + DragonStartAngle);
            return new((side == 0 ? -1 : 1) * 12.6f * MathF.Sin(angle), 0, -12.6f * MathF.Cos(angle));
        }

        private const float DragonStartAngle = 0.1526f;
        private const float DragonAngularSpeed = 0.237f;
        public const float DragonSpeed = 12.6f * DragonAngularSpeed;
        public const float DragonsReachSouthAt = DragonsMoveAt + (3.1415927f - DragonStartAngle) / DragonAngularSpeed;

        // Live: where each head dropped the puddle of the player it caught, as the scenario spawns them.
        public IReadOnlyDictionary<PartyRole, Vector3> DragonPuddles => dragonPuddles;
        internal void AddDragonPuddle(PartyRole catcher, Vector3 position) => dragonPuddles[catcher] = position;
        internal void RemoveDragonPuddle(PartyRole catcher) => dragonPuddles.Remove(catcher);
    }
}
