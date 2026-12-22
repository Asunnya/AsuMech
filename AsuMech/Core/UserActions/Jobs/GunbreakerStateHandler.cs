using AsuMech.Core.Native.Implementations;

namespace AsuMech.Core.UserActions.Jobs;

// Cartridges held above the normal cap are lost when Bloodfest ends.
internal sealed unsafe class GunbreakerStateHandler : IUserActionHandler
{
    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.Gunbreaker) return;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) JobActions.GnbCartridge.TrimToCap(edit.Gauge);
    }
}
