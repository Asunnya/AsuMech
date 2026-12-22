using System.Linq;

namespace AsuMech.Scenarios.Top.P1Pantokrator;

// Where a missile holder stands while away from its group, by seconds from its set. The spots stay put
// in the arena, so the way to each is one straight run: chasing a spot that turns with the cones asks
// for more speed than the client's player has. Leads are degrees ahead of where the group is at the set.
public sealed record TopP1PantokratorMissileRun(float Rejoins, params (float From, float Lead, float Radius)[] Stops)
{
    public bool IsOut(float sinceSet) => sinceSet >= Stops[0].From && sinceSet < Rejoins;

    public (float From, float Lead, float Radius) StopAt(float sinceSet) => Stops.Last(stop => stop.From <= sinceSet);
}
