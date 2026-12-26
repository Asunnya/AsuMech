namespace AsuMech.Core.Native.Interfaces;

// When a client draws an enemy's model. Each client works it out for itself: what one player sees
// through Utopian Sky's fog is not what another does.
public enum ModelSight : byte
{
    Hidden,
    Shown,
    // While this client's own player stands within the range.
    NearOwnPlayer,
    // As this client drew it when it was told.
    Held,
}
