namespace AsuMech.Windows.Asu;

// Whether a run start is the first of the current stay in the arena.
internal sealed class StayStarts
{
    private bool started;

    public void Tick(bool inInstance)
    {
        if (!inInstance) started = false;
    }

    public bool Start()
    {
        var first = !started;
        started = true;
        return first;
    }
}
