using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Top;

// Which tank a boss is on: the one it starts with, then whoever provokes it.
public sealed class TopEnmity(SimWorld world, SimEnemy boss, PartyRole startsOn)
{
    private PartyRole holder = startsOn;

    public void Engage()
    {
        boss.Provoked += by =>
        {
            if (by is not ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } tank) return;
            holder = tank.Role;
            Turn();
        };
        Turn();
    }

    public SimCharacter? Tank() => Alive(holder) ?? Alive(holder == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank);

    private void Turn()
    {
        if (Tank() is not { } tank) return;
        boss.SetTarget(tank, follow: false);
        boss.KeepFacing(tank);
    }

    private SimCharacter? Alive(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;
}
