using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Top.P2LimitlessSynergy;

public sealed class TopP2LimitlessSynergyState
{
    public const float CloneRadius = 22f;

    // Where Omega-M's blade clone stands; Omega-F's is opposite.
    public BladeCorner Blades { get; }
    public int ArrowClock { get; }
    public int ShieldClock { get; }
    public int MeteorClock { get; }
    // Who Omega-M's and Omega-F's blade clones first reach for; one player can start with both.
    public PartyRole[] FirstTethers { get; } = [];
    public PartyRole ArrowTarget { get; }
    public PartyRole[] Prey { get; } = [];
    public IReadOnlyDictionary<PartyRole, bool> BeyondDefenseWishes { get; } = new Dictionary<PartyRole, bool>();
    // Picked as it lands, off where everyone stands.
    public PartyRole? BeyondDefenseTarget { get; set; }

    public Direction BladeM => Direction.Intercardinal[(int)Blades];
    public Direction BladeF => BladeM.Flip();

    public TopP2LimitlessSynergyState(Rng rng, SimParty party, TopP2LimitlessSynergyStateOverrides overrides)
    {
        var me = party.PlayerRole;
        var corner = (BladeCorner)rng.Next(4);
        Blades = overrides.Blades ?? corner;

        var arrows = Clocks.Where(c => overrides.ShieldClock is not { } s || CanShareTheEdge(c, s)).ToList();
        var arrow = arrows[rng.Next(arrows.Count)];
        ArrowClock = overrides.ArrowClock ?? arrow;
        var shields = Clocks.Where(c => CanShareTheEdge(ArrowClock, c)).ToList();
        var shield = shields[rng.Next(shields.Count)];
        ShieldClock = overrides.ShieldClock is { } wanted && CanShareTheEdge(ArrowClock, wanted) ? wanted : shield;
        var meteors = Clocks.Where(c => c != ArrowClock && c != ShieldClock).ToList();
        MeteorClock = meteors[rng.Next(meteors.Count)];

        FirstTethers = RollTethers(rng, overrides.Tether.Resolve(me));
        ArrowTarget = new RoleListBuilder { Size = 1, Membership = Membership(overrides.Arrow.Resolve(me)) }.Build(rng, party)[0];
        Prey = new RoleListBuilder { Size = 3, Membership = Membership(overrides.Prey.Resolve(me)) }.Build(rng, party).List;
        BeyondDefenseWishes = Membership(overrides.BeyondDefense.Resolve(me));
    }

    private TopP2LimitlessSynergyState(BladeCorner blades, int arrowClock, int shieldClock)
    {
        Blades = blades;
        ArrowClock = arrowClock;
        ShieldClock = shieldClock;
    }

    // Null for a roll the fight can't deal.
    public static TopP2LimitlessSynergyState? FromNetworkReplay(BladeCorner blades, int arrowClock, int shieldClock)
        => Enum.IsDefined(blades) && Clocks.Contains(arrowClock) && Clocks.Contains(shieldClock) && CanShareTheEdge(arrowClock, shieldClock)
            ? new(blades, arrowClock, shieldClock)
            : null;

    // The shield clone never stands opposite the arrow clone; the meteor clone may.
    public static bool CanShareTheEdge(int arrowClock, int shieldClock) => (arrowClock - shieldClock + 12) % 6 != 0;

    public static Direction AtClock(int clock) => new(clock * MathF.PI / 6f);

    public static Placement OnTheEdge(Direction bearing) => bearing.Apply(new Placement(new Vector3(0f, 0f, -CloneRadius), 0f));

    private static readonly int[] Clocks = Enumerable.Range(1, 12).ToArray();

    private static Dictionary<PartyRole, bool> Membership(IReadOnlyList<(PartyRole Role, bool Value)> picks)
        => picks.ToDictionary(p => p.Role, p => p.Value);

    private static PartyRole[] RollTethers(Rng rng, IReadOnlyList<(PartyRole Role, bool Value)> picks)
    {
        var refused = picks.Where(p => !p.Value).Select(p => p.Role).ToHashSet();
        var pool = PerRole.All.Where(r => !refused.Contains(r)).ToList();
        if (pool.Count == 0) pool = PerRole.All.ToList();
        PartyRole[] holders = [pool[rng.Next(pool.Count)], pool[rng.Next(pool.Count)]];
        var wanted = picks.Where(p => p.Value).Select(p => p.Role).Take(2).ToList();
        var first = rng.Next(2);
        for (var i = 0; i < wanted.Count; i++) holders[(first + i) % 2] = wanted[i];
        return holders;
    }
}
