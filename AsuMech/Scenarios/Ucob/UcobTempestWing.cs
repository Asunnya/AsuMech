using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Ucob.UcobConstants;

namespace AsuMech.Scenarios.Ucob;

// Bahamut Prime's Tempest Wing tethers: they jump to the two players nearest him until they go off.
// Each holder hosts its tether toward Bahamut, as the game does: a character draws one tether, so
// two drawn from Bahamut would show as one.
public sealed class UcobTempestWing
{
    private const int Holders = 2;
    // Each holder's blast follows the hit, the second a moment after the first.
    private static readonly float[] BlastsAfter = [1.16f, 1.29f];

    private readonly List<SimTether> tethers = [];
    private SimWorld? world;
    private SimCharacter? bahamut;

    public void Start(SimWorld on, SimCharacter? boss)
    {
        world = on;
        bahamut = boss;
        Follow();
    }

    public void Tick() => Follow();

    // Bahamut hits everyone holding one, then each of them goes off around whoever stands close.
    public void GoOff(SimWorld on, SimEnemy? boss)
    {
        var holders = tethers.Select(t => t.A).OfType<SimCharacter>().Where(m => m.IsAlive()).ToList();
        Clear();
        if (holders.Count == 0) return;
        boss?.Cast(UcobActions.TempestWing(holders));
        foreach (var (holder, after) in holders.Zip(BlastsAfter))
            on.Events.Add(after, () =>
            {
                if (holder.IsAlive()) boss?.CastFromHelper(UcobActions.TempestWingBlast, holder, at: new Placement(holder.Position, 0f));
            });
    }

    public void Clear()
    {
        foreach (var tether in tethers) tether.Despawn();
        tethers.Clear();
        world = null;
        bahamut = null;
    }

    private void Follow()
    {
        if (world is not { } on || bahamut is not { } boss) return;
        var nearest = AliveMembers(on).OrderBy(m => Vector3.DistanceSquared(m.Position, boss.Position)).Take(Holders).ToList();
        foreach (var tether in tethers.Where(t => t.A is not { } holder || !nearest.Contains(holder)).ToList())
        {
            tether.Despawn();
            tethers.Remove(tether);
        }
        foreach (var member in nearest.Where(m => tethers.All(t => !ReferenceEquals(t.A, m))))
            tethers.Add(on.Tether(member, boss, TetherId.TempestWing));
    }

    private static IEnumerable<SimCharacter> AliveMembers(SimWorld on)
    {
        for (var slot = 0; slot < 8; slot++)
            if (on.Party.Get(slot) is { } member && member.IsAlive())
                yield return member;
    }
}
