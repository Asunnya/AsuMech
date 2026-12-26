using System;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Ucob;

// Nael chases whichever tank holds her, but stands still from a quote until she is let go again.
public sealed class UcobNaelChase(Func<SimEnemy?> nael, Func<SimCharacter?> holder)
{
    private bool holding;

    public void Chase() => nael()?.SetTarget(holder(), follow: !holding);

    public void Hold()
    {
        holding = true;
        Stop();
    }

    public void Resume()
    {
        holding = false;
        Chase();
    }

    // Until the next Chase.
    public void Stop()
    {
        nael()?.Follow(null);
        nael()?.StopMoving();
    }
}
